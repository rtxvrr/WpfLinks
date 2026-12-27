// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;

namespace WpfLinks;

/// <summary>One model record represented by a picked line or a continuation marker.</summary>
public sealed class LinkCandidate
{
    internal LinkCandidate(Link link, bool? remoteSource)
    {
        Link = link;
        RemoteSource = remoteSource;
    }

    /// <summary>Gets the exact collection entry, including a member of a folded group.</summary>
    public Link Link { get; }

    /// <summary>True for an offscreen source, false for an offscreen target, null for a stroke pick.</summary>
    public bool? RemoteSource { get; }
}

public static partial class Links
{
    internal static readonly ReadOnlyCollection<LinkCandidate> NoCandidates = new List<LinkCandidate>().AsReadOnly();

    /// <summary>Identifies the command for a marker click or a second click on overlapping links.</summary>
    public static readonly DependencyProperty InspectCommandProperty = DependencyProperty.RegisterAttached(
        "InspectCommand", typeof(ICommand), typeof(Links));

    /// <summary>Gets the host's optional ambiguity picker.</summary>
    public static ICommand? GetInspectCommand(FrameworkElement host) => (ICommand?)host.GetValue(InspectCommandProperty);

    /// <summary>Receives a read-only list of candidates in collection order.</summary>
    public static void SetInspectCommand(FrameworkElement host, ICommand? value) => host.SetValue(InspectCommandProperty, value);

    /// <summary>Lists all model records at a point in host coordinates, respecting interactive controls.</summary>
    public static ReadOnlyCollection<LinkCandidate> InspectAt(FrameworkElement host, Point point) =>
        Session(host)?.InspectAt(point) ?? NoCandidates;

    /// <summary>Identifies a temporary highlight that leaves the selection and edit handles intact.</summary>
    public static readonly DependencyProperty PreviewLinkProperty = DependencyProperty.RegisterAttached(
        "PreviewLink", typeof(Link), typeof(Links), new PropertyMetadata(null, (d, _) => Session(d)?.PreviewChanged()));

    /// <summary>Gets the record currently being inspected.</summary>
    public static Link? GetPreviewLink(FrameworkElement host) => (Link?)host.GetValue(PreviewLinkProperty);

    /// <summary>Highlights one record temporarily. Pass null to restore the previous appearance.</summary>
    public static void SetPreviewLink(FrameworkElement host, Link? value) => host.SetValue(PreviewLinkProperty, value);
}

internal sealed partial class LinkAdorner
{
    private int previewIndex = -1;

    internal ReadOnlyCollection<LinkCandidate> InspectAt(Point point, bool markersOnly = false)
    {
        EnsureFresh();
        var owners = new HashSet<int>();
        foreach (var i in paintOrder)
            if (lines[i].MarkerHit(point))
                owners.Add(i);
        bool marker = owners.Count != 0;
        if (!marker && HitTrunk(point) is { } stem)
            owners.UnionWith(stem.Owners);
        else if (!marker && !markersOnly)
            foreach (var i in paintOrder)
                if (lines[i].Contains(point, true, Metrics))
                    owners.Add(i);
        if (owners.Count == 0)
            return Links.NoCandidates;

        var result = new List<LinkCandidate>();
        for (int i = 0; i < links.Count; ++i)
        {
            int owner = projection.Owner(i);
            if (!owners.Contains(owner))
                continue;
            var member = links[i];
            bool? remote = null;
            if (marker && projection[owner] is { } edge)
            {
                var source = projection.Project(new(member.Source, member.SourcePort));
                remote = (source == edge.Start) == lines[owner].IsStartMarker;
            }
            result.Add(new LinkCandidate(member, remote));
        }
        return result.AsReadOnly();
    }
}
