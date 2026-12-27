# SPDX-License-Identifier: MPL-2.0
# Run from the repository root in PowerShell 7 after the Release build.
param(
    [string]$CandidateDirectory = 'src/WpfLinks/bin/Release',
    [version]$CandidateVersion = '1.0.0.0'
)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$candidate = (Resolve-Path -LiteralPath $CandidateDirectory).Path
$scratch = (New-Item -ItemType Directory -Path "artifacts/upgrade-$([Guid]::NewGuid().ToString('N'))").FullName
$client = Join-Path $scratch 'client'
New-Item -ItemType Directory -Path $client | Out-Null
foreach ($file in 'UpgradeClient.csproj','Program.cs','View.xaml') {
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot "UpgradeClient/$file") -Destination $client
}

# Pin the last 0.2 development snapshot even in a checkout with no tags.
$commit = 'c8690949b588271f686163b40d6383f7f50cd316'
git merge-base --is-ancestor $commit HEAD
$archive = Join-Path $scratch 'baseline.zip'
git archive --format=zip --output=$archive $commit -- src/WpfLinks Directory.Build.props global.json
$old = Join-Path $scratch 'old'
Expand-Archive -LiteralPath $archive -DestinationPath $old
dotnet build "$old/src/WpfLinks/WpfLinks.csproj" -c Release "-p:RestoreSources=$old" -p:RestoreLockedMode=true
$baseline = "$old/src/WpfLinks/bin/Release"
dotnet build "$client/UpgradeClient.csproj" -c Release "-p:Baseline=$baseline" -m:1

$targets = [ordered]@{
    'net35' = 'net35'
    'net48' = 'net45'
    'net10.0-windows' = 'net10.0-windows'
}
foreach ($tfm in $targets.Keys) {
    $asset = $targets[$tfm]
    $output = "$client/bin/Release/$tfm"
    $library = "$output/WpfLinks.dll"
    $next = "$candidate/$asset/WpfLinks.dll"
    if ((Get-FileHash $library).Hash -ne (Get-FileHash "$baseline/$asset/WpfLinks.dll").Hash) {
        throw "The $tfm client did not receive the historical $asset assembly."
    }
    if ([Reflection.AssemblyName]::GetAssemblyName($next).Version -ne $CandidateVersion) {
        throw "Unexpected candidate version for $asset."
    }

    $app = "$output/UpgradeClient.exe"
    if ($tfm -eq 'net35') {
        # The Framework 3.5 client can run where only CLR 4 is installed.
        '<configuration><startup><supportedRuntime version="v4.0" /></startup></configuration>' |
            Set-Content "$app.config"
    }
    if ($tfm -eq 'net10.0-windows') {
        $app = "$output/UpgradeClient.dll"
    }

    Write-Output "Testing $tfm with $asset"
    $clientHash = (Get-FileHash $app).Hash
    foreach ($version in '0.2.0.0',$CandidateVersion.ToString()) {
        if ($version -ne '0.2.0.0') {
            Copy-Item -LiteralPath $next -Destination $library
            if ((Get-FileHash $library).Hash -ne (Get-FileHash $next).Hash) {
                throw "The $tfm candidate copy did not match."
            }
        }
        if ($tfm -eq 'net10.0-windows') {
            dotnet $app $version
        } else {
            & $app $version
        }
        if ((Get-FileHash $app).Hash -ne $clientHash) {
            throw "The $tfm client changed during the swap."
        }
    }
}
