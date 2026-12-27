// SPDX-License-Identifier: MPL-2.0
using System.Windows;

namespace WpfLinks.Demo;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (e.Args is ["--check"] or ["--check-quick"] or ["--check-input"])
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            DemoCheck.Run(new MainWindow(), e.Args[0] == "--check-quick", e.Args[0] == "--check-input");
        }
        else if (e.Args is ["--frames", var directory])
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            DemoCheck.RecordPatch(directory);
        }
        else if (e.Args is ["--audio"])
            DemoSize.Open(new MainWindow());
        else if (e.Args is ["--examples", ..])
            DemoSize.Open(new GalleryWindow(e.Args.Length > 1 ? e.Args[1] : "patch"));
        else
            DemoSize.Open(new ExplorerWindow(stress: e.Args is not ["--studio"]));
    }
}
