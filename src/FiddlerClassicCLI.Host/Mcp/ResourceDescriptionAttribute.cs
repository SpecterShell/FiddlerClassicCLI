// Supplies canonical English resource descriptions through standard component-model reflection.
using System.ComponentModel;
using FiddlerClassicCLI.Localization;

namespace FiddlerClassicCLI.Host.Mcp;

[AttributeUsage(AttributeTargets.All)]
internal sealed class ResourceDescriptionAttribute : DescriptionAttribute
{
    /// <summary>Loads the English description regardless of the caller's presentation locale.</summary>
    /// <param name="key">The full resource key for the method or parameter description.</param>
    public ResourceDescriptionAttribute(string key) : base(ResourceText.English(key))
    {
    }
}
