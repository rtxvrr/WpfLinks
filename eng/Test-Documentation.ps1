# SPDX-License-Identifier: MPL-2.0
# Run in PowerShell 7 from the repository root after packing.
param([string]$Directory = 'artifacts')
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$version = ([xml](Get-Content Directory.Build.props -Raw)).Project.PropertyGroup.VersionPrefix
$package = Get-Item -LiteralPath (Join-Path $Directory "WpfLinks.$version.nupkg")
$scratch = (New-Item -ItemType Directory -Path "artifacts/docs-$([Guid]::NewGuid().ToString('N'))").FullName
$feed = New-Item -ItemType Directory -Path "$scratch/feed"
Copy-Item $package.FullName $feed.FullName
$sample = 'samples/WpfLinks.QuickStart'
$project = (Get-Content "$sample/WpfLinks.QuickStart.csproj" -Raw) -replace '<ProjectReference .+?/>',
    "<PackageReference Include=`"WpfLinks`" Version=`"[$version]`" />"
@"
<Project>
  <PropertyGroup>
    <RestoreSources>`$(MSBuildThisFileDirectory)feed</RestoreSources>
    <RestorePackagesPath>`$(MSBuildThisFileDirectory)packages</RestorePackagesPath>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
  </PropertyGroup>
</Project>
"@ | Set-Content "$scratch/Directory.Build.props"

function Invoke-Example([string]$Name) {
    $project | Set-Content "$scratch/$Name/$Name.csproj"
    dotnet run --project "$scratch/$Name" -c Release -- --check
    $installed = "$scratch/packages/wpflinks/$version/wpflinks.$version.nupkg"
    if ((Get-FileHash $installed).Hash -ne (Get-FileHash $package.FullName).Hash) {
        throw "$Name used a different package."
    }
    Write-Output "$Name ran against WpfLinks $version"
}

New-Item -ItemType Directory "$scratch/TwoLists" | Out-Null
Copy-Item "$sample/*.cs","$sample/*.xaml" "$scratch/TwoLists"
Invoke-Example TwoLists

function Read-Block([string]$Path, [string]$Language) {
    $pattern = '(?ms)^```' + $Language + '\r?\n(.+?)\r?\n```'
    $match = [regex]::Match((Get-Content $Path -Raw), $pattern)
    if (!$match.Success) { throw "Missing $Language block in $Path." }
    return $match.Groups[1].Value
}

foreach ($file in 'README.md','docs/package.md','docs/quickstart.md') {
    $name = [IO.Path]::GetFileNameWithoutExtension($file)
    $model = if ($name -eq 'quickstart') { 'RoutingViewModel' } else { 'Mixer' }
    $folder = New-Item -ItemType Directory "$scratch/$name"
    Read-Block $file csharp | Set-Content "$folder/Model.cs"
    Read-Block $file xml | Set-Content "$folder/View.xaml"
    @"
// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using WpfLinks;

internal static class Program
{
    [STAThread]
    public static int Main()
    {
        var app = new Application();
        var view = (Grid)Application.LoadComponent(new Uri("/$name;component/View.xaml", UriKind.Relative));
        view.DataContext = new $model();
        var window = new Window
        {
            ShowActivated = false, ShowInTaskbar = false, WindowStartupLocation = WindowStartupLocation.Manual,
            Left = -10000, Top = -10000, Width = 680, Height = 350, Opacity = 0, Content = view
        };
        window.Show();
        window.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
        var links = Links.GetConnections(view);
        bool visible = links?.Count == 1 && Links.GetStatus(view, links[0]) == LinkStatus.Visible;
        window.Close();
        app.Shutdown();
        return visible ? 0 : 1;
    }
}
"@ | Set-Content "$folder/Program.cs"
    Invoke-Example $name
}

foreach ($doc in Get-Item README.md,CONTRIBUTING.md,docs/*.md) {
    foreach ($match in [regex]::Matches((Get-Content $doc -Raw), '\]\((?!https?://|#)([^)#]+)')) {
        $path = $match.Groups[1].Value
        if (!(Test-Path -LiteralPath (Join-Path $doc.DirectoryName $path))) {
            throw "Missing $path in $($doc.Name)"
        }
    }
}
