// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace WpfLinks.Demo;

internal static class DemoCheck
{
    // Use the real window and its default template without taking focus or capturing input.
    internal static void Run(MainWindow window)
    {
        window.ShowActivated = false;
        window.ShowInTaskbar = false;
        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Left = window.Top = -10000;
        window.WindowStyle = WindowStyle.None;
        window.Opacity = 0;
        window.ContentRendered += Verify;
        window.Show();

        async void Verify(object? sender, EventArgs e)
        {
            window.ContentRendered -= Verify;
            try
            {
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                var host = window.Surface;
                var layer = AdornerLayer.GetAdornerLayer(host);
                var overlay = layer.GetAdorners(host).Single(a => a.GetType().Assembly == typeof(Links).Assembly);
                Rect[] Lines() => Enumerable.Range(0, VisualTreeHelper.GetChildrenCount(overlay))
                    .Select(i => ((DrawingVisual)VisualTreeHelper.GetChild(overlay, i)).ContentBounds)
                    .Where(b => !b.IsEmpty).ToArray();

                var initial = Lines();
                Require(initial.Length == 3 && !overlay.IsHitTestVisible, "Expected three initial links.");
                window.LinkMode.IsChecked = true;
                window.MicOffset.Value = 40;
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                Require(Links.GetModifiers(host) == ModifierKeys.None, "The modifier binding did not change.");
                var moved = Lines();
                Require(moved[0] != initial[0] && moved[1] != initial[1] && moved[2] == initial[2],
                    "Moving the microphone should change only its two links.");
                window.Undo.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                Require(Lines().Length == 2, "Undo should remove one link.");
                window.Reset.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                Require(Lines().SequenceEqual(initial) && Links.GetModifiers(host) == ModifierKeys.Shift,
                    "Reset should restore the original positions and gesture.");
                window.Outputs.ScrollToBottom();
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                Require(Lines().Length < 3, "The viewport should hide scrolled-out endpoints.");
                Application.Current.Shutdown(0);
            }
            catch (Exception error)
            {
                Console.Error.WriteLine(error);
                Application.Current.Shutdown(1);
            }
        }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
