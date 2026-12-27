// SPDX-License-Identifier: MPL-2.0
using System.Windows;

namespace WpfLinks.Experimental;

/// <summary>Shows gaps beneath a selected route after geometry settles. Hit testing uses the complete paths.</summary>
public static class Crossings
{
    /// <summary>Identifies the opt-in display of line crossings.</summary>
    public static readonly DependencyProperty IsEnabledProperty = DependencyProperty.RegisterAttached(
        "IsEnabled", typeof(bool), typeof(Crossings),
        new PropertyMetadata(false, (sender, _) => Links.Session(sender)?.CrossingsChanged()));

    /// <summary>Gets whether the host marks crossings under its selected connection.</summary>
    public static bool GetIsEnabled(FrameworkElement host) => (bool)host.GetValue(IsEnabledProperty);

    /// <summary>Enables or clears gaps on this host.</summary>
    public static void SetIsEnabled(FrameworkElement host, bool value) => host.SetValue(IsEnabledProperty, value);

    private static readonly DependencyPropertyKey CountKey = DependencyProperty.RegisterAttachedReadOnly(
        "Count", typeof(int), typeof(Crossings), new PropertyMetadata(0));

    /// <summary>Identifies the read-only number of gaps currently shown.</summary>
    public static readonly DependencyProperty CountProperty = CountKey.DependencyProperty;

    /// <summary>Gets the number of marked crossings. The count resets while geometry changes.</summary>
    public static int GetCount(FrameworkElement host) => (int)host.GetValue(CountProperty);

    internal static void Report(FrameworkElement host, int count)
    {
        if (GetCount(host) != count)
            host.SetValue(CountKey, count);
    }
}
