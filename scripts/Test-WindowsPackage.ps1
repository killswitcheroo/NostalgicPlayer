[CmdletBinding()]
param([Parameter(Mandatory)][string]$Archive)

$ErrorActionPreference = 'Stop'
$zip = [IO.Compression.ZipFile]::OpenRead((Resolve-Path -LiteralPath $Archive).Path)
try {
    $entries = @{}
    foreach ($entry in $zip.Entries) {
        $name = $entry.FullName -replace '^\./', ''
        $entries[$name] = $entry

        if ($entry.Name -and $name -notin @('NostalgicPlayer.exe', 'README.txt') -and !$name.StartsWith('app/', [StringComparison]::Ordinal)) {
            throw "Unexpected file at the top level of the package: $name"
        }
    }

    $required = @(
        'NostalgicPlayer.exe',
        'app/NostalgicPlayer.dll', 'app/NostalgicPlayer.deps.json', 'app/NostalgicPlayer.runtimeconfig.json',
        'app/coreclr.dll', 'app/hostfxr.dll', 'app/hostpolicy.dll',
        'app/DiskSaver.dll', 'app/HivelyTracker.dll', 'app/RiffWave.dll',
        'app/RetroFonts/Silkscreen-Regular.ttf', 'app/RetroFonts/Silkscreen-OFL.txt',
        'app/RetroFonts/PixelifySans.ttf', 'app/RetroFonts/PixelifySans-OFL.txt',
        'app/RetroFonts/VT323-Regular.ttf', 'app/RetroFonts/VT323-OFL.txt'
    )
    foreach ($name in $required) {
        if (!$entries.ContainsKey($name) -or $entries[$name].Length -eq 0) {
            throw "Missing or empty file in the release ZIP: $name"
        }
    }

    $image = [IO.MemoryStream]::new()
    $stream = $entries['NostalgicPlayer.exe'].Open()
    try {
        $stream.CopyTo($image)
        $image.Position = 0
        $reader = [System.Reflection.PortableExecutable.PEReader]::new($image)
        try {
            $headers = $reader.PEHeaders
            if ($headers.CoffHeader.Machine -ne 'Amd64' -or
                $headers.PEHeader.Subsystem -ne 'WindowsGui' -or $null -ne $headers.CorHeader) {
                throw 'NostalgicPlayer.exe must be a native Windows x64 GUI app host.'
            }
        }
        finally { $reader.Dispose() }
    }
    finally {
        $stream.Dispose()
        $image.Dispose()
    }

    Write-Host 'Verified native x64 launcher, clean ZIP root, runtime, and export agents.'
}
finally { $zip.Dispose() }

Get-FileHash -LiteralPath $Archive -Algorithm SHA256
