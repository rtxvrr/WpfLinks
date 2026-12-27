// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Threading;

namespace WpfLinks.QuickStart;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        var app = new Application();
        var window = new MainWindow();
        if (args is not ["--check"])
            return app.Run(window);

        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Left = window.Top = -10_000;
        window.ShowActivated = window.ShowInTaskbar = false;
        window.Opacity = 0;
        window.ContentRendered += async (_, _) =>
        {
            try
            {
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                var routes = ((RoutingViewModel)window.DataContext).Routes;
                Require(Links.GetStatus(window.Host, routes[0]) == LinkStatus.Visible);
                Require(Links.GetStatus(window.Host, routes[2]) == LinkStatus.Continuation);
                window.Picker.SelectedIndex = 2;
                window.ShowBoth(window, new RoutedEventArgs());
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                Require(Links.GetStatus(window.Host, routes[2]) == LinkStatus.Visible);
                Require(Links.BeginKeyboardEdit(window.Host, new("Input 1", "out")));
                Require(Links.ConfirmKeyboardEdit(window.Host, new("Output 1000", "in")));
                Require(routes.Count == 4 && !string.IsNullOrEmpty(routes[3].Id));
                app.Shutdown(0);
            }
            catch (Exception error)
            {
                Console.Error.WriteLine(error);
                app.Shutdown(1);
            }
        };
        return app.Run(window);
    }

    private static void Require(bool condition)
    {
        if (!condition)
            throw new InvalidOperationException("The two-list quick start could not resolve the expected endpoint.");
    }
}
