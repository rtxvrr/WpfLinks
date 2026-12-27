// SPDX-License-Identifier: MPL-2.0
using System.Windows.Media;

namespace WpfLinks;

/// <summary>A connection between two endpoint IDs in the same host.</summary>
/// <param name="Source">The ID where the gesture began.</param>
/// <param name="Target">The ID where the gesture ended.</param>
public sealed record Link(string Source, string Target)
{
    /// <summary>Optional application ID for distinguishing and persisting parallel connections.</summary>
    public string? Id { get; init; }

    /// <summary>Returns a copy with the supplied application ID.</summary>
    public Link WithId(string? id) => this with { Id = id };

    /// <summary>The source port ID, or null for automatic edge attachment.</summary>
    public string? SourcePort { get; init; }

    /// <summary>The target port ID, or null for automatic edge attachment.</summary>
    public string? TargetPort { get; init; }

    /// <summary>Overrides the host color for this link.</summary>
    public Color? Color { get; init; }

    /// <summary>Overrides the host stroke width in device-independent units.</summary>
    public double? Thickness { get; init; }

    /// <summary>Overrides the host route type.</summary>
    public LinkShape? Shape { get; init; }

    /// <summary>Returns a copy with the given port IDs. Pass null for automatic edge attachment.</summary>
    public Link WithPorts(string? sourcePort, string? targetPort) =>
        this with { SourcePort = sourcePort, TargetPort = targetPort };

    /// <summary>Returns a copy with new stroke overrides. Each null uses the host setting.</summary>
    public Link WithStyle(Color? color, double? thickness, LinkShape? shape) =>
        this with { Color = color, Thickness = thickness, Shape = shape };

#if NET35
    // The synthesized class record comparison calls Type.op_Equality, added in CLR 4.
    /// <inheritdoc />
    public bool Equals(Link? other) => other is not null &&
        Id == other.Id && Source == other.Source && Target == other.Target &&
        SourcePort == other.SourcePort && TargetPort == other.TargetPort &&
        Nullable.Equals(Color, other.Color) && Nullable.Equals(Thickness, other.Thickness) &&
        Shape == other.Shape;

    /// <inheritdoc />
    public override int GetHashCode() => unchecked(
        (Id?.GetHashCode() ?? 0) ^ ((Source?.GetHashCode() ?? 0) * 397 ^ (Target?.GetHashCode() ?? 0)) * 397 ^
        (SourcePort?.GetHashCode() ?? 0) * 31 ^ (TargetPort?.GetHashCode() ?? 0));
#endif
}
