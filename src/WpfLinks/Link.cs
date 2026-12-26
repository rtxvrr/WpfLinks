// SPDX-License-Identifier: MPL-2.0
using System.Windows.Media;

namespace WpfLinks;

/// <summary>A connection between two endpoint IDs in the same host.</summary>
/// <param name="Source">The ID where the gesture began.</param>
/// <param name="Target">The ID where the gesture ended.</param>
public sealed record Link(string Source, string Target)
{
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
}
