# SPDX-License-Identifier: MPL-2.0
# Run in PowerShell 7 from the repository root after dotnet pack.
param([string]$Directory = 'artifacts')
$ErrorActionPreference = 'Stop'
$version = ([xml](Get-Content Directory.Build.props -Raw)).Project.PropertyGroup.VersionPrefix
$package = Get-Item -LiteralPath (Join-Path $Directory "WpfLinks.$version.nupkg")

$expected = @{
    'README.md' = 'docs/package.md'
    'NOTICE.md' = 'NOTICE.md'
    'LICENSE' = 'LICENSE'
}
foreach ($tfm in 'net35','net40','net45','netcoreapp3.0','net5.0-windows','net10.0-windows') {
    $folder = $tfm -replace '-windows$', '-windows7.0'
    foreach ($file in 'WpfLinks.dll', 'WpfLinks.xml') {
        $expected["lib/$folder/$file"] = "src/WpfLinks/bin/Release/$tfm/$file"
    }
}

$archive = [IO.Compression.ZipFile]::OpenRead($package.FullName)
try {
    $reader = [IO.StreamReader]::new($archive.GetEntry('WpfLinks.nuspec').Open())
    try { $metadata = ([xml]$reader.ReadToEnd()).package.metadata } finally { $reader.Dispose() }
    if ($metadata.version -ne $version -or $metadata.SelectNodes("//*[local-name()='dependency']").Count) {
        throw 'Unexpected version or package dependency.'
    }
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
