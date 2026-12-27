# SPDX-License-Identifier: MPL-2.0
# Run from the repository root in PowerShell 7 after packing the library.
param(
    [string]$Directory = 'artifacts',
    [ValidateSet('Local', 'Windows', 'Next')][string]$Set = 'Local'
)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$version = ([xml](Get-Content Directory.Build.props -Raw)).Project.PropertyGroup.VersionPrefix
$package = Get-Item -LiteralPath (Join-Path $Directory "WpfLinks.$version.nupkg")
$hash = (Get-FileHash $package.FullName).Hash.Substring(0, 12)
$work = Join-Path (Resolve-Path artifacts) "consumer-$Set-$hash"
$feed = Join-Path $work 'feed'
New-Item $feed -ItemType Directory -Force | Out-Null
Copy-Item -LiteralPath $package.FullName -Destination $feed
Copy-Item -Path 'tests/PackageConsumer/*' -Include '*.cs','*.csproj','*.xaml' -Destination $work

$desktop = 'netcoreapp3.0','netcoreapp3.1','net5.0-windows','net6.0-windows','net7.0-windows',
           'net8.0-windows','net9.0-windows','net10.0-windows'
$framework = 'net35','net40','net45','net451','net452','net46','net461','net462','net47','net471',
             'net472','net48','net481'
$targets = switch ($Set) {
    'Local'   { 'net35','net40','net45'; $desktop }
    'Windows' { $framework; $desktop }
    'Next'    { 'net11.0-windows' }
}

# The scratch project has its own feed, package cache and SDK selection.
Push-Location $work
try {
    if ($Set -eq 'Next') {
        '{"sdk":{"version":"11.0.101","rollForward":"disable"}}' | Set-Content global.json
    }
    $fallback = (dotnet nuget locals global-packages --list --force-english-output) -replace '^global-packages: ', ''
    $escaped = [Security.SecurityElement]::Escape($fallback.Trim())
    @"
<Project>
  <PropertyGroup>
    <LibraryVersion>$version</LibraryVersion>
    <ConsumerSet>$Set</ConsumerSet>
    <ConsumerTargets>$($targets -join ';')</ConsumerTargets>
    <RestorePackagesPath>`$(MSBuildThisFileDirectory)packages</RestorePackagesPath>
    <RestoreFallbackFolders>$escaped</RestoreFallbackFolders>
  </PropertyGroup>
</Project>
"@ | Set-Content Directory.Build.props
    @'
<configuration>
  <packageSources>
    <clear />
    <add key="built" value="./feed" />
    <add key="public" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="built"><package pattern="WpfLinks" /></packageSource>
    <packageSource key="public"><package pattern="Microsoft.*" /><package pattern="System.*" /></packageSource>
  </packageSourceMapping>
</configuration>
'@ | Set-Content NuGet.Config
    dotnet build PackageConsumer.csproj -c Release -m:1 --nologo
    $installed = "packages/WpfLinks/$version/WpfLinks.$version.nupkg"
    if ((Get-FileHash $installed).Hash -ne (Get-FileHash $package.FullName).Hash) {
        throw 'The consumer did not restore the freshly packed library.'
    }
    $runtimes = dotnet --list-runtimes
    foreach ($tfm in $targets) {
        $asset = switch -Regex ($tfm) {
            '^net(35|40)$' { $tfm; break }
            '^net4' { 'net45'; break }
            '^netcoreapp' { 'netcoreapp3.0'; break }
            '^net1[01]\.' { 'net10.0-windows7.0'; break }
            default { 'net5.0-windows7.0' }
        }
        $selfContained = $Set -eq 'Windows' -and $tfm -in $desktop -and $tfm -ne 'net10.0-windows'
        $output = "bin/Release/$tfm"
        if ($selfContained) { $output += '/win-x64' }
        $app = "$output/PackageConsumer"
        $library = "packages/WpfLinks/$version/lib/$asset/WpfLinks.dll"
        if ((Get-FileHash "$output/WpfLinks.dll").Hash -ne (Get-FileHash $library).Hash) {
            throw "Wrong assembly selected for $tfm"
        }
        Write-Output "Verified $tfm using $asset"
        if ($tfm -in $framework -or $selfContained) {
            if ($tfm -eq 'net35') {
                # Exercise CLR 2 when the optional Windows feature is already available on the runner.
                $key = 'HKLM:\SOFTWARE\Microsoft\NET Framework Setup\NDP\v3.5'
                if ($Set -eq 'Windows' -and (Get-ItemProperty $key -ErrorAction SilentlyContinue).Install -eq 1) {
                    '<configuration><startup><supportedRuntime version="v2.0.50727" /></startup></configuration>' |
                        Set-Content "$app.exe.config"
                    & "./$app.exe"
                }
                '<configuration><startup><supportedRuntime version="v4.0" /></startup></configuration>' |
                    Set-Content "$app.exe.config"
            }
            & "./$app.exe"
        } else {
            $channel = $tfm -replace '^net(coreapp)?','' -replace '-windows$',''
            if ($runtimes -like "Microsoft.WindowsDesktop.App $channel.*") {
                dotnet --roll-forward LatestPatch "$app.dll"
            } elseif ($Set -eq 'Local') {
                Write-Output "Compiled only. No desktop runtime for $tfm."
            } else {
                throw "Missing runtime for $tfm"
            }
        }
    }
} finally {
    Pop-Location
}
