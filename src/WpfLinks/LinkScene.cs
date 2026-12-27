// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Media;

namespace WpfLinks.Experimental;

/// <summary>A snapshot of visible committed paths. It contains no element references, link IDs or port names.</summary>
public sealed class LinkScene
{
    internal LinkScene(Size size, List<ScenePath> paths)
    {
        Size = size;
        Paths = paths.AsReadOnly();
    }

    /// <summary>Gets the clipping area in device-independent units.</summary>
    public Size Size { get; }

    /// <summary>Gets paths in paint order. Shared segments occur once.</summary>
    public ReadOnlyCollection<ScenePath> Paths { get; }

    /// <summary>Captures the current drawing in host coordinates. Captions are omitted unless explicitly approved.</summary>
    /// <remarks>Call on the host dispatcher. Approval must not edit the diagram. A shared trunk has no user caption.</remarks>
    public static LinkScene Capture(FrameworkElement host, Predicate<Link>? allowLabel = null) =>
        Links.Session(host)?.CaptureScene(allowLabel) ?? new LinkScene(host.RenderSize, []);
}

/// <summary>Frozen route geometry and value-only style information. Complex brushes are omitted.</summary>
public sealed class ScenePath
{
    internal ScenePath(Geometry stroke) => Stroke = stroke;

    /// <summary>Gets the stroke after trimming space for markers.</summary>
    public Geometry Stroke { get; }

    /// <summary>Gets a solid stroke color, or null for a complex brush.</summary>
    public Color? Color { get; internal init; }

    /// <summary>Gets the combined line and brush opacity, independent of color alpha.</summary>
    public double Opacity { get; internal init; }

    /// <summary>Gets the stroke width in host units.</summary>
    public double Thickness { get; internal init; }

    /// <summary>Gets whether the stroke uses dashes.</summary>
    public bool Dashed { get; internal init; }

    /// <summary>Gets the source symbol when drawn.</summary>
    public Geometry? StartMarker { get; internal init; }

    /// <summary>Gets the destination symbol when drawn.</summary>
    public Geometry? EndMarker { get; internal init; }

    /// <summary>Gets an offscreen continuation position when drawn.</summary>
    public Point? Continuation { get; internal init; }

    /// <summary>Gets the optional clipping region for crossings.</summary>
    public Geometry? Clip { get; internal init; }

    /// <summary>Gets an explicitly approved visible caption.</summary>
    public LinkLabel? Label { get; internal init; }
}
