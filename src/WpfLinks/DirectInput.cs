// SPDX-License-Identifier: MPL-2.0
using System.Windows;

namespace WpfLinks.Experimental;

/// <summary>Opt-in pen and touch handling for explicit port grips. Framework 3.5 supports pen only.</summary>
/// <remarks>Verify capture, promotion and panning on the intended hardware before deployment.</remarks>
public static class DirectInput
{
    /// <summary>Identifies the setting that enables explicit contact input on this host.</summary>
    public static readonly DependencyProperty IsEnabledProperty = DependencyProperty.RegisterAttached(
        "IsEnabled", typeof(bool), typeof(DirectInput),
        new PropertyMetadata(false, (d, e) => Links.Session(d)?.ListenForContacts((bool)e.NewValue)));

    /// <summary>Gets whether direct input owns pen and touch gestures on ports.</summary>
    public static bool GetIsEnabled(FrameworkElement host) => (bool)host.GetValue(IsEnabledProperty);

    /// <summary>Enables explicit grips and excludes promoted mouse events from this host's mouse recognizer.</summary>
    public static void SetIsEnabled(FrameworkElement host, bool value) => host.SetValue(IsEnabledProperty, value);

    /// <summary>Identifies the minimum hit radius for a pen or fingertip.</summary>
    public static readonly DependencyProperty GripRadiusProperty = DependencyProperty.RegisterAttached(
        "GripRadius", typeof(double), typeof(DirectInput), new PropertyMetadata(16.0),
        value => value is double d && d > 0 && Compatibility.IsFinite(d));

    /// <summary>Gets the minimum grip radius in device-independent units.</summary>
    public static double GetGripRadius(FrameworkElement host) => (double)host.GetValue(GripRadiusProperty);

    /// <summary>Sets the minimum grip radius without changing the rendered symbol or mouse hit area.</summary>
    public static void SetGripRadius(FrameworkElement host, double value) => host.SetValue(GripRadiusProperty, value);

    /// <summary>Reports whether a pen or touch currently owns a gesture.</summary>
    public static bool HasContact(FrameworkElement host) => Links.Session(host)?.HasContact == true;
}
