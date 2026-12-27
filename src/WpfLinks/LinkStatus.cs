// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Documents;

namespace WpfLinks;

/// <summary>Describes how a particular connection appears in the current layout.</summary>
public enum LinkStatus
{
    /// <summary>The route is drawn between two visible endpoints.</summary>
    Visible,
    /// <summary>The route is drawn with one continuation at a viewport boundary.</summary>
    Continuation,
    /// <summary>Another record draws the shared path for this group pair.</summary>
    Bundled,
    /// <summary>The host is unloaded or has no active connection collection.</summary>
    InactiveHost,
    /// <summary>The loaded host cannot find an adorner layer.</summary>
    MissingAdornerLayer,
    /// <summary>The collection does not contain this link instance.</summary>
    NotInCollection,
    /// <summary>An endpoint ID or port name is blank.</summary>
    InvalidEndpoint,
    /// <summary>A parent is ambiguous or has an invalid ID or port.</summary>
    InvalidParent,
    /// <summary>A parent chain revisits the same child.</summary>
    ParentCycle,
    /// <summary>Both ends resolve to the same endpoint, possibly after a collapse.</summary>
    SameEndpoint,
    /// <summary>No container or virtual boundary is available for this endpoint.</summary>
    Unrealized,
    /// <summary>Multiple live elements have the same ID in this host.</summary>
    DuplicateId,
    /// <summary>The named port does not exist on the realized endpoint.</summary>
    MissingPort,
    /// <summary>Multiple ports on one endpoint have the same name.</summary>
    DuplicatePort,
    /// <summary>The endpoint is hidden or has no usable bounds.</summary>
    Hidden,
    /// <summary>One or both ends are outside the viewport and no route is drawn.</summary>
    Offscreen,
    /// <summary>The endpoints overlap or the attachments coincide.</summary>
    Overlap
}

public static partial class Links
{
    /// <summary>Reports the current route or the first reason it cannot be drawn.</summary>
    /// <remarks>Pass the actual collection instance of the link. The query flushes pending
    /// updates without forcing layout. It returns no controls and subscribes to no events.</remarks>
    public static LinkStatus GetStatus(FrameworkElement host, Link link)
    {
        if (Session(host) is { } session)
            return session.Status(link);
        return host.IsLoaded && GetConnections(host) != null && AdornerLayer.GetAdornerLayer(host) == null
            ? LinkStatus.MissingAdornerLayer : LinkStatus.InactiveHost;
    }
}
