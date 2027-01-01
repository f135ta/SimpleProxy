[CmdletBinding()]
param(
    [ValidatePattern('^[A-Za-z0-9.-]+$')]
    [string] $RuntimeIdentifier = [Runtime.InteropServices.RuntimeInformation]::RuntimeIdentifier,
    [ValidatePattern('^\d+\.\d+\.\d+(?:-[0-9A-Za-z.-]+)?$')]
    [string] $PackageVersion
)

$ErrorActionPreference = 'Stop'
$repositoryRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$consumerProject = Join-Path $PSScriptRoot 'AotConsumer/AotConsumer.csproj'
$extraArguments = @()

function Invoke-DotNet
{
    param([string[]] $Arguments)

    & dotnet @Arguments
    if ($LASTEXITCODE -ne 0)
    {
        throw "dotnet failed with exit code $LASTEXITCODE"
    }
}

if ($PackageVersion)
{
    $configurationPath = Join-Path $repositoryRoot 'artifacts/packages/NuGet.Config'
    if (!(Test-Path -LiteralPath $configurationPath))
    {
        throw 'Run eng/Verify-Package.ps1 with the requested version before package-only native verification'
    }

    $packageCache = [IO.Path]::GetFullPath((Join-Path ([IO.Path]::GetTempPath()) 'SimpleProxy-native-packages'))
    foreach ($package in @('simpleproxy', 'simpleproxy.caching', 'simpleproxy.logging', 'simpleproxy.diagnostics'))
    {
        $ownedVersion = [IO.Path]::GetFullPath((Join-Path $packageCache "$package/$PackageVersion"))
        if (!$ownedVersion.StartsWith($packageCache + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase))
        {
            throw 'The package path escaped the native verification cache'
        }

        if (Test-Path -LiteralPath $ownedVersion)
        {
            Remove-Item -LiteralPath $ownedVersion -Recurse -Force
        }
    }

    $extraArguments = @('-p:UsePackageReferences=true', "-p:SimpleProxyPackageVersion=$PackageVersion", "-p:RestoreConfigFile=$configurationPath", "-p:RestorePackagesPath=$packageCache")
}

foreach ($mode in @('trimmed', 'aot'))
{
    $outputDirectory = Join-Path $repositoryRoot "artifacts/native-verification/$mode/$RuntimeIdentifier"
    $arguments = @('publish', $consumerProject, '-c', 'Release', '-r', $RuntimeIdentifier, '--self-contained', 'true', '-o', $outputDirectory, '-p:PublishTrimmed=true', '-p:TrimMode=full', '-p:ILLinkTreatWarningsAsErrors=true', '-p:IlcTreatWarningsAsErrors=true', '-p:TrimmerSingleWarn=false', '-p:TreatWarningsAsErrors=true')
    $arguments += "-p:PublishAot=$($mode -eq 'aot')"
    Invoke-DotNet -Arguments ($arguments + $extraArguments)
    $executable = Join-Path $outputDirectory 'AotConsumer'
    if ($IsWindows)
    {
        $executable += '.exe'
    }

    & $executable
    if ($LASTEXITCODE -ne 0)
    {
        throw "$mode executable failed with exit code $LASTEXITCODE"
    }

    Get-FileHash -LiteralPath $executable -Algorithm SHA256
    Write-Output "$mode executable passed on $RuntimeIdentifier"
}
