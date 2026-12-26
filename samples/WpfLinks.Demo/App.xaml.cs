// SPDX-License-Identifier: MPL-2.0
using System.Windows;

namespace WpfLinks.Demo;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var window = new MainWindow();
        if (e.Args is ["--check"])
            DemoCheck.Run(window);
        else
            window.Show();
    }
}
