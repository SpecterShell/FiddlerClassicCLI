// Strictly validates RFC 8259 JSON objects, UTF-16 surrogates, duplicate keys, and recursive DTO primitive types before JavaScriptSerializer deserialization.
using System.Collections.Concurrent;
using System.Globalization;
using System.Reflection;
using System.Text;

namespace FiddlerClassicCLI.Bridge;

internal sealed partial class BridgeDispatcher
{
    // Matches JavaScriptSerializer(RecursionLimit = 64): root object (depth 0) + up to 62 nested containers (depth 62).
    private const int MaxJsonDepth = 63;

    private static readonly ConcurrentDictionary<Type, Dictionary<string, Type>> DtoPropertyTypes = new();
    private static readonly ConcurrentDictionary<Type, Type?> CollectionElementTypes = new();

    /// <summary>
    /// Validates that <paramref name="json"/> is a single RFC 8259 JSON object with no duplicate keys (case-insensitive),
    /// no unpaired UTF-16 surrogates, no Microsoft Ajax escaped date literals, bounded container nesting depth,
    /// and strict primitive/collection/nested-DTO token types matching <typeparamref name="T"/>.
    /// </summary>
    /// <typeparam name="T">The target protocol DTO type.</typeparam>
    /// <param name="json">The raw JSON object text to validate.</param>
    internal static void ValidateStrictJsonObject<T>(string json)
        where T : class
    {
        var index = 0;
        SkipJsonWhitespace(json, ref index);
        if (index >= json.Length || json[index] != '{')
        {
            throw InvalidPayload();
        }

        var rootType = typeof(T) == typeof(object) ? null : typeof(T);
        ScanJsonObject(json, ref index, depth: 0, rootType);
        SkipJsonWhitespace(json, ref index);
        if (index != json.Length)
        {
            throw InvalidPayload();
        }
    }

    private static Dictionary<string, Type> GetDtoPropertyTypes(Type type)
    {
        return DtoPropertyTypes.GetOrAdd(type, static dtoType =>
        {
            var map = new Dictionary<string, Type>(StringComparer.OrdinalIgnoreCase);
            foreach (var property in dtoType.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (property.CanWrite)
                {
                    map[property.Name] = property.PropertyType;
                }
            }

            return map;
        });
    }

    private static Type? GetCollectionElementType(Type type)
    {
        return CollectionElementTypes.GetOrAdd(type, static candidate =>
        {
            if (candidate.IsArray)
            {
                return candidate.GetElementType();
            }

            if (candidate.IsGenericType)
            {
                var genericDef = candidate.GetGenericTypeDefinition();
                if (genericDef == typeof(List<>)
                    || genericDef == typeof(IList<>)
                    || genericDef == typeof(IReadOnlyList<>)
                    || genericDef == typeof(IEnumerable<>))
                {
                    return candidate.GetGenericArguments()[0];
                }
            }

            return null;
        });
    }

    private static void ScanJsonObject(string json, ref int index, int depth, Type? expectedObjectType)
    {
        if (depth >= MaxJsonDepth)
        {
            throw InvalidPayload();
        }

        var propertyTypes = expectedObjectType != null && expectedObjectType != typeof(object)
            ? GetDtoPropertyTypes(expectedObjectType)
            : null;

        index++; // consume '{'
        SkipJsonWhitespace(json, ref index);
        if (index < json.Length && json[index] == '}')
        {
            index++;
            return;
        }

        var seenKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        while (true)
        {
            if (index >= json.Length || json[index] != '"')
            {
                throw InvalidPayload();
            }

            var key = ReadJsonPropertyName(json, ref index);
            if (!seenKeys.Add(key))
            {
                throw InvalidPayload();
            }

            SkipJsonWhitespace(json, ref index);
            if (index >= json.Length || json[index] != ':')
            {
                throw InvalidPayload();
            }

            index++; // consume ':'
            SkipJsonWhitespace(json, ref index);
            Type? expectedValueType = null;
            if (propertyTypes != null)
            {
                propertyTypes.TryGetValue(key, out expectedValueType);
            }

            ScanJsonValue(json, ref index, depth + 1, expectedValueType);
            SkipJsonWhitespace(json, ref index);
            if (index >= json.Length)
            {
                throw InvalidPayload();
            }

            if (json[index] == ',')
            {
                index++;
                SkipJsonWhitespace(json, ref index);
                continue;
            }

            if (json[index] == '}')
            {
                index++;
                return;
            }

            throw InvalidPayload();
        }
    }

    private static void ScanJsonValue(string json, ref int index, int nextContainerDepth, Type? expectedType)
    {
        if (index >= json.Length)
        {
            throw InvalidPayload();
        }

        var unwrappedNullable = expectedType != null ? Nullable.GetUnderlyingType(expectedType) : null;
        var effectiveType = unwrappedNullable ?? expectedType;
        var allowsNull = expectedType == null || !expectedType.IsValueType || unwrappedNullable != null;

        switch (json[index])
        {
            case '"':
                if (effectiveType != null && effectiveType != typeof(object) && effectiveType != typeof(string))
                {
                    throw InvalidPayload();
                }

                SkipJsonString(json, ref index);
                return;

            case '{':
                if (effectiveType != null
                    && effectiveType != typeof(object)
                    && (effectiveType.IsPrimitive
                        || effectiveType == typeof(string)
                        || GetCollectionElementType(effectiveType) != null))
                {
                    throw InvalidPayload();
                }

                ScanJsonObject(json, ref index, nextContainerDepth, effectiveType);
                return;

            case '[':
                Type? elementType = null;
                if (effectiveType != null && effectiveType != typeof(object))
                {
                    elementType = GetCollectionElementType(effectiveType);
                    if (elementType == null)
                    {
                        throw InvalidPayload();
                    }
                }

                ScanJsonArray(json, ref index, nextContainerDepth, elementType);
                return;

            case 't':
                if (effectiveType != null && effectiveType != typeof(object) && effectiveType != typeof(bool))
                {
                    throw InvalidPayload();
                }

                ConsumeLiteral(json, ref index, "true");
                return;

            case 'f':
                if (effectiveType != null && effectiveType != typeof(object) && effectiveType != typeof(bool))
                {
                    throw InvalidPayload();
                }

                ConsumeLiteral(json, ref index, "false");
                return;

            case 'n':
                if (!allowsNull)
                {
                    throw InvalidPayload();
                }

                ConsumeLiteral(json, ref index, "null");
                return;

            case '-':
            case >= '0' and <= '9':
                if (effectiveType != null
                    && effectiveType != typeof(object)
                    && effectiveType != typeof(int)
                    && effectiveType != typeof(long)
                    && effectiveType != typeof(double))
                {
                    throw InvalidPayload();
                }

                var numberStart = index;
                var isIntegerLexeme = ConsumeJsonNumber(json, ref index);
                if (effectiveType == typeof(int))
                {
                    if (!isIntegerLexeme
                        || !int.TryParse(
                            json.Substring(numberStart, index - numberStart),
                            NumberStyles.AllowLeadingSign,
                            CultureInfo.InvariantCulture,
                            out _))
                    {
                        throw InvalidPayload();
                    }
                }
                else if (effectiveType == typeof(long))
                {
                    if (!isIntegerLexeme
                        || !long.TryParse(
                            json.Substring(numberStart, index - numberStart),
                            NumberStyles.AllowLeadingSign,
                            CultureInfo.InvariantCulture,
                            out _))
                    {
                        throw InvalidPayload();
                    }
                }

                return;

            default:
                throw InvalidPayload();
        }
    }

    private static void ScanJsonArray(string json, ref int index, int depth, Type? elementType)
    {
        if (depth >= MaxJsonDepth)
        {
            throw InvalidPayload();
        }

        index++; // consume '['
        SkipJsonWhitespace(json, ref index);
        if (index < json.Length && json[index] == ']')
        {
            index++;
            return;
        }

        while (true)
        {
            ScanJsonValue(json, ref index, depth + 1, elementType);
            SkipJsonWhitespace(json, ref index);
            if (index >= json.Length)
            {
                throw InvalidPayload();
            }

            if (json[index] == ',')
            {
                index++;
                SkipJsonWhitespace(json, ref index);
                continue;
            }

            if (json[index] == ']')
            {
                index++;
                return;
            }

            throw InvalidPayload();
        }
    }

    private static void ConsumeLiteral(string json, ref int index, string literal)
    {
        if (index + literal.Length > json.Length)
        {
            throw InvalidPayload();
        }

        for (var i = 0; i < literal.Length; i++)
        {
            if (json[index + i] != literal[i])
            {
                throw InvalidPayload();
            }
        }

        index += literal.Length;
        EnsureJsonTokenBoundary(json, index);
    }

    private static bool ConsumeJsonNumber(string json, ref int index)
    {
        var isInteger = true;
        if (index < json.Length && json[index] == '-')
        {
            index++;
        }

        if (index >= json.Length)
        {
            throw InvalidPayload();
        }

        if (json[index] == '0')
        {
            index++;
            // Reject leading zeroes such as 01 or -00 that JavaScriptSerializer accepts.
            if (index < json.Length && json[index] >= '0' && json[index] <= '9')
            {
                throw InvalidPayload();
            }
        }
        else if (json[index] >= '1' && json[index] <= '9')
        {
            index++;
            while (index < json.Length && json[index] >= '0' && json[index] <= '9')
            {
                index++;
            }
        }
        else
        {
            throw InvalidPayload();
        }

        if (index < json.Length && json[index] == '.')
        {
            isInteger = false;
            index++;
            var fracStart = index;
            while (index < json.Length && json[index] >= '0' && json[index] <= '9')
            {
                index++;
            }

            if (index == fracStart)
            {
                throw InvalidPayload();
            }
        }

        if (index < json.Length && (json[index] == 'e' || json[index] == 'E'))
        {
            isInteger = false;
            index++;
            if (index < json.Length && (json[index] == '+' || json[index] == '-'))
            {
                index++;
            }

            var expStart = index;
            while (index < json.Length && json[index] >= '0' && json[index] <= '9')
            {
                index++;
            }

            if (index == expStart)
            {
                throw InvalidPayload();
            }
        }

        EnsureJsonTokenBoundary(json, index);
        return isInteger;
    }

    private static void EnsureJsonTokenBoundary(string json, int index)
    {
        if (index < json.Length
            && !IsJsonWhitespace(json[index])
            && json[index] != ','
            && json[index] != '}'
            && json[index] != ']')
        {
            throw InvalidPayload();
        }
    }

    private static string ReadJsonPropertyName(string json, ref int index)
    {
        var builder = new StringBuilder();
        ScanJsonStringCore(json, ref index, builder);
        return builder.ToString();
    }

    private static void SkipJsonString(string json, ref int index)
    {
        // Reject Microsoft Ajax escaped date literals (\/Date(...)\/) that JavaScriptSerializer rewrites into DateTime strings.
        if (string.Compare(json, index + 1, "\\/Date(", 0, 7, StringComparison.Ordinal) == 0)
        {
            throw InvalidPayload();
        }

        // Validate string syntax and UTF-16 surrogate pairing without allocating a decoded copy of large payloads.
        ScanJsonStringCore(json, ref index, builder: null);
    }

    private static void ScanJsonStringCore(string json, ref int index, StringBuilder? builder)
    {
        index++; // consume opening '"'
        while (index < json.Length)
        {
            if (!TryReadJsonStringUnit(json, ref index, out var unit))
            {
                return;
            }

            if (char.IsHighSurrogate(unit))
            {
                if (!TryReadJsonStringUnit(json, ref index, out var low) || !char.IsLowSurrogate(low))
                {
                    throw InvalidPayload();
                }

                if (builder != null)
                {
                    builder.Append(unit);
                    builder.Append(low);
                }

                continue;
            }

            if (char.IsLowSurrogate(unit))
            {
                throw InvalidPayload();
            }

            builder?.Append(unit);
        }

        throw InvalidPayload();
    }

    private static bool TryReadJsonStringUnit(string json, ref int index, out char unit)
    {
        if (index >= json.Length)
        {
            throw InvalidPayload();
        }

        var ch = json[index++];
        if (ch == '"')
        {
            unit = '\0';
            return false;
        }

        if (ch < 0x20)
        {
            throw InvalidPayload();
        }

        if (ch != '\\')
        {
            unit = ch;
            return true;
        }

        if (index >= json.Length)
        {
            throw InvalidPayload();
        }

        var escaped = json[index++];
        switch (escaped)
        {
            case '"':
            case '\\':
            case '/':
                unit = escaped;
                return true;
            case 'b':
                unit = '\b';
                return true;
            case 'f':
                unit = '\f';
                return true;
            case 'n':
                unit = '\n';
                return true;
            case 'r':
                unit = '\r';
                return true;
            case 't':
                unit = '\t';
                return true;
            case 'u':
                if (index + 4 > json.Length)
                {
                    throw InvalidPayload();
                }

                var codeUnit = 0;
                for (var i = 0; i < 4; i++)
                {
                    var nibble = ParseHexDigit(json[index++]);
                    if (nibble < 0)
                    {
                        throw InvalidPayload();
                    }

                    codeUnit = (codeUnit << 4) | nibble;
                }

                unit = (char)codeUnit;
                return true;
            default:
                throw InvalidPayload();
        }
    }

    private static int ParseHexDigit(char ch)
    {
        if (ch >= '0' && ch <= '9')
        {
            return ch - '0';
        }

        if (ch >= 'a' && ch <= 'f')
        {
            return 10 + (ch - 'a');
        }

        if (ch >= 'A' && ch <= 'F')
        {
            return 10 + (ch - 'A');
        }

        return -1;
    }

    private static void SkipJsonWhitespace(string json, ref int index)
    {
        while (index < json.Length && IsJsonWhitespace(json[index]))
        {
            index++;
        }
    }

    private static bool IsJsonWhitespace(char ch)
    {
        return ch == ' ' || ch == '\t' || ch == '\r' || ch == '\n';
    }
}
