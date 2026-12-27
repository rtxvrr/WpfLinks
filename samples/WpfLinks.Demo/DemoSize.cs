// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace WpfLinks.Demo;

internal static class DemoSize
{
    internal static void Open(Window window)
    {
        Fit(window, SystemParameters.WorkArea.Size);
        window.Show();
    }

    internal static void Fit(Window window, Size available)
    {
        var width = window.MinWidth - 16;
        var height = window.MinHeight - 40;
        window.MinWidth = Math.Min(700, available.Width);
        window.MinHeight = Math.Min(430, available.Height);
        window.Width = Math.Min(window.Width, available.Width);
        window.Height = Math.Min(window.Height, available.Height);

        // A Viewbox measures without bounds. Keep a finite viewport for virtualized lists.
        var content = (FrameworkElement)window.Content;
        window.Content = null;
        var viewport = new Decorator { Child = content };
        window.Content = viewport;
        viewport.SizeChanged += (_, e) =>
        {
            double ratio = Math.Min(e.NewSize.Width / width, e.NewSize.Height / height);
            if (ratio > 0)
                content.LayoutTransform = ratio >= 1 ? Transform.Identity : new ScaleTransform(ratio, ratio);
        };
    }
}
