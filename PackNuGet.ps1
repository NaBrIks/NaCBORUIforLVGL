param(
    [string]$OutputDir = 'C:\GitKOE\local\nuget',
    [ValidateSet('Debug', 'Release')][string]$Configuration = 'Release'
)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    & npm run designer:tools
    if ($LASTEXITCODE) { throw "Failed to build browser-tools bundle ($LASTEXITCODE)" }

    $artifacts = Join-Path $PSScriptRoot 'local\builds\codecs'
    New-Item -ItemType Directory -Force -Path $OutputDir | Out-Null
    & dotnet pack 'dotnet\NaCBORUI.Codecs\NaCBORUI.Codecs.csproj' -c $Configuration --artifacts-path $artifacts -o $OutputDir
    if ($LASTEXITCODE) { throw "dotnet pack failed ($LASTEXITCODE)" }
} finally {
    Pop-Location
}
