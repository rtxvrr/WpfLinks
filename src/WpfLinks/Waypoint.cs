// SPDX-License-Identifier: MPL-2.0
using System.Windows;

namespace WpfLinks.Experimental;

/// <summary>Origin used to resolve an application-owned route point.</summary>
public enum WaypointOrigin
{
    /// <summary>Fixed in host coordinates.</summary>
    Host,
    /// <summary>Follows the source attachment.</summary>
    Source,
    /// <summary>Follows the destination attachment.</summary>
    Target
}

/// <summary>A point on a route stored independently from controls, ports and links.</summary>
/// <param name="Origin">Reference for the offset.</param>
/// <param name="Offset">Displacement from that reference, in host units.</param>
public readonly record struct Waypoint(WaypointOrigin Origin, Vector Offset)
{
    /// <summary>Records a host position using a particular coordinate system.</summary>
    public static Waypoint At(RouteRequest request, Point position, WaypointOrigin origin) =>
        new(origin, position - Reference(request, origin));

    /// <summary>Chooses the nearer attachment once. Moving the endpoints does not switch the origin.</summary>
    public static Waypoint Nearest(RouteRequest request, Point position) =>
        At(request, position, (position - request.Start).LengthSquared <= (position - request.End).LengthSquared
            ? WaypointOrigin.Source : WaypointOrigin.Target);

    /// <summary>Gets the point after scrolling, resizing or repositioning the endpoints.</summary>
    public Point Resolve(RouteRequest request) => Reference(request, Origin) + Offset;

    private static Point Reference(RouteRequest request, WaypointOrigin origin) => origin switch
    {
        WaypointOrigin.Host => default,
        WaypointOrigin.Source => request.Start,
        WaypointOrigin.Target => request.End,
        _ => throw new ArgumentOutOfRangeException(nameof(origin))
    };
}
