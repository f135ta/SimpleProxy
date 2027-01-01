[CmdletBinding()]
param(
    [ValidatePattern('^\d+\.\d+\.\d+(?:-[0-9A-Za-z.-]+)?$')]
    [string] $PackageVersion = '2027.0.0-verification',
    [switch] $WorkingTreeRelease
)

$ErrorActionPreference = 'Stop'
$repositoryRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$packageDirectory = Join-Path $repositoryRoot 'artifacts/packages'
$consumerCache = Join-Path $repositoryRoot 'artifacts/consumer-packages'
$consumerProject = Join-Path $PSScriptRoot 'PackageConsumer/PackageConsumer.csproj'
$version = $PackageVersion
$releaseArguments = @()
if ($WorkingTreeRelease)
{
    # The staged source differs from HEAD, so do not claim that old commit produced these binaries
    $releaseArguments = @('-p:EnableSourceControlManagerQueries=false', '-p:EnableSourceLink=false', '-p:SourceRevisionId=', '-p:RepositoryCommit=', '-p:IncludeSourceRevisionInInformationalVersion=false')
}
$projects = @('SimpleProxy', 'SimpleProxy.Logging', 'SimpleProxy.Diagnostics', 'SimpleProxy.Caching', 'SimpleProxy.UnitOfWork')

function Invoke-DotNet
{
    param([string[]] $Arguments)

    & dotnet @Arguments

    if ($LASTEXITCODE -ne 0)
    {
        throw "dotnet failed with exit code $LASTEXITCODE"
    }
}

New-Item -ItemType Directory -Path $packageDirectory -Force | Out-Null
New-Item -ItemType Directory -Path $consumerCache -Force | Out-Null

# Invalidate only packages owned by this verification, so repeated runs exercise freshly packed code
foreach ($project in $projects)
{
    $ownedPackage = [IO.Path]::GetFullPath((Join-Path $consumerCache ($project.ToLowerInvariant() + '/' + $version)))

    if (!$ownedPackage.StartsWith($consumerCache + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase))
    {
        throw 'The consumer package path escaped the verification cache'
    }

    if (Test-Path -LiteralPath $ownedPackage)
    {
        Remove-Item -LiteralPath $ownedPackage -Recurse -Force
    }

    # Force fresh metadata when only release properties changed between verification runs
    $packagePath = [IO.Path]::GetFullPath((Join-Path $packageDirectory "$project.$version.nupkg"))

    if (!$packagePath.StartsWith($packageDirectory + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase))
    {
        throw 'The output package path escaped the verification directory'
    }

    if (Test-Path -LiteralPath $packagePath)
    {
        Remove-Item -LiteralPath $packagePath -Force
    }

    Invoke-DotNet -Arguments (@('pack', (Join-Path $repositoryRoot "$project/$project.csproj"), '-c', 'Release', '-o', $packageDirectory, "-p:Version=$version") + $releaseArguments)
}

Add-Type -AssemblyName System.IO.Compression.FileSystem
$receipt = @()
foreach ($project in $projects)
{
    $packagePath = Join-Path $packageDirectory "$project.$version.nupkg"
    $archive = [IO.Compression.ZipFile]::OpenRead($packagePath)
    try
    {
        $assemblies = @($archive.Entries | Where-Object { $_.FullName.EndsWith('.dll', [StringComparison]::OrdinalIgnoreCase) } | ForEach-Object FullName)
        $expectedAssemblies = @("lib/net11.0/$project.dll")

        if ($project -eq 'SimpleProxy')
        {
            $expectedAssemblies += 'analyzers/dotnet/cs/SimpleProxy.Generators.dll'
            $expectedAssemblies += 'analyzers/dotnet/cs/SimpleProxy.CodeFixes.dll'
        }

        if (Compare-Object ($expectedAssemblies | Sort-Object) ($assemblies | Sort-Object))
        {
            throw "Unexpected assemblies in $project package: $($assemblies -join ', ')"
        }

        $manifest = $archive.GetEntry("$project.nuspec")
        $reader = [IO.StreamReader]::new($manifest.Open())
        try
        {
            [xml] $metadata = $reader.ReadToEnd()
        }
        finally
        {
            $reader.Dispose()
        }

        $dependencies = @($metadata.SelectNodes("//*[local-name()='dependency']") | ForEach-Object { $_.id })
        $expectedDependencies = @('SimpleProxy')

        if ($project -eq 'SimpleProxy')
        {
            $expectedDependencies = @('Microsoft.Extensions.DependencyInjection')
        }
        elseif ($project -eq 'SimpleProxy.UnitOfWork')
        {
            $expectedDependencies += 'Microsoft.EntityFrameworkCore'
        }

        if (Compare-Object ($expectedDependencies | Sort-Object) ($dependencies | Sort-Object))
        {
            throw "Unexpected dependencies in $project package: $($dependencies -join ', ')"
        }

        if (!$archive.GetEntry('README.md'))
        {
            throw "Missing package readme in $project"
        }

        $icon = $archive.GetEntry('simpleproxy-logo.png')

        if (!$icon -or $icon.Length -ge 1MB)
        {
            throw "Missing or oversized package icon in $project"
        }

        if ($WorkingTreeRelease -and $metadata.SelectNodes("//*[local-name()='repository' and @commit!='']").Count -ne 0)
        {
            throw "Working-tree package incorrectly claims a repository commit: $project"
        }

        $receipt += [pscustomobject]@{
            Package = $project
            Version = $version
            SHA256 = (Get-FileHash -LiteralPath $packagePath -Algorithm SHA256).Hash
            Assemblies = $assemblies
            Dependencies = $dependencies
        }
    }
    finally
    {
        $archive.Dispose()
    }
}

[xml] $consumerConfiguration = Get-Content -LiteralPath (Join-Path $repositoryRoot 'NuGet.Config') -Raw
$localSource = $consumerConfiguration.CreateElement('add')
$localSource.SetAttribute('key', 'verification')
$localSource.SetAttribute('value', $packageDirectory)
$consumerConfiguration.configuration.packageSources.AppendChild($localSource) | Out-Null
$configurationPath = Join-Path $packageDirectory 'NuGet.Config'
$consumerConfiguration.Save($configurationPath)
Invoke-DotNet -Arguments @('restore', $consumerProject, '--force', '--packages', $consumerCache, '--configfile', $configurationPath, "-p:SimpleProxyPackageVersion=$version")
Invoke-DotNet -Arguments @('run', '--project', $consumerProject, '-c', 'Release', '--no-restore', "-p:SimpleProxyPackageVersion=$version")
$receipt | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $packageDirectory 'verification.json') -Encoding utf8
Write-Output 'All five packages inspected; package-only consumer passed'
