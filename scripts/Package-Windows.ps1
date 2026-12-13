[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$PublishDirectory,
    [Parameter(Mandatory)][string]$PackageDirectory,
    [string]$DotNet = 'dotnet'
)

$ErrorActionPreference = 'Stop'
$source = (Resolve-Path -LiteralPath $PublishDirectory).Path
$package = [IO.Path]::GetFullPath($PackageDirectory)
$archive = "$package.zip"

foreach ($file in @('NostalgicPlayer.dll', 'NostalgicPlayer.runtimeconfig.json', 'coreclr.dll')) {
    if (!(Test-Path -LiteralPath (Join-Path $source $file) -PathType Leaf)) {
        throw "The input must be a self-contained win-x64 publish. Missing $file."
    }
}

if ((Test-Path -LiteralPath $package) -or (Test-Path -LiteralPath $archive)) {
    throw 'Choose a new package directory. The output folder and ZIP must not already exist.'
}

$app = Join-Path $package 'app'
New-Item -ItemType Directory -Path $app | Out-Null
Get-ChildItem -LiteralPath $source -Force | Where-Object Name -ne 'NostalgicPlayer.exe' |
    Copy-Item -Destination $app -Recurse
Copy-Item -LiteralPath (Join-Path $PSScriptRoot '../LICENSE') -Destination $app -Force

& $DotNet msbuild (Join-Path $PSScriptRoot 'WindowsLauncher.proj') "-p:PackageDirectory=$package" -nologo -verbosity:quiet
if ($LASTEXITCODE) { throw 'Failed to generate the native Windows app host.' }

@"
Extract the whole ZIP, then run NostalgicPlayer.exe.
Keep the app folder beside the executable. It contains the bundled .NET runtime and player components.
MP3 export uses FFmpeg with libmp3lame on the Windows PATH.
"@ | Set-Content -LiteralPath (Join-Path $package 'README.txt') -Encoding utf8

& tar.exe -a -cf $archive -C $package .
if ($LASTEXITCODE) { throw 'Failed to create the Windows ZIP.' }

& (Join-Path $PSScriptRoot 'Test-WindowsPackage.ps1') -Archive $archive
Get-Item -LiteralPath $archive
