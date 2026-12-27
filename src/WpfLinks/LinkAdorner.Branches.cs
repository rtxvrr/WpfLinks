// SPDX-License-Identifier: MPL-2.0
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using WpfLinks.Experimental;

namespace WpfLinks;

internal sealed partial class LinkSession
{
    internal Geometry? TrunkFor(Link link) => overlay.TrunkFor(link);
    internal LinkLabel? TrunkLabelFor(Link link) => overlay.TrunkLabelFor(link);
}

internal sealed partial class LinkAdorner
{
    private Dictionary<EndpointKey, Trunk>? trunks;

    private sealed class Trunk
    {
        internal readonly Line Drawing = new();
        internal readonly List<int> Owners = [];
        internal readonly HashSet<EndpointKey> Targets = [];
        internal readonly LinkAppearance CountStyle = new();
        internal LinkRoute Route;
        internal int Count;
    }

    private sealed partial class Line
    {
        internal Trunk? Stem { get; set; }
    }

    private void RebuildTrunks()
    {
        if (trunks != null)
            foreach (var trunk in trunks.Values)
                ports.Visual.Children.Remove(trunk.Drawing.Visual);
        trunks = null;
        if (Branches.GetLength(host) <= 0)
            return;
        var first = new Dictionary<EndpointKey, EndpointKey>();
        trunks = [];
        for (int i = 0; i < links.Count; i++)
        {
            if (projection[i] is not { Start.Port: not null } edge)
                continue;
            if (!first.TryGetValue(edge.Start, out var end))
                first.Add(edge.Start, edge.End);
            else if (end != edge.End && !trunks.ContainsKey(edge.Start))
                trunks.Add(edge.Start, new Trunk());
        }
    }

    private Trunk? Split(EndpointKey key, ref Attachment start, Attachment end)
    {
        if (trunks == null || !trunks.TryGetValue(key, out var trunk))
            return null;
        var normal = start.Outward;
        double length = Branches.GetLength(host);
        var junction = start.Position + normal * length;
        if (normal.LengthSquared < .5 || !new Rect(host.RenderSize).Contains(junction) ||
            (end.Position - junction) * normal < 8)
            return null;

        trunk.Route = new LinkRoute(start.Position, start.Position, junction, junction);
        start = new Attachment(junction, normal);
        return trunk;
    }

    private void RefreshTrunks()
    {
        foreach (var trunk in trunks!.Values)
        {
            trunk.Owners.Clear();
            trunk.Targets.Clear();
        }
        foreach (int i in paintOrder)
        {
            if (lines[i].Stem is not { } trunk)
                continue;
            trunk.Owners.Add(i);
            trunk.Targets.Add(projection[i]!.Value.End);
        }
        foreach (var trunk in trunks.Values)
        {
            var drawing = trunk.Drawing;
            if (trunk.Owners.Count == 0)
            {
                if (drawing.Route.HasValue)
                {
                    ports.Visual.Children.Remove(drawing.Visual);
                    drawing.Clear();
                }
                continue;
            }
            if (!drawing.Route.HasValue)
                ports.Visual.Children.Insert(0, drawing.Visual);
            if (trunk.Count != trunk.Targets.Count)
            {
                trunk.Count = trunk.Targets.Count;
                trunk.CountStyle.Label = trunk.Count > 1 ? trunk.Count.ToString(CultureInfo.InvariantCulture) : null;
            }
            SetTrunkEmphasis(trunk);
            bool preview = trunk.Owners.Contains(previewIndex);
            bool active = preview || trunk.Owners.Contains(highlighted);
            var brush = active ? Links.GetSelectionStroke(host) : Links.GetStroke(host);
            var label = LabelStyle.For(trunk.CountStyle, active, PixelsPerDip(), paper, ink);
            drawing.Draw(trunk.Route, ink ?? brush, Links.GetThickness(host) + (preview ? 4 : active ? 2 : 0),
                null, paper: paper, active: active, label: label);
        }
    }

    private void SetTrunkEmphasis(Trunk trunk)
    {
        foreach (int i in trunk.Owners)
            if (Emphasized(i))
            {
                SetEmphasis(trunk.Drawing, true);
                return;
            }
        SetEmphasis(trunk.Drawing, false);
    }

    private Trunk? HitTrunk(Point point)
    {
        if (trunks != null)
            foreach (var trunk in trunks.Values)
                if (trunk.Owners.Count != 0 && (trunk.Drawing.Label?.Bounds.Contains(point) == true ||
                    trunk.Drawing.Contains(point, true, Metrics)))
                    return trunk;
        return null;
    }

    private Line? TrunkDrawing(Link link)
    {
        EnsureFresh();
        return lines.GetValueOrDefault(projection.OwnerOf(link))?.Stem?.Drawing;
    }

    internal Geometry? TrunkFor(Link link) => TrunkDrawing(link)?.Centerline;
    internal LinkLabel? TrunkLabelFor(Link link) => TrunkDrawing(link)?.Label;
}
