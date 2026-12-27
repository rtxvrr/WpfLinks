# SPDX-License-Identifier: MPL-2.0
# Run from the repository root after building Release. The checkout needs the v0.1.0 tag.
param(
    [string]$Candidate = 'src/WpfLinks/bin/Release/net10.0-windows/WpfLinks.dll'
)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$candidateFile = (Resolve-Path -LiteralPath $Candidate).Path
$scratch = (New-Item -ItemType Directory -Path "artifacts/api-$([Guid]::NewGuid().ToString('N'))").FullName
$client = Join-Path $scratch 'client'
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'ApiClient') -Destination $client -Recurse

$tag = 'refs/tags/v0.1.0'
$commit = git rev-parse --verify "$tag^{commit}"
if ($commit -ne '3d5978caea66cabac80737d3c96568c6d90454e7') {
    throw "Unexpected v0.1.0 commit $commit"
}
$archive = Join-Path $scratch 'v0.1.0.zip'
git archive --format=zip --output=$archive $commit -- src/WpfLinks Directory.Build.props global.json
$old = Join-Path $scratch 'old'
Expand-Archive -LiteralPath $archive -DestinationPath $old
dotnet build "$old/src/WpfLinks/WpfLinks.csproj" -c Release "-p:RestoreSources=$old" -p:RestoreLockedMode=true
$BaselineDll = "$old/src/WpfLinks/bin/Release/net10.0-windows/WpfLinks.dll"
$baselineFile = (Resolve-Path -LiteralPath $BaselineDll).Path
$candidateVersion = [Reflection.AssemblyName]::GetAssemblyName($candidateFile).Version
if ((Get-FileHash $baselineFile).Hash -eq (Get-FileHash $candidateFile).Hash) {
    throw 'The baseline and candidate are the same file.'
}
dotnet build "$client/ApiClient.csproj" -c Release "-p:LegacyAssembly=$baselineFile"
$output = "$client/bin/Release/net10.0-windows"
$test = "$output/ApiClient.dll"
dotnet $test '0.1.0.0'
$clientHash = (Get-FileHash $test).Hash
Copy-Item -LiteralPath $candidateFile -Destination "$output/WpfLinks.dll"
if ((Get-FileHash $test).Hash -ne $clientHash) { throw 'Client changed during the swap.' }
dotnet $test $candidateVersion.ToString()
