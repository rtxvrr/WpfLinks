// SPDX-License-Identifier: MPL-2.0
using System.Windows;

namespace WpfLinks.Experimental;

/// <summary>Geometry in host coordinates. Both unit normals point out of the endpoint controls.</summary>
/// <param name="Start">Source attachment.</param>
/// <param name="StartOutward">Source normal.</param>
/// <param name="End">Destination attachment.</param>
/// <param name="EndOutward">Destination normal.</param>
/// <param name="Bounds">Available drawing area.</param>
/// <param name="Clearance">Preferred separation in device-independent units.</param>
/// <param name="Lane">Signed displacement for parallel connections.</param>
/// <param name="PixelsPerDip">Physical pixels per horizontal device-independent unit.</param>
public readonly record struct RouteRequest(Point Start, Vector StartOutward, Point End, Vector EndOutward,
    Rect Bounds, double Clearance, double Lane, double PixelsPerDip);

/// <summary>Returns intermediate points only. Null requests the built-in route. An empty list draws a straight line.</summary>
public delegate IEnumerable<Point>? RouteBuilder(Link link, RouteRequest request);

/// <summary>Result of the optional route builder on a visible path.</summary>
public enum RouteResult
{
    /// <summary>The record has no visible owner.</summary>
    Hidden,
    /// <summary>The built-in geometry is in use.</summary>
    Automatic,
    /// <summary>A supplied polyline passed validation.</summary>
    Custom,
    /// <summary>The builder failed or returned invalid geometry. The built-in path remains available.</summary>
    Rejected
}

/// <summary>Opt-in routing for committed paths. Keep builders fast and free of model edits.</summary>
public static class Routing
{
    /// <summary>Identifies the custom route callback.</summary>
    public static readonly DependencyProperty BuilderProperty = DependencyProperty.RegisterAttached(
        "Builder", typeof(RouteBuilder), typeof(Routing),
        new PropertyMetadata(null, (host, _) => Links.Session(host)?.InvalidateStyle(null)));

    /// <summary>Gets the callback used for committed connections.</summary>
    public static RouteBuilder? GetBuilder(FrameworkElement host) => (RouteBuilder?)host.GetValue(BuilderProperty);

    /// <summary>Sets the callback. Pass null to restore the built-in shapes.</summary>
    public static void SetBuilder(FrameworkElement host, RouteBuilder? value) => host.SetValue(BuilderProperty, value);

    /// <summary>Identifies the requested separation from ports and obstacles.</summary>
    public static readonly DependencyProperty ClearanceProperty = DependencyProperty.RegisterAttached(
        "Clearance", typeof(double), typeof(Routing),
        new PropertyMetadata(10.0, (host, _) => Links.Session(host)?.InvalidateStyle(null)),
        value => value is double d && d >= 0 && Compatibility.IsFinite(d));

    /// <summary>Gets the requested clearance in host units.</summary>
    public static double GetClearance(FrameworkElement host) => (double)host.GetValue(ClearanceProperty);

    /// <summary>Sets the requested clearance in host units.</summary>
    public static void SetClearance(FrameworkElement host, double value) => host.SetValue(ClearanceProperty, value);

    /// <summary>Rebuilds one route or all visible routes when application-owned routing data changes.</summary>
    public static void Invalidate(FrameworkElement host, Link? link = null) => Links.InvalidateStyle(host, link);

    /// <summary>Returns the latest geometry request while a builder is installed and the path is visible.</summary>
    public static RouteRequest? GetRequest(FrameworkElement host, Link link) => Links.Session(host)?.RouteRequestFor(link);

    /// <summary>Reports whether custom geometry was accepted.</summary>
    public static RouteResult GetResult(FrameworkElement host, Link link) =>
        Links.Session(host)?.RouteResultFor(link) ?? RouteResult.Hidden;
}
