// SPDX-License-Identifier: MPL-2.0
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace WpfLinks.Demo;

internal static partial class DemoCheck
{
    internal static async void RecordPatch(string directory)
    {
        try
        {
            Directory.CreateDirectory(directory);
            var page = new PatchPage();
            var window = new Window { Content = page, SizeToContent = SizeToContent.WidthAndHeight };
            ShowOffScreen(window);
            await Idle();
            await page.Record(directory);
            window.Close();
            Application.Current.Shutdown(0);
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            Application.Current.Shutdown(1);
        }
    }
}

public partial class PatchPage
{
    private static void Verify(bool success)
    {
        if (!success)
            throw new InvalidOperationException("The patch bay lost a route.");
    }

    private void Connect()
    {
        Verify(Links.BeginKeyboardEdit(Host, new("beat", Out)));
        Verify(Links.PreviewKeyboardTarget(Host, new LinkAddress("phones", In)));
        Verify(Links.ConfirmKeyboardEdit(Host, new("phones", In)));
    }

    internal async Task Check()
    {
        Verify(routes.Count == 2 && routes.All(route => Links.GetStatus(Host, route) == LinkStatus.Visible));
        Connect();
        Verify(routes.Count == 3);
        foreach (var button in new[] { Steps, Wave, Curve })
        {
            Choose(button, new RoutedEventArgs());
            SetProgress(Group.Visibility == Visibility.Visible ? 0 : 1);
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Verify(routes.All(route => Links.GetStatus(Host, route) == LinkStatus.Visible));
        }
        Links.SetSelectedLink(Host, routes[2]);
        Verify(Links.DeleteSelected(Host));
        Reset(this, new RoutedEventArgs());
    }

    // Render this view alone. The pointer is a WPF Path. No screen pixels or hardware input are used.
    internal async Task Record(string directory)
    {
        PanelRoot.UpdateLayout();
        var target = new RenderTargetBitmap(920, 500, 96, 96, PixelFormats.Pbgra32);
        void PointAt(Point p, double pulse = 0)
        {
            Pointer.Visibility = Visibility.Visible;
            CursorPosition.X = p.X - 30;
            CursorPosition.Y = p.Y - 30;
            Ripple.Width = Ripple.Height = 15 + Math.Clamp(pulse, 0, 1) * 40;
            Ripple.Opacity = pulse is > 0 and < 1 ? 1 - pulse : 0;
        }

        static double Ease(double value)
        {
            double t = Math.Clamp(value, 0, 1);
            return t * t * (3 - 2 * t);
        }
        static Point Move(Point a, Point b, double t) => a + (b - a) * Ease(t);
        Point Center(FrameworkElement element) =>
            element.TranslatePoint(new Point(element.ActualWidth / 2, element.ActualHeight / 2), PanelRoot);
        void Frame(string name, int number)
        {
            PanelRoot.UpdateLayout();
            Links.Synchronize(Host);
            target.Clear();
            target.Render(PanelRoot);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(target));
            using var file = File.Create(Path.Combine(directory, $"{name}-{number:D3}.png"));
            encoder.Save(file);
        }

        Links.SetId(Tip, "pointer");
        Links.SetPorts(Tip, [new Port { Id = In, Fill = Brushes.Transparent, Side = Dock.Left, Radius = .1 }]);
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Point rest = new(450, 381), from = new(275, 353.5), to = new(645, 261.5);
        var middle = Move(from, to, .5);
        for (int i = 0; i < 128; i++)
        {
            Point p = i switch
            {
                < 22 => Move(rest, from, (i - 4) / 17d),
                < 61 => Move(from, to, (i - 25) / 35d),
                < 94 => Move(to, middle, (i - 70) / 21d),
                _ => Move(middle, rest, (i - 103) / 19d)
            };
            PointAt(p, i switch { < 40 => (i - 20) / 12d, < 79 => (i - 59) / 13d, _ => (i - 92) / 12d });
            if (i == 25)
            {
                Verify(Links.BeginKeyboardEdit(Host, new("beat", Out)));
                Verify(Links.PreviewKeyboardTarget(Host, new LinkAddress("pointer", In)));
            }
            if (i is >= 25 and < 60)
            {
                TipPosition.X = p.X;
                TipPosition.Y = p.Y - 80;
                Links.Synchronize(Host);
            }
            if (i == 60)
            {
                Verify(Links.ConfirmKeyboardEdit(Host, new("phones", In)));
                Links.SetId(Tip, null);
            }
            if (i == 93)
            {
                var hit = Links.HitTest(Host, new Point(p.X, p.Y - 79));
                Verify(ReferenceEquals(hit, routes[2]));
                Links.SetSelectedLink(Host, hit);
            }
            if (i == 104)
                Verify(Links.DeleteSelected(Host));
            Frame("connect", i);
        }

        Connect();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var fold = Center(Fold);
        var steps = Center(Steps);
        var wave = Center(Wave);
        var curve = Center(Curve);
        for (int i = 0; i < 164; i++)
        {
            var p = i switch
            {
                < 19 => Move(rest, fold, i / 18d),
                < 58 => Move(fold, steps, (i - 35) / 21d),
                < 80 => Move(steps, wave, (i - 69) / 10d),
                < 108 => Move(wave, fold, (i - 90) / 17d),
                < 140 => Move(fold, curve, (i - 120) / 19d),
                _ => Move(curve, rest, (i - 142) / 19d)
            };
            int click = i < 56 ? 18 : i < 79 ? 56 : i < 107 ? 79 : i < 139 ? 107 : 139;
            PointAt(p, (i - click) / 11d);
            if (i is 56 or 79 or 139)
                Choose(i == 56 ? Steps : i == 79 ? Wave : Curve, new RoutedEventArgs());
            SetProgress(Ease((i - 18) / 13d) - Ease((i - 107) / 13d));
            Frame("group", i);
        }
    }
}
