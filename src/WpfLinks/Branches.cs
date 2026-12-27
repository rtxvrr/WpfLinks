// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Media;

namespace WpfLinks.Experimental;

/// <summary>Shares the first part of outgoing routes from a named port.</summary>
public static class Branches
{
    /// <summary>Identifies the requested trunk length in host units.</summary>
    public static readonly DependencyProperty LengthProperty = DependencyProperty.RegisterAttached(
        "Length", typeof(double), typeof(Branches),
        new PropertyMetadata(0.0, (host, _) => Links.Session(host)?.ModelChanged()),
        value => value is double d && d >= 0 && Compatibility.IsFinite(d));

    /// <summary>Gets the length. Zero disables branching.</summary>
    public static double GetLength(FrameworkElement host) => (double)host.GetValue(LengthProperty);

    /// <summary>Sets the shared length for named output ports with multiple destinations.</summary>
    public static void SetLength(FrameworkElement host, double value) => host.SetValue(LengthProperty, value);

    /// <summary>Gets the frozen path from the source to the junction, shared by every branch, or null.</summary>
    public static Geometry? GetTrunk(FrameworkElement host, Link link) => Links.Session(host)?.TrunkFor(link);

    /// <summary>Gets the count label of a visible shared trunk, or null.</summary>
    public static LinkLabel? GetCountLabel(FrameworkElement host, Link link) => Links.Session(host)?.TrunkLabelFor(link);
}
