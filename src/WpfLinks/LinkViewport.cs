// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Controls;

namespace WpfLinks;

/// <summary>A continuation point on a viewport boundary in host coordinates.</summary>
/// <param name="Position">The point where the visible part of the link ends.</param>
/// <param name="Side">The port direction facing the link.</param>
public readonly record struct OffscreenEndpoint(Point Position, Dock Side);

/// <summary>Supplies view information for virtualized rows that have no live WPF container.</summary>
public interface IVirtualLinkLayout
{
    /// <summary>Gets the expansion state of a missing group header.</summary>
    bool IsCollapsed(string groupId);

    /// <summary>Returns a boundary point for a scrolled row, or null for a missing ID or port.</summary>
    OffscreenEndpoint? Locate(string id, string? port);
}

public static partial class Links
{
    /// <summary>Returns the frozen centerline in host coordinates, or null for a hidden record.
    /// A bundled member returns the common path in the owner's direction.
    /// For branches, this is the individual segment. Use Branches.GetTrunk for the shared part.</summary>
    public static System.Windows.Media.Geometry? GetPath(FrameworkElement host, Link link) =>
        Session(host)?.PathFor(link);

    /// <summary>Identifies the option to keep a link when one end scrolls out of view.</summary>
    public static readonly DependencyProperty ShowOffscreenLinksProperty = DependencyProperty.RegisterAttached(
        "ShowOffscreenLinks", typeof(bool), typeof(Links), new PropertyMetadata(false, StyleChanged));

    /// <summary>Gets whether a single scrolled endpoint appears on the viewport boundary.</summary>
    public static bool GetShowOffscreenLinks(FrameworkElement host) =>
        (bool)host.GetValue(ShowOffscreenLinksProperty);

    /// <summary>Enables edge continuations. A link with both ends outside the view stays hidden.</summary>
    public static void SetShowOffscreenLinks(FrameworkElement host, bool value) =>
        host.SetValue(ShowOffscreenLinksProperty, value);

    /// <summary>Identifies the optional adapter for virtualized endpoints.</summary>
    public static readonly DependencyProperty VirtualLayoutProperty = DependencyProperty.RegisterAttached(
        "VirtualLayout", typeof(IVirtualLinkLayout), typeof(Links),
        new PropertyMetadata(null, (sender, _) => Session(sender)?.VirtualLayoutChanged()));

    /// <summary>Gets the adapter used when a container has been recycled.</summary>
    public static IVirtualLinkLayout? GetVirtualLayout(FrameworkElement host) =>
        (IVirtualLinkLayout?)host.GetValue(VirtualLayoutProperty);

    /// <summary>Sets the adapter used when a container has been recycled.</summary>
    public static void SetVirtualLayout(FrameworkElement host, IVirtualLinkLayout? value) =>
        host.SetValue(VirtualLayoutProperty, value);

    /// <summary>Queues a refresh after a virtual layout changes independently of WPF layout.</summary>
    public static void Refresh(FrameworkElement host) => Session(host)?.VirtualLayoutChanged();

    /// <summary>Applies pending link and parent changes immediately using current layout coordinates.</summary>
    /// <remarks>Consecutive collection changes normally share one update on the next frame.
    /// Call this on the UI thread after a batch if a consumer needs the drawing sooner.
    /// Hit testing already synchronizes automatically. This method does not force WPF layout.</remarks>
    public static void Synchronize(FrameworkElement host) => Session(host)?.Synchronize();
}
