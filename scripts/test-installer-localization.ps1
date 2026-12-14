# Exercises installer presentation, restricted catalog loading, and standalone use in temporary directories.
<#
.SYNOPSIS
Runs installer localization checks in the current PowerShell runtime (5.1 or 7).

.PARAMETER ExecutablePath
Optional trusted release executable supplied by the caller. Installs only into a private
temporary directory with -SkipBridge and -NoPathUpdate; never deploys a live bridge.
#>
[CmdletBinding()]
param([string]$ExecutablePath)

$ErrorActionPreference = 'Stop'
if ($env:OS -ne 'Windows_NT') { throw 'Installer checks require Windows.' }
$installer = Join-Path $PSScriptRoot 'install.ps1'
$tokens = $null
$parseErrors = $null
$ast = [Management.Automation.Language.Parser]::ParseFile($installer, [ref]$tokens, [ref]$parseErrors)
if ($parseErrors.Count) { throw ($parseErrors | Out-String) }
$functions = @{}
foreach ($definition in $ast.FindAll({ param($node) $node -is [Management.Automation.Language.FunctionDefinitionAst] }, $false)) {
    $functions[$definition.Name] = $definition.Extent.Text
    # The trusted checkout's helpers are loaded without running the installation bootstrap.
    . ([scriptblock]::Create($definition.Extent.Text))
}
$utf8 = New-Object Text.UTF8Encoding($false)
$originalLocalAppData = $env:LOCALAPPDATA
$originalUserPath = [Environment]::GetEnvironmentVariable('Path', 'User')
$originalProcessPath = $env:Path
$originalUiCulture = [Threading.Thread]::CurrentThread.CurrentUICulture
$testRoot = Join-Path ([IO.Path]::GetTempPath()) ('fiddler-installer-localization-test-' + [guid]::NewGuid().ToString('N'))
Assert-NoReparsePoint $testRoot
New-PrivateDirectory $testRoot
$fixtureRoot = Join-Path $testRoot 'checkout'
$scriptDirectory = Join-Path $fixtureRoot 'scripts'
$profileDirectory = Join-Path $testRoot 'profile'
$script:FixtureCatalogRequests = New-Object 'Collections.Generic.List[string]'

function Assert {
    param([bool]$Condition, [string]$Message)
    if (-not $Condition) { throw $Message }
}

function Assert-Rejected {
    param([scriptblock]$Action)
    $failed = $false
    try { $null = & $Action } catch { $failed = $true }
    Assert $failed 'Unsafe or malformed catalog was accepted.'
}

# Runs a child shell with a private preference directory and captures both streams.
function Invoke-InstallerFixture {
    param([string[]]$Arguments, [string]$ScriptPath = (Join-Path $scriptDirectory 'install.ps1'), [string]$Source)
    $quotedArguments = @($Arguments | ForEach-Object {
        if ($_ -match '^-[A-Za-z][A-Za-z0-9]*$') { $_ } else { "'" + $_.Replace("'", "''") + "'" }
    }) -join ' '
    $wrapper = $null
    if ($Source) {
        $encodedSource = [Convert]::ToBase64String($utf8.GetBytes($Source))
        $command = '& ([scriptblock]::Create([Text.Encoding]::UTF8.GetString([Convert]::FromBase64String(''' + $encodedSource + ''')))) ' + $quotedArguments
    } else {
        $command = "& '" + $ScriptPath.Replace("'", "''") + "' " + $quotedArguments
    }
    $start = New-Object Diagnostics.ProcessStartInfo
    $start.FileName = Join-Path $PSHOME $(if ($PSVersionTable.PSVersion.Major -le 5) { 'powershell.exe' } else { 'pwsh.exe' })
    if ($Source) {
        # Large standalone sources exceed Windows' command-line limit; the wrapper is test data.
        $wrapper = Join-Path $testRoot ('invoke-' + [guid]::NewGuid().ToString('N') + '.ps1')
        [IO.File]::WriteAllText($wrapper, $command, $utf8)
        $start.Arguments = '-NoProfile -NonInteractive -ExecutionPolicy Bypass -File "' + $wrapper + '"'
    } else {
        $start.Arguments = '-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand ' +
            [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($command))
    }
    $start.UseShellExecute = $false
    $start.CreateNoWindow = $true
    $start.RedirectStandardOutput = $true
    $start.RedirectStandardError = $true
    $start.StandardOutputEncoding = $utf8
    $start.StandardErrorEncoding = $utf8
    $start.EnvironmentVariables['LOCALAPPDATA'] = $profileDirectory
    $start.EnvironmentVariables['APPDATA'] = Join-Path $profileDirectory 'roaming'
    $start.EnvironmentVariables['USERPROFILE'] = $profileDirectory
    $start.EnvironmentVariables['PSModuleAnalysisCachePath'] = Join-Path $testRoot 'ModuleAnalysisCache'
    $start.EnvironmentVariables['DOTNET_BUNDLE_EXTRACT_BASE_DIR'] = Join-Path $testRoot 'bundles'
    $process = [Diagnostics.Process]::Start($start)
    try {
        $stdout = $process.StandardOutput.ReadToEndAsync()
        $stderr = $process.StandardError.ReadToEndAsync()
        if (-not $process.WaitForExit(60000)) { $process.Kill(); throw 'Installer localization fixture timed out.' }
        return [pscustomobject]@{ ExitCode = $process.ExitCode; Stdout = $stdout.GetAwaiter().GetResult(); Stderr = $stderr.GetAwaiter().GetResult() }
    } finally {
        $process.Dispose()
        if ($wrapper) { Remove-Item -LiteralPath $wrapper -Force }
    }
}

# Uses queued in-memory responses; no fixture request reaches a network socket.
function Initialize-CatalogNetworkFixture {
    Add-Type -AssemblyName System.Net.Http
    $code = @'
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
public sealed class InstallerCatalogNetworkFixture : HttpMessageHandler {
    public readonly Queue<HttpResponseMessage> Responses = new Queue<HttpResponseMessage>();
    public readonly List<string> Urls = new List<string>();
    public readonly List<bool> Credentials = new List<bool>();
    public readonly List<bool> Cancellable = new List<bool>();
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token) {
        Urls.Add(request.RequestUri.AbsoluteUri);
        Credentials.Add(request.Headers.Authorization != null || request.Headers.Contains("Cookie"));
        Cancellable.Add(token.CanBeCanceled);
        if (Responses.Count == 0) throw new InvalidOperationException("Unexpected fixture request.");
        return Task.FromResult(Responses.Dequeue());
    }
}
'@
    if ($PSVersionTable.PSVersion.Major -le 5) { Add-Type -ReferencedAssemblies System.Net.Http -TypeDefinition $code }
    else { Add-Type -TypeDefinition $code }
}

function Invoke-CatalogNetworkFixture {
    param([byte[]]$Bytes, [int]$Status = 200, [long]$DeclaredLength = -1, [switch]$Reject)
    $handler = New-Object InstallerCatalogNetworkFixture
    $response = New-Object Net.Http.HttpResponseMessage([Net.HttpStatusCode]$Status)
    $response.Content = New-Object Net.Http.ByteArrayContent(,$Bytes)
    if ($DeclaredLength -ge 0) { $response.Content.Headers.ContentLength = $DeclaredLength }
    if ($Status -eq 302) { $response.Headers.Location = [uri]'https://example.invalid/untrusted.psd1' }
    $handler.Responses.Enqueue($response)
    $client = New-Object Net.Http.HttpClient($handler)
    $originalToken = $env:GITHUB_TOKEN
    try {
        $env:GITHUB_TOKEN = 'inert-catalog-fixture-token'
        if ($Reject) { Assert-Rejected { Receive-InstallerCatalog 'zh-Hans' $client } }
        else {
            $text = Receive-InstallerCatalog 'zh-Hans' $client
            Assert ($text -ceq $utf8.GetString($Bytes)) 'Catalog download changed UTF-8 data.'
            $null = Import-InstallerCatalog $text
        }
        Assert ($handler.Urls.Count -eq 1) 'Catalog loader followed a redirect or retried an uncertain request.'
        Assert ($handler.Urls[0] -ceq 'https://raw.githubusercontent.com/SpecterShell/FiddlerClassicCLI/main/locales/zh-Hans/Installer.psd1') 'Catalog source was not the fixed HTTPS endpoint.'
        Assert (-not $handler.Credentials[0]) 'Catalog request forwarded credentials.'
        Assert ($handler.Cancellable[0]) 'Catalog request has no cancellation deadline.'
    } finally {
        $env:GITHUB_TOKEN = $originalToken
        $client.Dispose()
        while ($handler.Responses.Count) { $handler.Responses.Dequeue().Dispose() }
    }
}

try {
    foreach ($directory in @($fixtureRoot, $scriptDirectory, $profileDirectory, (Join-Path $profileDirectory 'FiddlerClassicCLI'),
            (Join-Path $fixtureRoot 'locales'), (Join-Path $fixtureRoot 'locales/en'), (Join-Path $fixtureRoot 'locales/zh-Hans'))) {
        New-PrivateDirectory $directory
    }
    $env:LOCALAPPDATA = $profileDirectory
    $preferencePath = Join-Path $profileDirectory 'FiddlerClassicCLI/config.json'
    $englishText = Read-InstallerData (Join-Path (Split-Path -Parent $PSScriptRoot) 'locales/en/Installer.psd1') 128KB
    $chineseText = Read-InstallerData (Join-Path (Split-Path -Parent $PSScriptRoot) 'locales/zh-Hans/Installer.psd1') 128KB
    $english = Import-InstallerCatalog $englishText
    $chinese = Import-InstallerCatalog $chineseText
    Assert ($english.Count -eq $chinese.Count) 'Catalog key counts differ.'
    Assert ($chinese.Installed -match '[\u4e00-\u9fff]') 'Windows PowerShell lost Chinese UTF-8 data.'
    foreach ($locale in (Get-InstallerSupportedLocales)) {
        $catalogPath = Join-Path (Split-Path -Parent $PSScriptRoot) "locales/$locale/Installer.psd1"
        Assert ([IO.File]::Exists($catalogPath)) "Missing installer catalog for locale: $locale"
        $loaded = Import-InstallerCatalog (Read-InstallerData $catalogPath 128KB)
        Assert ($loaded.Count -eq $english.Count) "Catalog key count mismatch for locale: $locale"
    }
    Assert-Rejected { Import-InstallerCatalog ($englishText + "`nGet-Process") }
    Assert-Rejected { Import-InstallerCatalog ($englishText.Replace('LocaleInvalid =', 'UnknownKey =')) }
    Assert-Rejected { Import-InstallerCatalog ($englishText.Replace('LocaleInvalid =', 'localeinvalid =')) }
    Assert-Rejected { Import-InstallerCatalog ($englishText.Replace("'CLI output exceeded 64 KiB.'", '42')) }
    Assert-Rejected { Import-InstallerCatalog ($englishText.Replace("'CLI output exceeded 64 KiB.'", '@{}')) }
    Assert-Rejected { Import-InstallerCatalog ($englishText.Replace("'CLI output exceeded 64 KiB.'", "`"`$env:USERNAME`"")) }
    Assert-Rejected { Import-InstallerCatalog ($englishText.Replace('{1}', '{5}')) }
    Assert-Rejected { Import-InstallerCatalog ($englishText.Replace('{1}', 'missing')) }
    Assert-Rejected { Import-InstallerCatalog ($englishText.Replace('{1}', '{broken}')) }
    Assert-Rejected { Import-InstallerCatalog ('#' * (128KB + 1)) }
    Assert-Rejected { Import-InstallerCatalog ($englishText.Replace("'CLI output exceeded 64 KiB.'", "'" + ('x' * 8193) + "'")) }
    $sentinel = Join-Path $testRoot 'executed.txt'
    $unsafe = $englishText.Replace("'CLI output exceeded 64 KiB.'", "([IO.File]::WriteAllText('" + $sentinel.Replace("'", "''") + "','unsafe'))")
    Assert-Rejected { Import-InstallerCatalog $unsafe }
    Assert (-not [IO.File]::Exists($sentinel)) 'Catalog input executed code.'
    Write-Host 'PASS string-only imports, UTF-8, exact schema, placeholders, bounds, and code rejection'

    Assert ((Read-InstallerPreference) -ceq 'system') 'Missing preference did not use system.'
    [IO.File]::WriteAllText($preferencePath, '{"HttpPort":8877,"HttpBearerToken":"inert-token","Locale":"ZH-hans"}', $utf8)
    Assert ((Read-InstallerPreference) -ceq 'ZH-hans') 'Case-insensitive saved preference was rejected.'
    [IO.File]::WriteAllText($preferencePath, '{"locale":"zh-Hans"}', $utf8)
    Assert ((Read-InstallerPreference) -ceq 'zh-Hans') 'Case-insensitive Locale property name was rejected.'
    [IO.File]::WriteAllText($preferencePath, '{"HttpPort":8877,"Locale":"zh-Hans"}', (New-Object Text.UTF8Encoding($true)))
    Assert ((Read-InstallerPreference) -ceq 'zh-Hans') 'UTF-8 BOM config.json was rejected.'
    Assert ((Resolve-InstallerLocale 'EN' 'zh-Hans') -ceq 'en') 'Explicit override did not win.'
    Assert ((Resolve-InstallerLocale '' (Read-InstallerPreference)) -ceq 'zh-Hans') 'Saved preference did not win.'
    foreach ($pair in @(
            @('zh-CN', 'zh-Hans'), @('zh-SG', 'zh-Hans'), @('zh-Hans', 'zh-Hans'), @('zh-Hans-CN', 'zh-Hans'), @('zh-Hans-SG', 'zh-Hans'),
            @('zh-TW', 'zh-Hant'), @('zh-HK', 'zh-Hant'), @('zh-MO', 'zh-Hant'), @('zh-Hant', 'zh-Hant'),
            @('ja-JP', 'ja'), @('ko-KR', 'ko'), @('de-DE', 'de'), @('de-AT', 'de'),
            @('fr-FR', 'fr'), @('fr-CA', 'fr'), @('es-ES', 'es'), @('es-MX', 'es'),
            @('pt-BR', 'pt-BR'), @('pt-PT', 'pt-BR'), @('ru-RU', 'ru'), @('it-IT', 'it'),
            @('pl-PL', 'pl'), @('tr-TR', 'tr'), @('cs-CZ', 'cs'),
            @('en-US', 'en'), @('en-GB', 'en'), @('nl-NL', 'en'), @('zh', 'en'), @('', 'en'))) {
        Assert ((Resolve-InstallerLocale 'system' 'zh-Hans' ([Globalization.CultureInfo]::GetCultureInfo($pair[0]))) -ceq $pair[1]) "Incorrect system locale resolution for $($pair[0]): expected $($pair[1])"
    }
    [IO.File]::WriteAllText($preferencePath, '{"Locale":"invalid"}', $utf8)
    Assert ((Read-InstallerPreference) -ceq 'system') 'Invalid saved preference did not use system.'
    [IO.File]::WriteAllText($preferencePath, '{"HttpPort":8877}', $utf8)
    Assert ((Read-InstallerPreference) -ceq 'system') 'Missing Locale property did not use system.'
    [IO.File]::WriteAllText($preferencePath, '{"Locale":123}', $utf8)
    Assert ((Read-InstallerPreference) -ceq 'system') 'Non-string Locale property did not use system.'
    [IO.File]::WriteAllText($preferencePath, '{"Locale":null}', $utf8)
    Assert ((Read-InstallerPreference) -ceq 'system') 'Null Locale property did not use system.'
    [IO.File]::WriteAllText($preferencePath, '[{"Locale":"zh-Hans"}]', $utf8)
    Assert ((Read-InstallerPreference) -ceq 'system') 'Array JSON did not use system.'
    [IO.File]::WriteAllText($preferencePath, '{corrupt json', $utf8)
    Assert ((Read-InstallerPreference) -ceq 'system') 'Corrupt config.json did not use system.'
    $jsonPrefix = '{"Locale":"zh-Hans","Padding":"'
    $jsonSuffix = '"}'
    $exactPadding = 262144 - $jsonPrefix.Length - $jsonSuffix.Length
    [IO.File]::WriteAllText($preferencePath, ($jsonPrefix + ('a' * $exactPadding) + $jsonSuffix), $utf8)
    Assert ((Read-InstallerPreference) -ceq 'zh-Hans') 'Valid 256 KiB config.json preference was rejected.'
    [IO.File]::WriteAllText($preferencePath, ($jsonPrefix + ('a' * ($exactPadding + 1)) + $jsonSuffix), $utf8)
    Assert ((Read-InstallerPreference) -ceq 'system') 'Oversized config.json preference was accepted.'
    $displayCulture = Get-InstallerSystemCulture
    [Threading.Thread]::CurrentThread.CurrentUICulture = [Globalization.CultureInfo]::GetCultureInfo('fr-FR')
    Assert ((Get-InstallerSystemCulture).Name -ceq $displayCulture.Name) 'Thread UI culture changed Windows display-language selection.'
    [Threading.Thread]::CurrentThread.CurrentUICulture = $originalUiCulture
    Write-Host 'PASS preference precedence, 14-locale selection, bounded reads, and Windows display culture'

    foreach ($pair in @(@('en', $englishText), @('zh-Hans', $chineseText))) {
        [IO.File]::WriteAllText((Join-Path $fixtureRoot "locales/$($pair[0])/Installer.psd1"), $pair[1], $utf8)
    }
    # Local loading must not fetch data; a missing Chinese catalog falls back to English.
    function Receive-InstallerCatalog {
        param([string]$Language, $Client)
        $script:FixtureCatalogRequests.Add($Language)
        throw 'Fixture network unavailable.'
    }
    [IO.File]::WriteAllText($preferencePath, '{"HttpPort":8877,"HttpBearerToken":"inert-token","Locale":"zh-Hans"}', $utf8)
    $preferenceHash = (Get-FileHash -LiteralPath $preferencePath).Hash
    Initialize-InstallerLocale -ScriptDirectory $scriptDirectory
    Assert ($script:InstallerLocale -ceq 'zh-Hans') 'Saved Chinese preference was not selected.'
    Assert ((Get-InstallerText 'Installed' @('1.2.3', 'fixture')) -ceq ([string]::Format($chinese.Installed, '1.2.3', 'fixture'))) 'Human receipt was not localized.'
    Assert ($script:FixtureCatalogRequests.Count -eq 0) 'Local checkout unexpectedly fetched a catalog.'
    Initialize-InstallerLocale -InvocationOverride 'en' -ScriptDirectory $scriptDirectory
    Assert ((Get-FileHash -LiteralPath $preferencePath).Hash -ceq $preferenceHash) 'Invocation override saved a preference.'
    Initialize-InstallerLocale -InvocationOverride 'zh-Hans' -ScriptDirectory $scriptDirectory -JsonOutput
    Assert ((Get-InstallerText 'RepositoryInvalid') -ceq $english.RepositoryInvalid) 'JSON error was localized.'
    $nativeError = New-Object UnauthorizedAccessException(([string][char]0x9519))
    Assert ((Format-InstallerError $nativeError) -ceq ([string]::Format($english.OperationFailed, 'UnauthorizedAccessException'))) 'JSON exposed a localized native exception.'
    Assert-Rejected { Initialize-InstallerLocale -InvocationOverride 'invalid' -ScriptDirectory $scriptDirectory }
    $chinesePath = Join-Path $fixtureRoot 'locales/zh-Hans/Installer.psd1'
    [IO.File]::WriteAllText($chinesePath, '@{ unsafe = (Get-Process) }', $utf8)
    Initialize-InstallerLocale -InvocationOverride 'zh-Hans' -ScriptDirectory $scriptDirectory
    Assert ($script:InstallerLocale -ceq 'en') 'Invalid Chinese catalog did not fall back to English.'
    Assert ($script:FixtureCatalogRequests.Count -eq 1) 'Missing valid local catalog did not try the fixed source once.'
    [IO.File]::WriteAllText($chinesePath, $chineseText, $utf8)
    . ([scriptblock]::Create($functions['Receive-InstallerCatalog']))
    Initialize-CatalogNetworkFixture
    Invoke-CatalogNetworkFixture $utf8.GetBytes($chineseText)
    Invoke-CatalogNetworkFixture $utf8.GetBytes($chineseText) -Status 302 -Reject
    Invoke-CatalogNetworkFixture $utf8.GetBytes($chineseText) -Status 404 -Reject
    Invoke-CatalogNetworkFixture $utf8.GetBytes($chineseText) -DeclaredLength (128KB + 1) -Reject
    Invoke-CatalogNetworkFixture (New-Object byte[] (128KB + 1)) -DeclaredLength 1 -Reject
    Invoke-CatalogNetworkFixture ([byte[]]@(0xC3, 0x28)) -Reject
    Write-Host 'PASS local-first catalogs, English fallback, JSON English, fixed HTTPS, no credentials or redirects, and byte bounds'

    $source = [IO.File]::ReadAllText($installer)
    # Deterministic Windows display language and a data-only fake remote source for child processes.
    $mockSystemCulture = "function Get-InstallerSystemCulture { return [Globalization.CultureInfo]::GetCultureInfo('zh-Hans') }"
    $mockCatalog = @"
function Receive-InstallerCatalog {
    param([string]`$Language, `$Client)
    `$data = @{ 'en' = '$([Convert]::ToBase64String($utf8.GetBytes($englishText)))'; 'zh-Hans' = '$([Convert]::ToBase64String($utf8.GetBytes($chineseText)))' }
    return [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String(`$data[`$Language]))
}
"@
    $source = $source.Replace($functions['Get-InstallerSystemCulture'], $mockSystemCulture).Replace($functions['Receive-InstallerCatalog'], $mockCatalog)
    [IO.File]::WriteAllText((Join-Path $scriptDirectory 'install.ps1'), $source, $utf8)
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'install-local.ps1') -Destination (Join-Path $scriptDirectory 'install-local.ps1')
    $target = Join-Path $testRoot ('installed ' + [char]0x6D4B + [char]0x8BD5)
    $invalidArguments = @('-Repository', 'invalid', '-InstallDirectory', $target, '-NoPathUpdate')
    $result = Invoke-InstallerFixture ($invalidArguments + @('-Locale', 'zh-Hans'))
    Assert ($result.ExitCode -eq 1 -and -not $result.Stdout -and $result.Stderr.Trim() -ceq $chinese.RepositoryInvalid) 'Chinese human error has incorrect output boundaries.'
    $result = Invoke-InstallerFixture ($invalidArguments + @('-Locale', 'EN'))
    Assert ($result.ExitCode -eq 1 -and -not $result.Stdout -and $result.Stderr.Trim() -ceq $english.RepositoryInvalid) 'Explicit English did not override the saved preference.'
    [IO.File]::WriteAllText($preferencePath, '{"HttpPort":8877,"Locale":"en"}', $utf8)
    $result = Invoke-InstallerFixture ($invalidArguments + @('-Locale', 'system'))
    Assert ($result.Stderr.Trim() -ceq $chinese.RepositoryInvalid) 'Explicit system did not override the saved preference.'
    $result = Invoke-InstallerFixture $invalidArguments
    Assert ($result.Stderr.Trim() -ceq $english.RepositoryInvalid) 'Saved English did not override Windows display culture.'
    $result = Invoke-InstallerFixture ($invalidArguments + @('-Locale', 'zh-Hans', '-Json'))
    Assert ($result.ExitCode -eq 1 -and -not $result.Stdout -and $result.Stderr.Trim() -ceq $english.RepositoryInvalid) 'JSON error contract changed.'
    $result = Invoke-InstallerFixture ($invalidArguments + @('-Locale', 'invalid', '-Json'))
    Assert ($result.Stderr.Trim() -ceq $english.LocaleInvalid) 'Invalid locale did not produce a canonical English JSON error.'
    $result = Invoke-InstallerFixture ($invalidArguments + @('-Locale', 'zh-Hans')) -Source $source
    Assert ($result.Stderr.Trim() -ceq $chinese.RepositoryInvalid) 'Standalone scriptblock required a helper or local catalog.'
    $result = Invoke-InstallerFixture @('-Locale', 'zh-Hans', '-InstallDirectory', $target, '-NoPathUpdate', '-SkipBridge', '-SkipSkills') -ScriptPath (Join-Path $scriptDirectory 'install-local.ps1')
    Assert ($result.ExitCode -eq 1 -and -not $result.Stdout -and $result.Stderr.Contains('scripts/build.ps1') -and $result.Stderr -match '[\u4e00-\u9fff]') 'Local installer did not delegate localized missing-payload validation.'
    Assert (-not [IO.Directory]::Exists($target)) 'Invalid input created an installation directory.'
    Write-Host 'PASS PS child presentation, empty failure stdout, JSON contracts, local wrapper, and standalone scriptblock'

    # All existing child CLI invocations remain usable with pre-localization releases.
    $calls = @($ast.FindAll({ param($node) $node -is [Management.Automation.Language.CommandAst] -and
            $node.GetCommandName() -eq 'Invoke-InstallerCli' }, $true))
    Assert ($calls.Count -eq 3) 'Unexpected child CLI invocation count.'
    Assert (@($calls | Where-Object { $_.CommandElements[-1].Value -ceq '--version' }).Count -eq 2) 'Version invocation gained unsupported arguments.'
    Assert (@($calls | Where-Object { $_.CommandElements[-1].Value -ceq 'bridge install --json' }).Count -eq 1) 'Bridge invocation gained unsupported arguments.'
    if ($ExecutablePath) {
        $trustedExecutable = (Resolve-Path -LiteralPath $ExecutablePath).ProviderPath
        $arguments = @('-PackagePath', $trustedExecutable, '-InstallDirectory', $target, '-NoPathUpdate', '-SkipBridge', '-SkipSkills', '-Locale', 'zh-Hans')
        $result = Invoke-InstallerFixture ($arguments + '-Json')
        Assert ($result.ExitCode -eq 0 -and -not $result.Stderr) "Temporary CLI install failed: $($result.Stderr)"
        $receipt = $result.Stdout | ConvertFrom-Json
        Assert (($receipt.PSObject.Properties.Name -join ',') -ceq 'installDirectory,executablePath,version,bridgeInstalled,pathUpdated,skillsInstalled') 'Receipt fields changed.'
        Assert ($receipt.installDirectory -ceq $target -and $receipt.executablePath -ceq (Join-Path $target 'fiddler-classic-cli.exe')) 'Receipt paths changed.'
        Assert (-not $receipt.bridgeInstalled -and -not $receipt.pathUpdated -and -not $receipt.skillsInstalled) 'Fixture installed a bridge, installed skills, or updated PATH.'
        [IO.File]::WriteAllText((Join-Path $target 'unrelated.txt'), 'preserve', $utf8)
        $result = Invoke-InstallerFixture $arguments
        Assert ($result.ExitCode -eq 0 -and -not $result.Stderr -and $result.Stdout -match '[\u4e00-\u9fff]') 'Successful receipt was not Chinese.'
        Assert ([IO.File]::ReadAllText((Join-Path $target 'unrelated.txt')) -ceq 'preserve') 'Reinstall changed unrelated files.'
        Write-Host 'PASS supplied executable, unchanged JSON receipt, Chinese success, and unrelated-file preservation'

        # A complete checkout must install offline through both entry points.
        $offlineSource = $source.Replace($mockCatalog, @'
function Receive-InstallerCatalog {
    param([string]$Language, $Client)
    throw 'Unexpected catalog fetch in complete-checkout fixture.'
}
'@)
        [IO.File]::WriteAllText((Join-Path $scriptDirectory 'install.ps1'), $offlineSource, $utf8)
        $directOfflineTarget = Join-Path $testRoot 'offline-direct'
        $result = Invoke-InstallerFixture @('-PackagePath', $trustedExecutable, '-InstallDirectory', $directOfflineTarget,
            '-NoPathUpdate', '-SkipBridge', '-SkipSkills', '-Locale', 'zh-Hans')
        Assert ($result.ExitCode -eq 0 -and -not $result.Stderr -and $result.Stdout -match '[\u4e00-\u9fff]') "Direct offline checkout failed: $($result.Stderr)"
        foreach ($name in @('artifacts', 'artifacts/publish', 'artifacts/publish/win-x64')) { New-PrivateDirectory (Join-Path $fixtureRoot $name) }
        Copy-Item -LiteralPath $trustedExecutable -Destination (Join-Path $fixtureRoot 'artifacts/publish/win-x64/fiddler-classic-cli.exe')
        $localOfflineTarget = Join-Path $testRoot 'offline-local'
        $result = Invoke-InstallerFixture @('-InstallDirectory', $localOfflineTarget, '-NoPathUpdate', '-SkipBridge', '-SkipSkills',
            '-Locale', 'zh-Hans') -ScriptPath (Join-Path $scriptDirectory 'install-local.ps1')
        Assert ($result.ExitCode -eq 0 -and -not $result.Stderr -and $result.Stdout -match '[\u4e00-\u9fff]') "Local offline checkout failed: $($result.Stderr)"
        $result = Invoke-InstallerFixture @('-InstallDirectory', $localOfflineTarget, '-NoPathUpdate', '-SkipBridge', '-SkipSkills',
            '-Locale', 'zh-Hans', '-Json') -ScriptPath (Join-Path $scriptDirectory 'install-local.ps1')
        Assert ($result.ExitCode -eq 0 -and -not $result.Stderr) "Local offline JSON checkout failed: $($result.Stderr)"
        $receipt = $result.Stdout | ConvertFrom-Json
        Assert ($receipt.installDirectory -ceq $localOfflineTarget -and -not $receipt.bridgeInstalled -and -not $receipt.pathUpdated -and -not $receipt.skillsInstalled) 'Offline local receipt contract changed.'
        Write-Host 'PASS complete-checkout offline install.ps1 and install-local.ps1 with catalog fetching disabled'
    } else { Write-Host 'SKIP executable installation (supply -ExecutablePath; bridge deployment remains disabled)' }
    Assert ([Environment]::GetEnvironmentVariable('Path', 'User') -ceq $originalUserPath) 'Fixture changed the user PATH.'
    Assert ($env:Path -ceq $originalProcessPath) 'Fixture changed the process PATH.'
    Write-Host "PASS installer localization on PowerShell $($PSVersionTable.PSVersion)"
} finally {
    $env:LOCALAPPDATA = $originalLocalAppData
    [Threading.Thread]::CurrentThread.CurrentUICulture = $originalUiCulture
    $full = [IO.Path]::GetFullPath($testRoot)
    $tempPrefix = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd('\', '/') + '\'
    if (-not $full.StartsWith($tempPrefix, [StringComparison]::OrdinalIgnoreCase) -or
        [IO.Path]::GetFileName($full) -notmatch '^fiddler-installer-localization-test-[a-f0-9]{32}$') { throw 'Unexpected localization test directory.' }
    Assert-NoReparsePoint $full
    Remove-Item -LiteralPath $full -Recurse -Force
}
