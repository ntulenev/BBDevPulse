param(
    [ValidateSet('Debug', 'Release')]
    [string] $Configuration = 'Release'
)

$ErrorActionPreference = 'Stop'
$repositoryRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$probeRoot = Join-Path $repositoryRoot ('artifacts/standards-probes/' + [Guid]::NewGuid().ToString('N'))
$null = New-Item -ItemType Directory -Path $probeRoot -Force
$projectPath = Join-Path $probeRoot 'StandardsProbe.csproj'
$sourcePath = Join-Path $probeRoot 'Probe.cs'
@'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
  </PropertyGroup>
  <ItemGroup>
    <FrameworkReference Include="Microsoft.AspNetCore.App" />
  </ItemGroup>
</Project>
'@ | Set-Content -LiteralPath $projectPath -Encoding utf8

function Assert-ProbeBuild {
    param([string] $Name, [string] $Source, [string] $ExpectedDiagnostic)

    $Source | Set-Content -LiteralPath $sourcePath -Encoding utf8
    $output = & dotnet build $projectPath --configuration $Configuration --nologo `
        --verbosity quiet '-clp:ErrorsOnly' 2>&1 | Out-String
    $exitCode = $LASTEXITCODE
    $output | Set-Content -LiteralPath (Join-Path $probeRoot ($Name + '.log'))
    if ($ExpectedDiagnostic) {
        if ($exitCode -eq 0 -or $output -notmatch "error $ExpectedDiagnostic\b") {
            throw "Probe '$Name' must fail with $ExpectedDiagnostic.`n$output"
        }
    }
    elseif ($exitCode -ne 0) {
        throw "Probe '$Name' must build successfully.`n$output"
    }
    Write-Output "Verified: $Name"
}

Assert-ProbeBuild 'internal-type-documentation' @'
internal sealed class Undocumented { }
'@ 'BBD001'

Assert-ProbeBuild 'private-nested-type-documentation' @'
/// <summary>Contains an implementation detail.</summary>
internal sealed class Container { private sealed class Undocumented { } }
'@ 'BBD001'

Assert-ProbeBuild 'public-method-in-internal-type' @'
/// <summary>Provides a probe operation.</summary>
internal sealed class Consumer { public void Run() { } }
'@ 'BBD001'

Assert-ProbeBuild 'parameter-documentation' @'
/// <summary>Accepts a configured count.</summary>
internal sealed class Consumer
{
    /// <summary>Accepts the number of items.</summary>
    public void Accept(int count) { }
}
'@ 'BBD002'

Assert-ProbeBuild 'xml-layout' @'
/// <summary>Text starts beside the opening tag
/// and continues beside the closing tag.</summary>
internal sealed class Consumer { }
'@ 'BBD003'

Assert-ProbeBuild 'configuration-boundary' @'
using Microsoft.Extensions.Configuration;
/// <summary>Reads configuration in an application service.</summary>
internal sealed class Consumer
{
    /// <summary>Creates a consumer.</summary>
    /// <param name="configuration">Raw configuration.</param>
    public Consumer(IConfiguration configuration) { }
}
'@ 'BBD004'

Assert-ProbeBuild 'logger-guard' @'
using Microsoft.Extensions.Logging;
/// <summary>Consumes a logger without validating it.</summary>
internal sealed class Consumer
{
    /// <summary>Creates a consumer.</summary>
    /// <param name="logger">Configured logger.</param>
    public Consumer(ILogger logger) { _logger = logger; }
    private readonly ILogger _logger;
}
'@ 'BBD005'

Assert-ProbeBuild 'field-order' @'
/// <summary>Demonstrates misplaced fields.</summary>
internal sealed class Consumer
{
    private int _count;
    private int Count() => _count;
}
'@ 'BBD006'

Assert-ProbeBuild 'technical-literals' @'
/// <summary>Demonstrates an unnamed limit.</summary>
internal sealed class Consumer { private int Limit() => 42; }
'@ 'BBD007'

Assert-ProbeBuild 'documented-production-code' @'
/// <summary>Consumes an explicitly supplied count.</summary>
internal sealed class Consumer
{
    /// <summary>Creates a consumer with its initial count.</summary>
    /// <param name="count">Initial number of items.</param>
    public Consumer(int count) { _count = count; }
    private readonly int _count;
}
'@ ''

# IsTestProject is set in the project, after Directory.Build.props has been imported.
$testProject = (Get-Content -LiteralPath $projectPath -Raw).Replace(
    '<TargetFramework>net10.0</TargetFramework>',
    '<TargetFramework>net10.0</TargetFramework><IsTestProject>true</IsTestProject>')
$testProject | Set-Content -LiteralPath $projectPath -Encoding utf8
Assert-ProbeBuild 'undocumented-test-code' @'
internal sealed class TestFixture { public static void Accept(int count) { } }
'@ ''

Write-Output "All build probes passed. Logs: $probeRoot"
