// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Media;

namespace WpfLinks;

public static partial class Links
{
    /// <summary>Identifies the high-contrast override. Null follows Windows.</summary>
    public static readonly DependencyProperty HighContrastProperty = DependencyProperty.RegisterAttached(
        "HighContrast", typeof(bool?), typeof(Links), new PropertyMetadata(null, StyleChanged));

    /// <summary>Gets the override for the current host.</summary>
    public static bool? GetHighContrast(FrameworkElement host) => (bool?)host.GetValue(HighContrastProperty);

    /// <summary>Uses the system palette and distinguishes selection and target states by shape and pattern.</summary>
    public static void SetHighContrast(FrameworkElement host, bool? value) => host.SetValue(HighContrastProperty, value);
}

internal sealed partial class LinkAdorner
{
    private static readonly DependencyProperty SystemContrast = ThemeProperty("SystemContrast", typeof(bool), false);
    private static readonly DependencyProperty SystemInk = ThemeProperty("SystemInk", typeof(Brush), Brushes.Black);
    private static readonly DependencyProperty SystemPaper = ThemeProperty("SystemPaper", typeof(Brush), Brushes.White);
    private Brush? paper;
    private Brush? ink;

    private static DependencyProperty ThemeProperty(string name, Type type, object defaultValue) =>
        DependencyProperty.Register(name, type, typeof(LinkAdorner),
            new PropertyMetadata(defaultValue, (d, _) => ((LinkAdorner)d).RequestRefresh()));

    private void FollowTheme()
    {
        SetResourceReference(SystemContrast, SystemParameters.HighContrastKey);
        SetResourceReference(SystemInk, SystemColors.WindowTextBrushKey);
        SetResourceReference(SystemPaper, SystemColors.WindowBrushKey);
    }

    private void ReadTheme()
    {
        bool high = Links.GetHighContrast(host) ?? (bool)GetValue(SystemContrast);
        ink = high ? (Brush)GetValue(SystemInk) : null;
        paper = high ? (Brush)GetValue(SystemPaper) : null;
    }
}
