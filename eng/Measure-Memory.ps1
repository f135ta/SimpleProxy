[CmdletBinding()]
param(
    [string] $BaselineProject,
    [ValidateRange(1, 100)]
    [int] $Repetitions = 10
)

$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot 'MemoryProbe/MemoryProbe.csproj'
$results = @()
$variants = @('refreshed')

if ($BaselineProject)
{
    $BaselineProject = (Resolve-Path -LiteralPath $BaselineProject).Path
    $variants = @('baseline', 'refreshed')
}

foreach ($variant in $variants)
{
    $arguments = @('build', $project, '-c', 'Release', '--warnaserror')

    if ($variant -eq 'baseline')
    {
        $arguments += "-p:BaselineProject=$BaselineProject"
    }

    & dotnet @arguments

    if ($LASTEXITCODE -ne 0)
    {
        throw "The $variant probe failed to build"
    }
}

# Alternate fresh processes so host drift is not assigned entirely to one implementation
for ($iteration = 0; $iteration -lt $Repetitions; $iteration++)
{
    foreach ($variant in $variants)
    {
        $assembly = Join-Path $PSScriptRoot "MemoryProbe/bin/$variant/Release/net11.0/MemoryProbe.dll"
        $output = & dotnet $assembly

        if ($LASTEXITCODE -ne 0)
        {
            throw "The $variant probe failed its correctness or collection checks"
        }

        $result = $output | ConvertFrom-Json
        $result | Add-Member -NotePropertyName Iteration -NotePropertyValue $iteration
        $results += $result
    }
}

$directory = Join-Path $PSScriptRoot '../artifacts/memory'
New-Item -ItemType Directory -Path $directory -Force | Out-Null
$results | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath (Join-Path $directory 'measurements.json') -Encoding utf8
Write-Output "Saved $($results.Count) fresh-process measurements"
