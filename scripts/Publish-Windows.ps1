[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$PackageDirectory,
    [string]$DotNet = 'dotnet'
)

$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot '../Source/Clients/NostalgicPlayer/NostalgicPlayer.csproj'
$package = [IO.Path]::GetFullPath($PackageDirectory)
$publish = "$package.publish"

foreach ($path in @($publish, $package, "$package.zip")) {
    if (Test-Path -LiteralPath $path) {
        throw "Choose a new package directory. The path already exists: $path"
    }
}

& $DotNet publish $project --configuration Release --runtime win-x64 --self-contained true -p:Platform=x64 --output $publish
if ($LASTEXITCODE) { throw 'The Windows Release build failed.' }

& (Join-Path $PSScriptRoot 'Package-Windows.ps1') -PublishDirectory $publish -PackageDirectory $package -DotNet $DotNet
