# SPDX-License-Identifier: MPL-2.0
# Run in PowerShell 7 from the repository root after dotnet pack.
$ErrorActionPreference = 'Stop'
$packages = @(Get-ChildItem artifacts -File -Filter '*.nupkg')
if ($packages.Count -ne 1) { throw 'Expected a single package in artifacts.' }

$lib = 'src/WpfLinks/bin/Release/net10.0-windows'
$expected = @{
    'README.md' = 'README.md'
    'NOTICE.md' = 'NOTICE.md'
    'LICENSE' = 'LICENSE'
    'lib/net10.0-windows7.0/WpfLinks.dll' = "$lib/WpfLinks.dll"
    'lib/net10.0-windows7.0/WpfLinks.xml' = "$lib/WpfLinks.xml"
}

$archive = [IO.Compression.ZipFile]::OpenRead($packages[0].FullName)
try {
    foreach ($entry in $archive.Entries) {
        $path = $entry.FullName
        $stream = $entry.Open()
        try {
            $hash = (Get-FileHash -InputStream $stream).Hash
        } finally {
            $stream.Dispose()
        }
        Write-Output "$hash  $path"
        if ($expected.ContainsKey($path)) {
            if ($hash -ne (Get-FileHash -LiteralPath $expected[$path]).Hash) {
                throw "Package differs from build input at $path"
            }
            $expected.Remove($path)
        } elseif ($path -notin @('_rels/.rels', '[Content_Types].xml', 'WpfLinks.nuspec',
                                  'package/services/metadata/core-properties/nuget.psmdcp')) {
            throw "Unexpected file in package at $path"
        }
    }
    if ($expected.Count) { throw "Missing files in package: $($expected.Keys -join ', ')" }
} finally {
    $archive.Dispose()
}
