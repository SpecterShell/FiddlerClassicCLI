<#
.SYNOPSIS
Installs Fiddler Classic CLI and its bridge for the current Windows user.

.DESCRIPTION
Downloads the latest release from SpecterShell/FiddlerClassicCLI by default. Uses one fixed
directory and preserves unrelated files and older version directories. Requires Windows
PowerShell 5.1 or newer. Never launches Fiddler. Installs the fiddler-classic-cli agent skill
when pnpx, pnpm, npx, or corepack is available unless -SkipSkills is set.

.PARAMETER PackagePath
An explicitly trusted single-file executable or publish directory, or a ZIP with an adjacent
SHA256SUMS file. Local executables and directories are trusted without a checksum.

.PARAMETER Repository
The trusted GitHub owner/name. Defaults to SpecterShell/FiddlerClassicCLI.

.PARAMETER Version
The release tag to download. Defaults to latest.

.PARAMETER InstallDirectory
The fixed installation directory. Defaults to LOCALAPPDATA/Programs/FiddlerClassicCLI.

.PARAMETER NoPathUpdate
Preserves the user and process PATH.

.PARAMETER SkipBridge
Installs only the CLI. Otherwise runs the installed CLI with bridge install --json.

.PARAMETER SkipSkills
Skips installing the agent skill with pnpx, pnpm, npx, or corepack.

.PARAMETER Json
Writes only the installation receipt to stdout. Errors go to stderr with a nonzero exit code.

.PARAMETER Locale
Uses system or a supported locale code (en, zh-Hans, zh-Hant, ja, ko, de, fr, es, pt-BR, ru, it,
pl, tr, cs) for human output without saving a preference. Defaults to the saved current-user
preference, then the Windows display language. JSON messages stay English.
#>
[CmdletBinding()]
param(
    [string]$PackagePath,
    [string]$Repository = 'SpecterShell/FiddlerClassicCLI',
    [string]$Version = 'latest',
    [string]$InstallDirectory = "$env:LOCALAPPDATA/Programs/FiddlerClassicCLI",
    [switch]$NoPathUpdate,
    [switch]$SkipBridge,
    [switch]$SkipSkills,
    [switch]$Json,
    [string]$Locale
)

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$utf8 = New-Object Text.UTF8Encoding($false)
$previousOutputEncoding = $null
$previousErrorWriter = $null
$errorWriter = $null
try {
    $previousOutputEncoding = [Console]::OutputEncoding
    $previousErrorWriter = [Console]::Error
    [Console]::OutputEncoding = $utf8
    $errorWriter = New-Object IO.StreamWriter([Console]::OpenStandardError(), $utf8)
    $errorWriter.AutoFlush = $true
    [Console]::SetError($errorWriter)
} catch { }

function Restore-InstallerConsole {
    if ($previousErrorWriter) {
        try { [Console]::SetError($previousErrorWriter) } catch { }
    }
    if ($errorWriter) {
        try { $errorWriter.Dispose() } catch { }
    }
    if ($previousOutputEncoding) {
        try { [Console]::OutputEncoding = $previousOutputEncoding } catch { }
    }
}

# Waits on a pending network task within the remaining deadline on the executing PowerShell runspace thread,
# disposing the response/stream from this runspace when timed out (avoiding PS 5.1 stalled-read hangs and
# cross-thread CancellationToken scriptblock callbacks).
function Wait-InstallerTask {
    param($Task, [Diagnostics.Stopwatch]$Clock, [int]$TimeoutMs, $AbortTarget)
    $remaining = $TimeoutMs - [int]$Clock.ElapsedMilliseconds
    if ($remaining -le 0) {
        if ($AbortTarget) { try { $AbortTarget.Dispose() } catch { } }
        if ($script:InstallerMessages) { Stop-InstallerError 'DownloadTimeout' }
        throw 'Installer.DownloadTimeout'
    }
    try {
        if (-not $Task.Wait($remaining)) {
            if ($AbortTarget) { try { $AbortTarget.Dispose() } catch { } }
            if ($script:InstallerMessages) { Stop-InstallerError 'DownloadTimeout' }
            throw 'Installer.DownloadTimeout'
        }
    } catch [AggregateException] {
        $canceled = @($_.Exception.Flatten().InnerExceptions | Where-Object { $_ -is [OperationCanceledException] -or $_ -is [TimeoutException] }).Count -gt 0
        if ($canceled -and $Clock.ElapsedMilliseconds -ge $TimeoutMs) {
            if ($AbortTarget) { try { $AbortTarget.Dispose() } catch { } }
            if ($script:InstallerMessages) { Stop-InstallerError 'DownloadTimeout' }
            throw 'Installer.DownloadTimeout'
        }
        throw
    }
    return $Task.GetAwaiter().GetResult()
}

# Reads raw HKCU\Environment\Path without expanding %VAR% placeholders and captures its RegistryValueKind.
function Get-UserEnvironmentPathState {
    $key = [Microsoft.Win32.Registry]::CurrentUser.OpenSubKey('Environment', $false)
    if (-not $key) {
        return [pscustomobject]@{ Exists = $false; Value = ''; Kind = [Microsoft.Win32.RegistryValueKind]::ExpandString }
    }
    try {
        $raw = $key.GetValue('Path', $null, [Microsoft.Win32.RegistryValueOptions]::DoNotExpandEnvironmentNames)
        if ($null -eq $raw) {
            return [pscustomobject]@{ Exists = $false; Value = ''; Kind = [Microsoft.Win32.RegistryValueKind]::ExpandString }
        }
        $kind = $key.GetValueKind('Path')
        return [pscustomobject]@{ Exists = $true; Value = [string]$raw; Kind = $kind }
    } finally { $key.Dispose() }
}

# Updates HKCU\Environment\Path preserving the exact existing RegistryValueKind (using ExpandString only
# when creating a previously absent value) and notifies top-level Windows of the environment change.
function Set-UserEnvironmentPathState {
    param([bool]$Exists, [string]$Value, [Microsoft.Win32.RegistryValueKind]$Kind)
    $key = [Microsoft.Win32.Registry]::CurrentUser.CreateSubKey('Environment')
    try {
        if (-not $Exists) {
            if ($null -ne $key.GetValue('Path', $null, [Microsoft.Win32.RegistryValueOptions]::DoNotExpandEnvironmentNames)) {
                $key.DeleteValue('Path', $false)
            }
        } else {
            $key.SetValue('Path', $Value, $Kind)
        }
    } finally { $key.Dispose() }
    try {
        if (-not ('FiddlerClassicCLI.InstallerNativeBroadcast' -as [type])) {
            Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
namespace FiddlerClassicCLI {
    public static class InstallerNativeBroadcast {
        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        public static extern IntPtr SendMessageTimeoutW(
            IntPtr hWnd, uint Msg, UIntPtr wParam, string lParam, uint fuFlags, uint uTimeout, out UIntPtr lpdwResult);
    }
}
'@
        }
        $result = [UIntPtr]::Zero
        $null = [FiddlerClassicCLI.InstallerNativeBroadcast]::SendMessageTimeoutW(
            [IntPtr]0xffff, 0x001A, [UIntPtr]::Zero, 'Environment', 0x0002, 5000, [ref]$result)
    } catch { }
}

# Reads the Windows display language without relying on a caller's thread culture.
function Get-InstallerSystemCulture {
    try {
        if (-not ('FiddlerClassicCLI.InstallerNativeLocale' -as [type])) {
            Add-Type -TypeDefinition @'
using System.Runtime.InteropServices;
namespace FiddlerClassicCLI {
    public static class InstallerNativeLocale {
        [DllImport("kernel32.dll")]
        public static extern ushort GetUserDefaultUILanguage();
    }
}
'@
        }
        return [Globalization.CultureInfo]::GetCultureInfo([int][FiddlerClassicCLI.InstallerNativeLocale]::GetUserDefaultUILanguage())
    } catch { return [Globalization.CultureInfo]::InstalledUICulture }
}

function Get-InstallerSupportedLocales {
    return @('en', 'zh-Hans', 'zh-Hant', 'ja', 'ko', 'de', 'fr', 'es', 'pt-BR', 'ru', 'it', 'pl', 'tr', 'cs')
}

# Preference reads are bounded and never create or update the user's configuration file.
function Read-InstallerPreference {
    $path = Join-Path $env:LOCALAPPDATA 'FiddlerClassicCLI/config.json'
    try {
        Assert-NoReparsePoint $path
        if (-not [IO.File]::Exists($path)) { return 'system' }
        $text = Read-InstallerData $path 262144
        if (-not $text.TrimStart().StartsWith('{')) { return 'system' }
        $config = $text | ConvertFrom-Json
        if ($config -is [pscustomobject]) {
            $property = $config.PSObject.Properties['Locale']
            if ($null -ne $property -and $property.Value -is [string]) {
                $trimmed = $property.Value.Trim()
                if ($trimmed -in (@('system') + (Get-InstallerSupportedLocales))) { return $trimmed }
            }
        }
    } catch { }
    return 'system'
}

# Explicit invocation settings take precedence; unsupported system cultures use English.
function Resolve-InstallerLocale {
    param([string]$InvocationOverride, [string]$SavedPreference, [Globalization.CultureInfo]$SystemCulture)
    $preference = if ($null -ne $InvocationOverride -and $InvocationOverride -ne '') { $InvocationOverride } else { $SavedPreference }
    if (-not $preference) { $preference = 'system' }
    if ($preference -ieq 'system') {
        if (-not $SystemCulture) { $SystemCulture = Get-InstallerSystemCulture }
        for ($current = $SystemCulture; $current -and $current.Name; $current = $current.Parent) {
            switch ($current.Name) {
                { $_ -in @('zh-CN', 'zh-SG', 'zh-Hans') } { return 'zh-Hans' }
                { $_ -in @('zh-TW', 'zh-HK', 'zh-MO', 'zh-Hant') } { return 'zh-Hant' }
                'ja' { return 'ja' }
                'ko' { return 'ko' }
                'de' { return 'de' }
                'fr' { return 'fr' }
                'es' { return 'es' }
                'pt' { return 'pt-BR' }
                'ru' { return 'ru' }
                'it' { return 'it' }
                'pl' { return 'pl' }
                'tr' { return 'tr' }
                'cs' { return 'cs' }
            }
        }
        return 'en'
    }
    foreach ($supported in (Get-InstallerSupportedLocales)) {
        if ($preference -ieq $supported) { return $supported }
    }
    Stop-InstallerError 'LocaleInvalid'
}

# Reads strict UTF-8 with the same byte bound for local catalogs and preferences.
function Read-InstallerData {
    param([string]$Path, [int]$MaxBytes)
    # Atomic replacements may proceed while this handle keeps reading the original file.
    $stream = [IO.File]::Open($Path, [IO.FileMode]::Open, [IO.FileAccess]::Read,
        [IO.FileShare]::Read -bor [IO.FileShare]::Delete)
    try {
        if ($stream.Length -gt $MaxBytes) { throw 'Installer.CatalogInvalid' }
        $buffer = New-Object byte[] ($MaxBytes + 1)
        $total = 0
        while (($count = $stream.Read($buffer, $total, $buffer.Length - $total)) -gt 0) {
            $total += $count
            if ($total -gt $MaxBytes) { throw 'Installer.CatalogInvalid' }
        }
        $encoding = New-Object Text.UTF8Encoding($false, $true)
        return $encoding.GetString($buffer, 0, $total).TrimStart([char]0xFEFF)
    } finally { $stream.Dispose() }
}

# Fetches data from one fixed source, without redirects, credentials, or executable content.
function Receive-InstallerCatalog {
    param([string]$Language, $Client)
    if ($Language -cnotin (Get-InstallerSupportedLocales)) { throw 'Installer.CatalogInvalid' }
    Add-Type -AssemblyName System.Net.Http
    [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
    $ownsClient = -not $Client
    if ($ownsClient) {
        $handler = New-Object Net.Http.HttpClientHandler
        $handler.AllowAutoRedirect = $false
        $handler.UseCookies = $false
        $Client = New-Object Net.Http.HttpClient($handler)
        $Client.Timeout = [Threading.Timeout]::InfiniteTimeSpan
    }
    $deadline = New-Object Threading.CancellationTokenSource
    $deadline.CancelAfter(10000)
    $clock = [Diagnostics.Stopwatch]::StartNew()
    $request = New-Object Net.Http.HttpRequestMessage([Net.Http.HttpMethod]::Get,
        "https://raw.githubusercontent.com/SpecterShell/FiddlerClassicCLI/main/locales/$Language/Installer.psd1")
    $request.Headers.UserAgent.ParseAdd('fiddler-classic-cli-installer')
    $response = $null
    $stream = $null
    try {
        $sendTask = $Client.SendAsync($request, [Net.Http.HttpCompletionOption]::ResponseHeadersRead, $deadline.Token)
        $response = Wait-InstallerTask $sendTask $clock 10000 $null
        if ([int]$response.StatusCode -ne 200 -or $response.Content.Headers.ContentLength -gt 128KB) { throw 'Installer.CatalogUnavailable' }
        $stream = Wait-InstallerTask ($response.Content.ReadAsStreamAsync()) $clock 10000 $response
        $buffer = New-Object byte[] (128KB + 1)
        $total = 0
        while (($count = Wait-InstallerTask ($stream.ReadAsync($buffer, $total, $buffer.Length - $total, $deadline.Token)) $clock 10000 $response) -gt 0) {
            $total += $count
            if ($total -gt 128KB) { throw 'Installer.CatalogInvalid' }
        }
        $encoding = New-Object Text.UTF8Encoding($false, $true)
        return $encoding.GetString($buffer, 0, $total).TrimStart([char]0xFEFF)
    } finally {
        if ($stream) { $stream.Dispose() }
        if ($response) { $response.Dispose() }
        $request.Dispose()
        $deadline.Dispose()
        if ($ownsClient) { $Client.Dispose() }
    }
}

# This schema contains identifiers and argument counts, never message templates.
function Get-InstallerCatalogSchema {
    return @{
        LocaleInvalid = 0; AbsolutePathRequired = 0; UnsafePath = 0; DedicatedDirectory = 0
        ReparsePoint = 1; DirectoryOwner = 0; WritableDestination = 0; CliTimeout = 1
        CliOutputLimit = 0; CliFailed = 3; ReleaseHttps = 0; RedirectLocation = 0
        DownloadLimit = 0; DownloadTimeout = 0; RedirectLimit = 0; UnexpectedRelease = 0; DuplicateAssets = 0
        ExecutableMissing = 0; AssetIncomplete = 0; AssetDigest = 0; AssetUrl = 0
        AssetId = 0; ExecutableHash = 0; ManifestRequired = 0; ManifestInvalid = 0
        ManifestDuplicate = 0; ManifestEntry = 1; ArchiveHash = 1; ArchiveCount = 0
        ArchiveSize = 0; ArchivePath = 0; ArchiveLinks = 0; ArchiveDuplicate = 0
        ArchiveCollision = 0; WindowsRequired = 0; RepositoryInvalid = 0; PackageEmpty = 0
        PackageConflict = 0; VersionInvalid = 0; PackageFilesystem = 0; PackageMissing = 1
        PayloadMissing = 0; PackageInvalid = 0; CandidateVersion = 0; InstalledVersion = 0
        PathRestoreFailed = 1; RollbackFailed = 2; BridgeFailed = 2; StagingUnexpected = 0
        StagingRetained = 2; RollbackRetained = 1; Installed = 2; SkillsInstalling = 1
        SkillsSkippedNoRunner = 1; SkillsTimeout = 1; SkillsOutputLimit = 0; SkillsRunnerFailed = 3
        SkillsWarning = 2; SkillsFailed = 3; OperationFailed = 1
    }
}

# Only one literal, flat string hashtable is accepted before Import-LocalizedData runs.
function Import-InstallerCatalog {
    param([string]$Text)
    if ([Text.Encoding]::UTF8.GetByteCount($Text) -gt 128KB) { throw 'Installer.CatalogInvalid' }
    $tokens = $null
    $errors = $null
    $ast = [Management.Automation.Language.Parser]::ParseInput($Text, [ref]$tokens, [ref]$errors)
    $allowed = @('ScriptBlockAst', 'NamedBlockAst', 'PipelineAst', 'CommandExpressionAst',
        'HashtableAst', 'StringConstantExpressionAst')
    if ($errors.Count -or $ast.ParamBlock -or $ast.BeginBlock -or $ast.ProcessBlock -or
        $ast.EndBlock.Statements.Count -ne 1 -or
        @($ast.FindAll({ param($node) $node.GetType().Name -notin $allowed }, $true)).Count) { throw 'Installer.CatalogInvalid' }
    $pipeline = $ast.EndBlock.Statements[0]
    if ($pipeline -isnot [Management.Automation.Language.PipelineAst] -or $pipeline.PipelineElements.Count -ne 1 -or
        $pipeline.PipelineElements[0] -isnot [Management.Automation.Language.CommandExpressionAst] -or
        $pipeline.PipelineElements[0].Expression -isnot [Management.Automation.Language.HashtableAst]) { throw 'Installer.CatalogInvalid' }
    $schema = Get-InstallerCatalogSchema
    $values = @{}
    foreach ($pair in $pipeline.PipelineElements[0].Expression.KeyValuePairs) {
        if ($pair.Item1 -isnot [Management.Automation.Language.StringConstantExpressionAst]) { throw 'Installer.CatalogInvalid' }
        $key = $pair.Item1.Value
        $statement = $pair.Item2
        if ($statement -isnot [Management.Automation.Language.PipelineAst] -or $statement.PipelineElements.Count -ne 1 -or
            $statement.PipelineElements[0] -isnot [Management.Automation.Language.CommandExpressionAst] -or
            $statement.PipelineElements[0].Expression -isnot [Management.Automation.Language.StringConstantExpressionAst]) { throw 'Installer.CatalogInvalid' }
        $value = $statement.PipelineElements[0].Expression
        if ($value.StringConstantType -eq 'BareWord' -or $values.ContainsKey($key) -or -not $schema.ContainsKey($key) -or
            $schema.Keys -cnotcontains $key -or [string]::IsNullOrWhiteSpace($value.Value) -or $value.Value.Length -gt 8192 -or
            $value.Value -match '[\x00-\x08\x0b\x0c\x0e-\x1f\x7f]') { throw 'Installer.CatalogInvalid' }
        $arguments = @('x') * $schema[$key]
        try { $null = [string]::Format([Globalization.CultureInfo]::InvariantCulture, $value.Value, [object[]]$arguments) }
        catch { throw 'Installer.CatalogInvalid' }
        $found = @([regex]::Matches($value.Value, '\{([0-9]+)\}') | ForEach-Object { [int]$_.Groups[1].Value } | Sort-Object -Unique)
        $expected = if ($schema[$key]) { @(0..($schema[$key] - 1)) } else { @() }
        if (($found -join ',') -cne ($expected -join ',')) { throw 'Installer.CatalogInvalid' }
        $values[$key] = $value.Value
    }
    if ($values.Count -ne $schema.Count) { throw 'Installer.CatalogInvalid' }
    # A private BOM-marked snapshot makes UTF-8 data readable by Windows PowerShell 5.1.
    $directory = Join-Path ([IO.Path]::GetTempPath()) ('fiddler-installer-locale-' + [guid]::NewGuid().ToString('N'))
    Assert-NoReparsePoint $directory
    New-PrivateDirectory $directory
    try {
        [IO.File]::WriteAllText((Join-Path $directory 'Installer.psd1'), $Text, (New-Object Text.UTF8Encoding($true)))
        $imported = $null
        Import-LocalizedData -BindingVariable imported -BaseDirectory $directory -FileName 'Installer.psd1' -UICulture 'en-US'
        return $imported
    } finally {
        Assert-NoReparsePoint $directory
        [IO.File]::Delete((Join-Path $directory 'Installer.psd1'))
        [IO.Directory]::Delete($directory)
    }
}

# A checkout supplies its own catalogs; standalone invocations use the fixed data endpoint.
function Get-InstallerCatalog {
    param([string]$Language, [string]$ScriptDirectory = $PSScriptRoot)
    if ($Language -cnotin (Get-InstallerSupportedLocales)) { throw 'Installer.CatalogInvalid' }
    if ($ScriptDirectory) {
        $path = Join-Path (Split-Path -Parent $ScriptDirectory) "locales/$Language/Installer.psd1"
        try {
            Assert-NoReparsePoint $path
            if ([IO.File]::Exists($path)) { return Import-InstallerCatalog (Read-InstallerData $path 128KB) }
        } catch { }
    }
    return Import-InstallerCatalog (Receive-InstallerCatalog $Language)
}

# JSON uses English regardless of presentation preferences; overrides are never saved.
function Initialize-InstallerLocale {
    param([string]$InvocationOverride, [string]$ScriptDirectory = $PSScriptRoot, [switch]$JsonOutput)
    $script:InstallerEnglish = $null
    $script:InstallerMessages = $null
    $script:InstallerEnglish = Get-InstallerCatalog 'en' $ScriptDirectory
    $script:InstallerMessages = $script:InstallerEnglish
    $script:InstallerLocale = 'en'
    $script:InstallerJson = $JsonOutput.IsPresent
    $savedPreference = if ($InvocationOverride) { 'system' } else { Read-InstallerPreference }
    $resolved = Resolve-InstallerLocale $InvocationOverride $savedPreference
    if (-not $JsonOutput -and $resolved -ne 'en') {
        try { $script:InstallerMessages = Get-InstallerCatalog $resolved $ScriptDirectory; $script:InstallerLocale = $resolved }
        catch { }
    }
}

# All installer-authored runtime text comes from the selected string-only data catalog.
function Get-InstallerText {
    param([string]$Key, [object[]]$Arguments = @())
    if (-not $script:InstallerMessages) { throw 'Installer.CatalogUnavailable' }
    if (-not $script:InstallerMessages.ContainsKey($Key)) { throw 'Installer.CatalogInvalid' }
    return [string]::Format([Globalization.CultureInfo]::InvariantCulture, $script:InstallerMessages[$Key], $Arguments)
}

# Native PowerShell and OS exceptions have no stable localized contract in JSON output.
function Format-InstallerError {
    param([Exception]$Exception)
    if ($script:InstallerJson -and -not $Exception.Data.Contains('Installer.Key')) {
        return Get-InstallerText 'OperationFailed' @($Exception.GetType().Name)
    }
    return $Exception.Message
}

function Stop-InstallerError {
    param([string]$Key, [object[]]$Arguments = @())
    $exception = New-Object InvalidOperationException((Get-InstallerText $Key $Arguments))
    $exception.Data['Installer.Key'] = $Key
    throw $exception
}

# Rejects ambiguous Windows names before resolving or creating anything.
function Get-SafePath {
    param([string]$Path)
    if ($Path -notmatch '^[A-Za-z]:[\\/]' -or $Path.Substring(3) -match '[\x00-\x1f\x7f<>:"|?*]') {
        Stop-InstallerError 'AbsolutePathRequired'
    }
    foreach ($part in ($Path.Substring(3).TrimEnd('\', '/') -split '[\\/]')) {
        if ($part -in @('.', '..') -or $part -match '[. ]$' -or
            $part -match "^(?i:CON|PRN|AUX|NUL|CLOCK\$|CONIN\$|CONOUT\$|COM[1-9$([char]0x00B9)$([char]0x00B2)$([char]0x00B3)]|LPT[1-9$([char]0x00B9)$([char]0x00B2)$([char]0x00B3)])(?:[ .]|$)") {
            Stop-InstallerError 'UnsafePath'
        }
    }
    $full = [IO.Path]::GetFullPath($Path).TrimEnd('\', '/')
    if ($full -match '^[A-Za-z]:$') { Stop-InstallerError 'DedicatedDirectory' }
    Assert-NoReparsePoint $full
    return $full
}

# Checks every existing ancestor, including junctions above a nonexistent destination.
function Assert-NoReparsePoint {
    param([string]$Path)
    for ($current = $Path; $current; $current = Split-Path -Parent $current) {
        if (Test-Path -LiteralPath $current) {
            if ((Get-Item -LiteralPath $current -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) {
                Stop-InstallerError 'ReparsePoint' @($current)
            }
        }
    }
}

# Creates private staging and rollback directories with their ACL in place at creation.
function New-PrivateDirectory {
    param([string]$Path)
    $acl = New-Object Security.AccessControl.DirectorySecurity
    $sid = [Security.Principal.WindowsIdentity]::GetCurrent().User
    $acl.SetOwner($sid)
    $acl.SetAccessRuleProtection($true, $false)
    foreach ($identity in @($sid.Value, 'S-1-5-18', 'S-1-5-32-544')) {
        $rule = New-Object Security.AccessControl.FileSystemAccessRule(
            (New-Object Security.Principal.SecurityIdentifier($identity)), 'FullControl',
            'ContainerInherit, ObjectInherit', 'None', 'Allow')
        $acl.AddAccessRule($rule)
    }
    if ($PSVersionTable.PSVersion.Major -le 5) {
        $null = [IO.Directory]::CreateDirectory($Path, $acl)
    } else {
        [IO.FileSystemAclExtensions]::Create((New-Object IO.DirectoryInfo($Path)), $acl)
    }
}

# Rejects writable destinations owned by other ordinary users.
function Assert-PrivateDestination {
    param([string]$Path)
    $acl = Get-Acl -LiteralPath $Path
    $allowed = @([Security.Principal.WindowsIdentity]::GetCurrent().User.Value, 'S-1-5-18', 'S-1-5-32-544')
    if ($acl.GetOwner([Security.Principal.SecurityIdentifier]).Value -notin $allowed) {
        Stop-InstallerError 'DirectoryOwner'
    }
    foreach ($rule in $acl.GetAccessRules($true, $true, [Security.Principal.SecurityIdentifier])) {
        if ($rule.AccessControlType -eq 'Allow' -and
            -not ($rule.PropagationFlags -band [Security.AccessControl.PropagationFlags]::InheritOnly) -and
            $rule.IdentityReference.Value -notin $allowed -and
            ($rule.FileSystemRights -band [Security.AccessControl.FileSystemRights]'Write, Delete, ChangePermissions, TakeOwnership')) {
            Stop-InstallerError 'WritableDestination'
        }
    }
}

# Bounds elapsed time and both output streams. Only a child started here may be terminated.
function Invoke-InstallerCli {
    param([string]$Executable, [string]$Arguments)
    $start = New-Object Diagnostics.ProcessStartInfo
    $start.FileName = $Executable
    $start.Arguments = $Arguments
    $start.WorkingDirectory = Split-Path -Parent $Executable
    $start.UseShellExecute = $false
    $start.CreateNoWindow = $true
    $start.RedirectStandardOutput = $true
    $start.RedirectStandardError = $true
    $start.StandardOutputEncoding = $utf8
    $start.StandardErrorEncoding = $utf8
    $process = [Diagnostics.Process]::Start($start)
    try {
        $readers = @($process.StandardOutput, $process.StandardError)
        $buffers = @((New-Object char[] 4096), (New-Object char[] 4096))
        $texts = @((New-Object Text.StringBuilder), (New-Object Text.StringBuilder))
        $pending = @($readers[0].ReadAsync($buffers[0], 0, 4096), $readers[1].ReadAsync($buffers[1], 0, 4096))
        $clock = [Diagnostics.Stopwatch]::StartNew()
        while ($pending[0] -or $pending[1] -or -not $process.HasExited) {
            if ($clock.Elapsed.TotalSeconds -ge 30) { Stop-InstallerError 'CliTimeout' @($Arguments) }
            for ($i = 0; $i -lt 2; $i++) {
                if ($pending[$i] -and $pending[$i].IsCompleted) {
                    $count = $pending[$i].GetAwaiter().GetResult()
                    $pending[$i] = $null
                    if ($count) {
                        if ($texts[$i].Length + $count -gt 65536) { Stop-InstallerError 'CliOutputLimit' }
                        $null = $texts[$i].Append($buffers[$i], 0, $count)
                        $pending[$i] = $readers[$i].ReadAsync($buffers[$i], 0, 4096)
                    }
                }
            }
            Start-Sleep -Milliseconds 10
        }
        if ($process.ExitCode -ne 0) {
            Stop-InstallerError 'CliFailed' @($Arguments, $process.ExitCode, $texts[1].ToString().Trim())
        }
        return $texts[0].ToString().Trim()
    } finally {
        if (-not $process.HasExited) { $process.Kill(); $null = $process.WaitForExit(1000) }
        $process.Dispose()
    }
}

# Downloads only from GitHub over HTTPS, with a deadline, byte bound, and bounded redirects.
function Receive-InstallerFile {
    param([string]$Uri, [string]$Destination, [long]$MaxBytes, [switch]$BinaryAsset)
    $timeout = New-Object Threading.CancellationTokenSource
    $timeout.CancelAfter(120000)
    $clock = [Diagnostics.Stopwatch]::StartNew()
    try {
        for ($redirect = 0; $redirect -le 5; $redirect++) {
            $address = [uri]$Uri
            if ($address.Scheme -ne 'https' -or $address.Port -ne 443 -or $address.UserInfo -or
                $address.Host -notin @('api.github.com', 'github.com', 'release-assets.githubusercontent.com', 'objects.githubusercontent.com')) {
                Stop-InstallerError 'ReleaseHttps'
            }
            $request = New-Object Net.Http.HttpRequestMessage([Net.Http.HttpMethod]::Get, $address)
            $request.Headers.UserAgent.ParseAdd('fiddler-classic-cli-installer')
            if ($address.Host -eq 'api.github.com') {
                $accept = if ($BinaryAsset) { 'application/octet-stream' } else { 'application/vnd.github+json' }
                $request.Headers.Accept.ParseAdd($accept)
                if ($env:GITHUB_TOKEN) { $request.Headers.Authorization = New-Object Net.Http.Headers.AuthenticationHeaderValue('Bearer', $env:GITHUB_TOKEN) }
            }
            $response = $null
            try {
                $sendTask = $httpClient.SendAsync($request, [Net.Http.HttpCompletionOption]::ResponseHeadersRead, $timeout.Token)
                $response = Wait-InstallerTask $sendTask $clock 120000 $null
                if ([int]$response.StatusCode -in @(301, 302, 303, 307, 308)) {
                    if (-not $response.Headers.Location) { Stop-InstallerError 'RedirectLocation' }
                    $Uri = (New-Object uri($address, $response.Headers.Location)).AbsoluteUri
                    continue
                }
                $null = $response.EnsureSuccessStatusCode()
                if ($response.Content.Headers.ContentLength -gt $MaxBytes) { Stop-InstallerError 'DownloadLimit' }
                $inputStream = Wait-InstallerTask ($response.Content.ReadAsStreamAsync()) $clock 120000 $response
                $outputStream = [IO.File]::Open($Destination, [IO.FileMode]::CreateNew)
                try {
                    $buffer = New-Object byte[] 81920
                    $total = 0L
                    while (($count = Wait-InstallerTask ($inputStream.ReadAsync($buffer, 0, $buffer.Length, $timeout.Token)) $clock 120000 $response) -gt 0) {
                        $total += $count
                        if ($total -gt $MaxBytes) { Stop-InstallerError 'DownloadLimit' }
                        $outputStream.Write($buffer, 0, $count)
                    }
                } finally { $outputStream.Dispose(); $inputStream.Dispose() }
                return
            } finally { if ($response) { $response.Dispose() }; $request.Dispose() }
        }
        Stop-InstallerError 'RedirectLimit'
    } finally { $timeout.Dispose() }
}

# Downloads and verifies the one standalone executable before any CLI invocation.
function Receive-InstallerRelease {
    param([string]$Repository, [string]$Version, [string]$Destination)
    $releaseRoute = if ($Version -eq 'latest') { 'latest' } else { 'tags/' + [uri]::EscapeDataString($Version) }
    Receive-InstallerFile "https://api.github.com/repos/$Repository/releases/$releaseRoute" "$Destination/release.json" 4MB
    $release = [IO.File]::ReadAllText("$Destination/release.json") | ConvertFrom-Json
    if ($release.draft -or [string]::IsNullOrWhiteSpace($release.tag_name) -or
        ($Version -ne 'latest' -and $release.tag_name -cne $Version)) { Stop-InstallerError 'UnexpectedRelease' }
    $found = @($release.assets | Where-Object { $_.name -ceq 'fiddler-classic-cli.exe' })
    if ($found.Count -gt 1) { Stop-InstallerError 'DuplicateAssets' }
    if ($found.Count -eq 0) {
        Stop-InstallerError 'ExecutableMissing'
    }
    $asset = $found[0]
    if ($asset.state -cne 'uploaded') { Stop-InstallerError 'AssetIncomplete' }
    if ($asset.digest -isnot [string] -or $asset.digest -cnotmatch '\Asha256:([A-Fa-f0-9]{64})\z') {
        Stop-InstallerError 'AssetDigest'
    }
    $expectedHash = $matches[1]
    $downloadUri = $null
    $expectedPath = "/$Repository/releases/download/$([uri]::EscapeDataString($release.tag_name))/fiddler-classic-cli.exe"
    if (-not [uri]::TryCreate([string]$asset.browser_download_url, [UriKind]::Absolute, [ref]$downloadUri) -or
        $downloadUri.Scheme -ne 'https' -or $downloadUri.Port -ne 443 -or
        $downloadUri.UserInfo -or $downloadUri.Host -ne 'github.com' -or
        $downloadUri.AbsolutePath -cne $expectedPath -or $downloadUri.Query -or $downloadUri.Fragment) {
        Stop-InstallerError 'AssetUrl'
    }
    $source = Join-Path $Destination 'fiddler-classic-cli.exe'
    if ($env:GITHUB_TOKEN) {
        if ([string]$asset.id -notmatch '^[1-9][0-9]*$') { Stop-InstallerError 'AssetId' }
        Receive-InstallerFile "https://api.github.com/repos/$Repository/releases/assets/$($asset.id)" $source 512MB -BinaryAsset
    } else {
        Receive-InstallerFile $downloadUri.AbsoluteUri $source 512MB
    }
    if ((Get-FileHash -LiteralPath $source -Algorithm SHA256).Hash -ine $expectedHash) {
        Stop-InstallerError 'ExecutableHash'
    }
    return $source
}

# Explicit local ZIP input requires one checksum entry with its exact filename.
function Confirm-InstallerChecksum {
    param([string]$Archive, [string]$Manifest)
    Assert-NoReparsePoint $Manifest
    if (-not (Test-Path -LiteralPath $Manifest -PathType Leaf) -or (Get-Item -LiteralPath $Manifest).Length -gt 1MB) {
        Stop-InstallerError 'ManifestRequired'
    }
    $entries = New-Object 'Collections.Generic.Dictionary[string,string]' ([StringComparer]::Ordinal)
    foreach ($line in [IO.File]::ReadAllLines($Manifest)) {
        if (-not $line.Trim()) { continue }
        if ($line -notmatch '^([A-Fa-f0-9]{64})\s+\*?([^\r\n]+)$') { Stop-InstallerError 'ManifestInvalid' }
        if ($entries.ContainsKey($matches[2])) { Stop-InstallerError 'ManifestDuplicate' }
        $entries.Add($matches[2], $matches[1].ToLowerInvariant())
    }
    $name = [IO.Path]::GetFileName($Archive)
    if (-not $entries.ContainsKey($name)) { Stop-InstallerError 'ManifestEntry' @($name) }
    $actual = (Get-FileHash -LiteralPath $Archive -Algorithm SHA256).Hash.ToLowerInvariant()
    if ($actual -cne $entries[$name]) {
        Stop-InstallerError 'ArchiveHash' @($name)
    }
}

# Validates the entire ZIP before extraction, including entries that are not runtime files.
function Expand-InstallerArchive {
    param([string]$Archive, [string]$Destination)
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $zip = [IO.Compression.ZipFile]::OpenRead($Archive)
    try {
        if ($zip.Entries.Count -gt 10000) { Stop-InstallerError 'ArchiveCount' }
        $names = @{}
        $total = 0L
        foreach ($entry in $zip.Entries) {
            $name = $entry.FullName.Replace('\', '/')
            $parts = $name.TrimEnd('/').Split('/')
            $total += $entry.Length
            if ($total -gt 1GB -or $entry.Length -gt 512MB) { Stop-InstallerError 'ArchiveSize' }
            if (-not $name -or $name.StartsWith('/') -or $name -match '[\x00-\x1f\x7f<>:"|?*]' -or
                @($parts | Where-Object { $_ -in @('', '.', '..') -or $_ -match '[. ]$' -or
                    $_ -match "^(?i:CON|PRN|AUX|NUL|CLOCK\$|CONIN\$|CONOUT\$|COM[1-9$([char]0x00B9)$([char]0x00B2)$([char]0x00B3)]|LPT[1-9$([char]0x00B9)$([char]0x00B2)$([char]0x00B3)])(?:[ .]|$)" }).Count -or
                $parts -icontains 'Fiddler.exe') { Stop-InstallerError 'ArchivePath' }
            if ((($entry.ExternalAttributes -shr 16) -band 0xF000) -eq 0xA000 -or
                ($entry.ExternalAttributes -band [int][IO.FileAttributes]::ReparsePoint)) { Stop-InstallerError 'ArchiveLinks' }
            $key = $name.TrimEnd('/')
            if ($names.ContainsKey($key)) { Stop-InstallerError 'ArchiveDuplicate' }
            $names[$key] = $name.EndsWith('/')
        }
        foreach ($name in @($names.Keys)) {
            $parent = $name
            while ($parent.Contains('/')) {
                $parent = $parent.Substring(0, $parent.LastIndexOf('/'))
                if ($names.ContainsKey($parent) -and -not $names[$parent]) { Stop-InstallerError 'ArchiveCollision' }
            }
        }
        # Stream each entry while enforcing actual decompressed byte bounds rather than trusting ZIP headers.
        $null = [IO.Directory]::CreateDirectory($Destination)
        $destRoot = [IO.Path]::GetFullPath($Destination).TrimEnd('\', '/') + [IO.Path]::DirectorySeparatorChar
        $buffer = New-Object byte[] 81920
        $actualTotal = 0L
        foreach ($entry in $zip.Entries) {
            $relative = $entry.FullName.Replace('\', '/')
            $targetPath = [IO.Path]::GetFullPath((Join-Path $Destination $relative))
            if (-not $targetPath.StartsWith($destRoot, [StringComparison]::OrdinalIgnoreCase)) { Stop-InstallerError 'ArchivePath' }
            if ($relative.EndsWith('/')) {
                $null = [IO.Directory]::CreateDirectory($targetPath)
                continue
            }
            $parentDir = Split-Path -Parent $targetPath
            if ($parentDir) { $null = [IO.Directory]::CreateDirectory($parentDir) }
            $entryStream = $entry.Open()
            $fileStream = [IO.File]::Open($targetPath, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write, [IO.FileShare]::None)
            try {
                $entryBytes = 0L
                while (($read = $entryStream.Read($buffer, 0, $buffer.Length)) -gt 0) {
                    $entryBytes += $read
                    $actualTotal += $read
                    if ($entryBytes -gt 512MB -or $actualTotal -gt 1GB) { Stop-InstallerError 'ArchiveSize' }
                    $fileStream.Write($buffer, 0, $read)
                }
            } finally { $fileStream.Dispose(); $entryStream.Dispose() }
        }
    } finally { $zip.Dispose() }
}

# Preserves PATH spelling and order outside the fixed entry and recognized old installations.
function Get-InstallerPath {
    param([string]$Value, [string]$Directory)
    $kept = New-Object 'Collections.Generic.List[string]'
    foreach ($entry in ($Value -split ';')) {
        $remove = $false
        try {
            $candidate = [Environment]::ExpandEnvironmentVariables($entry.Trim().Trim('"'))
            $candidate = Get-SafePath $candidate
            $remove = $candidate -ieq $Directory
            if (-not $remove -and (Split-Path -Parent $candidate) -ieq $Directory -and
                (Split-Path -Leaf $candidate) -match '^\d+(?:\.\d+){1,3}(?:[-+_][0-9A-Za-z._-]+)?$' -and
                (Test-Path -LiteralPath "$candidate/install.ps1" -PathType Leaf) -and
                ((Test-Path -LiteralPath "$candidate/fiddler-classic.exe" -PathType Leaf) -or
                    (Test-Path -LiteralPath "$candidate/fiddler-classic-cli.exe" -PathType Leaf))) { $remove = $true }
        } catch { $remove = $false }
        if (-not $remove) { $kept.Add($entry) }
    }
    if ([string]::IsNullOrEmpty($Value)) { return $Directory }
    return (@($Directory) + $kept.ToArray()) -join ';'
}

# Quotes one Windows process argument for CommandLineToArgvW.
function Format-InstallerProcessArgument {
    param([string]$Value)
    $escaped = [regex]::Replace($Value, '(\\*)"', '$1$1\"')
    return '"' + [regex]::Replace($escaped, '(\\+)$', '$1$1') + '"'
}

# Finds the first available JS package runner executable on PATH (.exe preferred over .cmd/.bat).
function Find-InstallerSkillsRunner {
    $candidates = @(
        @{ Name = 'pnpx'; PrefixArgs = @('skills', 'add') }
        @{ Name = 'pnpm'; PrefixArgs = @('dlx', 'skills', 'add') }
        @{ Name = 'npx'; PrefixArgs = @('--yes', 'skills', 'add') }
        @{ Name = 'corepack'; PrefixArgs = @('pnpm', 'dlx', 'skills', 'add') }
    )
    foreach ($candidate in $candidates) {
        $commands = @(Get-Command -Name $candidate.Name -CommandType Application -ErrorAction SilentlyContinue |
            Where-Object { [IO.Path]::GetExtension($_.Source) -in @('.exe', '.cmd', '.bat') })
        if ($commands.Count -eq 0) { continue }
        $selected = $commands | Where-Object { [IO.Path]::GetExtension($_.Source) -ieq '.exe' } | Select-Object -First 1
        if (-not $selected) { $selected = $commands[0] }
        return [pscustomobject]@{
            Name = $candidate.Name
            Executable = $selected.Source
            PrefixArgs = $candidate.PrefixArgs
        }
    }
    return $null
}

# Uses the local checkout when running from a repository with skills/, unless -Repository was explicit.
function Get-InstallerSkillsSource {
    param([string]$Repository, [bool]$ExplicitRepository, [string]$ScriptDirectory = $PSScriptRoot)
    if (-not $ExplicitRepository -and $ScriptDirectory) {
        $repoRoot = Split-Path -Parent $ScriptDirectory
        if ($repoRoot) {
            $localSkill = Join-Path $repoRoot 'skills/fiddler-classic-cli/SKILL.md'
            if ([IO.File]::Exists($localSkill)) {
                $safeRoot = Get-SafePath $repoRoot
                Assert-NoReparsePoint $localSkill
                return $safeRoot
            }
        }
    }
    return $Repository
}

# Builds the skills CLI argument list; non-interactive mode installs globally without prompts.
function Get-InstallerSkillsArguments {
    param($Runner, [string]$Source, [bool]$NonInteractive)
    $arguments = New-Object 'Collections.Generic.List[string]'
    foreach ($prefix in $Runner.PrefixArgs) { $arguments.Add($prefix) }
    $arguments.Add($Source)
    $arguments.Add('--skill')
    $arguments.Add('fiddler-classic-cli')
    if ($NonInteractive) {
        $arguments.Add('--global')
        $arguments.Add('--yes')
    }
    return $arguments.ToArray()
}

# Formats a copy-pasteable manual retry command for notes and failure messages.
function Get-InstallerSkillsCommandLine {
    param($Runner, [string]$Source)
    $quotedSource = if ($Source -match '\s') { '"' + $Source + '"' } else { $Source }
    if ($Runner) {
        return "$($Runner.Name) $($Runner.PrefixArgs -join ' ') $quotedSource --skill fiddler-classic-cli"
    }
    return "npx skills add $quotedSource --skill fiddler-classic-cli"
}

# Runs the selected skills CLI either interactively on the console or non-interactively with bounds.
function Invoke-InstallerSkills {
    param($Runner, [string]$Source, [bool]$NonInteractive, [int]$TimeoutSeconds = 120)
    $arguments = Get-InstallerSkillsArguments $Runner $Source $NonInteractive
    if (-not $NonInteractive) {
        $hasNativeErrorVar = Test-Path variable:PSNativeCommandUseErrorActionPreference
        $previousNativeError = $null
        if ($hasNativeErrorVar) {
            $previousNativeError = $PSNativeCommandUseErrorActionPreference
            $PSNativeCommandUseErrorActionPreference = $false
        }
        try {
            $global:LASTEXITCODE = 0
            & $Runner.Executable @arguments
            $exitCode = if ($null -ne $LASTEXITCODE) { [int]$LASTEXITCODE } else { 0 }
        } finally {
            if ($hasNativeErrorVar) { $PSNativeCommandUseErrorActionPreference = $previousNativeError }
        }
        if ($exitCode -ne 0) {
            Stop-InstallerError 'SkillsRunnerFailed' @($Runner.Name, $exitCode, '')
        }
        return
    }
    $start = New-Object Diagnostics.ProcessStartInfo
    $extension = [IO.Path]::GetExtension($Runner.Executable)
    $formatted = ($arguments | ForEach-Object { Format-InstallerProcessArgument $_ }) -join ' '
    if ($extension -ieq '.cmd' -or $extension -ieq '.bat') {
        $start.FileName = Join-Path $env:SystemRoot 'System32/cmd.exe'
        $start.Arguments = '/d /s /c "' + (Format-InstallerProcessArgument $Runner.Executable) + ' ' + $formatted + '"'
    } else {
        $start.FileName = $Runner.Executable
        $start.Arguments = $formatted
    }
    $start.UseShellExecute = $false
    $start.CreateNoWindow = $true
    $start.RedirectStandardOutput = $true
    $start.RedirectStandardError = $true
    $start.StandardOutputEncoding = $utf8
    $start.StandardErrorEncoding = $utf8
    if ($Runner.Name -ceq 'corepack') {
        $start.EnvironmentVariables['COREPACK_ENABLE_DOWNLOAD_PROMPT'] = '0'
    }
    $process = [Diagnostics.Process]::Start($start)
    try {
        $readers = @($process.StandardOutput, $process.StandardError)
        $buffers = @((New-Object char[] 4096), (New-Object char[] 4096))
        $texts = @((New-Object Text.StringBuilder), (New-Object Text.StringBuilder))
        $pending = @($readers[0].ReadAsync($buffers[0], 0, 4096), $readers[1].ReadAsync($buffers[1], 0, 4096))
        $clock = [Diagnostics.Stopwatch]::StartNew()
        while ($pending[0] -or $pending[1] -or -not $process.HasExited) {
            if ($clock.Elapsed.TotalSeconds -ge $TimeoutSeconds) { Stop-InstallerError 'SkillsTimeout' @($Runner.Name) }
            for ($i = 0; $i -lt 2; $i++) {
                if ($pending[$i] -and $pending[$i].IsCompleted) {
                    $count = $pending[$i].GetAwaiter().GetResult()
                    $pending[$i] = $null
                    if ($count) {
                        if ($texts[$i].Length + $count -gt 262144) { Stop-InstallerError 'SkillsOutputLimit' }
                        $null = $texts[$i].Append($buffers[$i], 0, $count)
                        $pending[$i] = $readers[$i].ReadAsync($buffers[$i], 0, 4096)
                    }
                }
            }
            Start-Sleep -Milliseconds 10
        }
        if ($process.ExitCode -ne 0) {
            $detail = $texts[1].ToString().Trim()
            if (-not $detail) { $detail = $texts[0].ToString().Trim() }
            $suffix = if ($detail) { ': ' + $detail } else { '' }
            Stop-InstallerError 'SkillsRunnerFailed' @($Runner.Name, $process.ExitCode, $suffix)
        }
    } finally {
        if (-not $process.HasExited) { try { $process.Kill(); $null = $process.WaitForExit(1000) } catch { } }
        $process.Dispose()
    }
}

$stage = $null
$lock = $null
$httpClient = $null
$changes = New-Object 'Collections.Generic.List[object]'
$createdDirectories = New-Object 'Collections.Generic.List[string]'
$preserveStage = $false
$bridgeAttempted = $false
$cliCommitted = $false
$pathAttempted = $false
$failure = $null
$receipt = $null
try {
    Initialize-InstallerLocale -InvocationOverride $Locale -JsonOutput:$Json
    if ($PSBoundParameters.ContainsKey('Locale') -and [string]::IsNullOrEmpty($Locale)) { Stop-InstallerError 'LocaleInvalid' }
    if ($env:OS -ne 'Windows_NT' -or -not [Environment]::Is64BitOperatingSystem) { Stop-InstallerError 'WindowsRequired' }
    if ($Repository -notmatch '^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$') { Stop-InstallerError 'RepositoryInvalid' }
    if ($PSBoundParameters.ContainsKey('PackagePath') -and [string]::IsNullOrWhiteSpace($PackagePath)) { Stop-InstallerError 'PackageEmpty' }
    if ($PackagePath -and ($PSBoundParameters.ContainsKey('Version') -or $PSBoundParameters.ContainsKey('Repository'))) {
        Stop-InstallerError 'PackageConflict'
    }
    if ($Version -ne 'latest' -and $Version -notmatch '^v?\d+(?:\.\d+){2}(?:[-.][0-9A-Za-z]+)*$') { Stop-InstallerError 'VersionInvalid' }
    if ($PackagePath -and -not (Test-Path -LiteralPath $PackagePath)) { Stop-InstallerError 'PackageMissing' @($PackagePath) }
    $InstallDirectory = Get-SafePath $InstallDirectory
    foreach ($broad in @([IO.Path]::GetPathRoot($InstallDirectory), $env:USERPROFILE, $env:LOCALAPPDATA,
            $env:APPDATA, $env:ProgramFiles, [Environment]::GetFolderPath('ProgramFilesX86'), $env:WINDIR,
            [IO.Path]::GetTempPath(), "$env:LOCALAPPDATA/Programs")) {
        if ($broad) {
            $blocked = [IO.Path]::GetFullPath($broad).TrimEnd('\', '/')
            if ($blocked -ieq $InstallDirectory -or $blocked.StartsWith($InstallDirectory + '\', [StringComparison]::OrdinalIgnoreCase)) {
                Stop-InstallerError 'DedicatedDirectory'
            }
        }
    }
    if (-not (Test-Path -LiteralPath $InstallDirectory)) { New-PrivateDirectory $InstallDirectory }
    Assert-PrivateDestination $InstallDirectory
    $lockPath = Join-Path $InstallDirectory '.fiddler-classic-cli.install.lock'
    Assert-NoReparsePoint $lockPath
    $lock = [IO.File]::Open($lockPath, [IO.FileMode]::OpenOrCreate, [IO.FileAccess]::ReadWrite, [IO.FileShare]::None)
    $stage = Join-Path $InstallDirectory ('.fiddler-classic-cli-install-' + [guid]::NewGuid().ToString('N'))
    New-PrivateDirectory $stage
    New-PrivateDirectory "$stage/payload"
    New-PrivateDirectory "$stage/rollback"
    if ($PackagePath) {
        $resolvedSource = Resolve-Path -LiteralPath $PackagePath
        if ($resolvedSource.Provider.Name -ne 'FileSystem') { Stop-InstallerError 'PackageFilesystem' }
        $source = Get-SafePath $resolvedSource.ProviderPath
        if (-not (Test-Path -LiteralPath $source)) { Stop-InstallerError 'PackageMissing' @($PackagePath) }
        if ([IO.File]::Exists($source) -and [IO.Path]::GetExtension($source) -ieq '.zip') {
            # Check and execute the same private snapshot, even if the source is replaced concurrently.
            $manifest = Join-Path (Split-Path -Parent $source) 'SHA256SUMS'
            Assert-NoReparsePoint $manifest
            if (-not (Test-Path -LiteralPath $manifest -PathType Leaf) -or (Get-Item -LiteralPath $manifest).Length -gt 1MB) {
                Stop-InstallerError 'ManifestRequired'
            }
            Copy-Item -LiteralPath $source -Destination (Join-Path $stage ([IO.Path]::GetFileName($source)))
            Copy-Item -LiteralPath $manifest -Destination "$stage/SHA256SUMS"
            $source = Join-Path $stage ([IO.Path]::GetFileName($source))
            Confirm-InstallerChecksum $source "$stage/SHA256SUMS"
        }
    } else {
        Add-Type -AssemblyName System.Net.Http
        [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
        $handler = New-Object Net.Http.HttpClientHandler
        $handler.AllowAutoRedirect = $false
        $handler.UseCookies = $false
        $httpClient = New-Object Net.Http.HttpClient($handler)
        $httpClient.Timeout = [Threading.Timeout]::InfiniteTimeSpan
        $source = Receive-InstallerRelease $Repository $Version $stage
    }
    if ([IO.File]::Exists($source) -and [IO.Path]::GetExtension($source) -ieq '.zip') {
        Expand-InstallerArchive $source "$stage/expanded"
        $source = "$stage/expanded"
        if (-not ([IO.File]::Exists("$source/fiddler-classic-cli.exe") -or [IO.File]::Exists("$source/fiddler-classic.exe"))) {
            $children = @(Get-ChildItem -LiteralPath $source -Force)
            if ($children.Count -eq 1 -and $children[0].PSIsContainer) { $source = $children[0].FullName }
        }
    }
    if ([IO.Directory]::Exists($source)) {
        $executable = 'fiddler-classic-cli.exe'
        if (-not [IO.File]::Exists("$source/$executable")) { $executable = 'fiddler-classic.exe' }
        if (-not [IO.File]::Exists("$source/$executable")) { Stop-InstallerError 'PayloadMissing' }
        # Legacy apphosts keep their original DLL, deps, and runtimeconfig names.
        $files = @(Get-ChildItem -LiteralPath $source -File -Force | Where-Object {
                $_.Name -eq $executable -or $_.Extension -ieq '.dll' -or $_.Name -match '\.(deps\.json|runtimeconfig(?:\.dev)?\.json|exe\.config)$'
            })
        foreach ($file in $files) {
            Assert-NoReparsePoint $file.FullName
            $name = if ($file.Name -eq $executable) { 'fiddler-classic-cli.exe' } else { $file.Name }
            Copy-Item -LiteralPath $file.FullName -Destination (Join-Path "$stage/payload" $name)
        }
        if (Test-Path -LiteralPath "$source/bridge") {
            Assert-NoReparsePoint "$source/bridge"
            New-PrivateDirectory "$stage/payload/bridge"
            foreach ($name in @('FiddlerClassicCLI.Bridge.dll', 'FiddlerClassicCLI.Protocol.dll')) {
                Assert-NoReparsePoint "$source/bridge/$name"
                Copy-Item -LiteralPath "$source/bridge/$name" -Destination "$stage/payload/bridge/$name"
            }
        }
    } elseif ([IO.Path]::GetExtension($source) -ieq '.exe') {
        Copy-Item -LiteralPath $source -Destination "$stage/payload/fiddler-classic-cli.exe"
    } else { Stop-InstallerError 'PackageInvalid' }
    $reportedVersion = Invoke-InstallerCli "$stage/payload/fiddler-classic-cli.exe" '--version'
    if ($reportedVersion -notmatch '^\d+(?:\.\d+){1,3}(?:-[0-9A-Za-z]+(?:[.-][0-9A-Za-z]+)*)?(?:\+[0-9A-Za-z]+(?:[.-][0-9A-Za-z]+)*)?$') { Stop-InstallerError 'CandidateVersion' }
    $files = @(Get-ChildItem -LiteralPath "$stage/payload" -File -Recurse)
    foreach ($file in $files) {
        $relative = $file.FullName.Substring(([IO.Path]::GetFullPath("$stage/payload")).Length + 1)
        $target = Join-Path $InstallDirectory $relative
        Assert-NoReparsePoint $target
        $parent = Split-Path -Parent $target
        if (-not (Test-Path -LiteralPath $parent)) { New-PrivateDirectory $parent; $createdDirectories.Add($parent) }
        Assert-PrivateDestination $parent
        if ([IO.File]::Exists($target)) {
            Assert-PrivateDestination $target
            if ((Get-FileHash -LiteralPath $target).Hash -eq (Get-FileHash -LiteralPath $file.FullName).Hash) { continue }
            $backup = Join-Path "$stage/rollback" ([string]$changes.Count)
            try {
                [IO.File]::Replace($file.FullName, $target, $backup, $true)
            } catch {
                # ReplaceFileW can move the original to $backup before failing; restore or retain $stage for recovery.
                if ([IO.File]::Exists($backup)) {
                    if (-not [IO.File]::Exists($target)) {
                        try { [IO.File]::Move($backup, $target) }
                        catch { $preserveStage = $true }
                    } else {
                        $preserveStage = $true
                    }
                }
                throw
            }
        } else {
            $backup = $null
            [IO.File]::Move($file.FullName, $target)
        }
        $changes.Add([pscustomobject]@{ Target = $target; Backup = $backup })
    }
    $installedExecutable = Join-Path $InstallDirectory 'fiddler-classic-cli.exe'
    if ((Invoke-InstallerCli $installedExecutable '--version') -cne $reportedVersion) { Stop-InstallerError 'InstalledVersion' }
    $pathUpdated = $false
    $oldUserPathState = $null
    if (-not $NoPathUpdate) {
        $oldUserPathState = Get-UserEnvironmentPathState
        $oldProcessPath = $env:Path
        $newUserPath = Get-InstallerPath $oldUserPathState.Value $InstallDirectory
        $newProcessPath = Get-InstallerPath $oldProcessPath $InstallDirectory
        $pathAttempted = $true
        if (-not $oldUserPathState.Exists -or $newUserPath -cne $oldUserPathState.Value) {
            Set-UserEnvironmentPathState -Exists $true -Value $newUserPath -Kind $oldUserPathState.Kind
            $pathUpdated = $true
        }
        if ($newProcessPath -cne $oldProcessPath) { $env:Path = $newProcessPath; $pathUpdated = $true }
    }
    # Bridge deployment has its own side effects. Keep the verified CLI if bridge setup fails.
    $cliCommitted = $true
    if (-not $SkipBridge) {
        $bridgeAttempted = $true
        $null = Invoke-InstallerCli $installedExecutable 'bridge install --json'
    }
    $receipt = [ordered]@{ installDirectory = $InstallDirectory; executablePath = $installedExecutable;
        version = $reportedVersion; bridgeInstalled = -not $SkipBridge.IsPresent; pathUpdated = $pathUpdated;
        skillsInstalled = $false }
} catch {
    $failure = if ($script:InstallerMessages) { Format-InstallerError $_.Exception } else { 'Installer.CatalogUnavailable' }
    if ($pathAttempted -and -not $cliCommitted -and $oldUserPathState) {
        try {
            Set-UserEnvironmentPathState -Exists $oldUserPathState.Exists -Value $oldUserPathState.Value -Kind $oldUserPathState.Kind
            $env:Path = $oldProcessPath
        } catch { $failure += Get-InstallerText 'PathRestoreFailed' @((Format-InstallerError $_.Exception)) }
    }
    for ($i = $changes.Count - 1; -not $cliCommitted -and $i -ge 0; $i--) {
        $change = $changes[$i]
        try {
            Assert-NoReparsePoint $change.Target
            if ($change.Backup) {
                if ([IO.File]::Exists($change.Target)) { [IO.File]::Replace($change.Backup, $change.Target, [NullString]::Value, $true) }
                else { [IO.File]::Move($change.Backup, $change.Target) }
            } else { Remove-Item -LiteralPath $change.Target -Force }
        } catch { $preserveStage = $true; $failure += Get-InstallerText 'RollbackFailed' @($change.Target, (Format-InstallerError $_.Exception)) }
    }
    for ($i = $createdDirectories.Count - 1; -not $cliCommitted -and $i -ge 0; $i--) {
        $directory = $createdDirectories[$i]
        try {
            if ([IO.Directory]::Exists($directory) -and @(Get-ChildItem -LiteralPath $directory -Force).Count -eq 0) { [IO.Directory]::Delete($directory) }
        } catch { }
    }
    if ($bridgeAttempted) {
        $failure = Get-InstallerText 'BridgeFailed' @($installedExecutable, $failure)
    }
} finally {
    if ($httpClient) { $httpClient.Dispose() }
    if ($stage -and -not $preserveStage) {
        try {
            Assert-NoReparsePoint $stage
            $stageFull = [IO.Path]::GetFullPath($stage)
            if ((Split-Path -Parent $stageFull) -ine $InstallDirectory -or (Split-Path -Leaf $stageFull) -notmatch '^\.fiddler-classic-cli-install-[a-f0-9]{32}$') { Stop-InstallerError 'StagingUnexpected' }
            Remove-Item -LiteralPath $stageFull -Recurse -Force
        } catch { [Console]::Error.WriteLine((Get-InstallerText 'StagingRetained' @($stage, (Format-InstallerError $_.Exception)))) }
    }
    if ($preserveStage) { [Console]::Error.WriteLine((Get-InstallerText 'RollbackRetained' @($stage))) }
    if ($lock) { $lock.Dispose() }
}
try {
    if ($failure) { [Console]::Error.WriteLine($failure); exit 1 }
    if (-not $Json) { [Console]::WriteLine((Get-InstallerText 'Installed' @($receipt.version, $receipt.installDirectory))) }
    if (-not $SkipSkills) {
        $skillsRunner = $null
        $manualCommand = Get-InstallerSkillsCommandLine -Runner $null -Source $Repository
        try {
            $skillsSource = Get-InstallerSkillsSource -Repository $Repository -ExplicitRepository $PSBoundParameters.ContainsKey('Repository')
            $skillsRunner = Find-InstallerSkillsRunner
            $manualCommand = Get-InstallerSkillsCommandLine -Runner $skillsRunner -Source $skillsSource
            if (-not $skillsRunner) {
                if (-not $Json) { [Console]::WriteLine((Get-InstallerText 'SkillsSkippedNoRunner' @($manualCommand))) }
            } else {
                $nonInteractive = $Json.IsPresent -or [Console]::IsInputRedirected -or [Console]::IsOutputRedirected -or -not [Environment]::UserInteractive
                if (-not $Json) { [Console]::WriteLine((Get-InstallerText 'SkillsInstalling' @($skillsRunner.Name))) }
                Invoke-InstallerSkills -Runner $skillsRunner -Source $skillsSource -NonInteractive $nonInteractive
                $receipt.skillsInstalled = $true
            }
        } catch {
            $skillsError = Format-InstallerError $_.Exception
            if ($Json) {
                [Console]::Error.WriteLine((Get-InstallerText 'SkillsFailed' @($receipt.executablePath, $skillsError, $manualCommand)))
                exit 1
            }
            [Console]::Error.WriteLine((Get-InstallerText 'SkillsWarning' @($skillsError, $manualCommand)))
        }
    }
    if ($Json) { [Console]::WriteLine(($receipt | ConvertTo-Json -Compress)) }
} finally {
    Restore-InstallerConsole
}
