// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace WpfLinks;

internal sealed partial class LinkAdorner : Adorner, IDisposable
{
    private readonly FrameworkElement host;
    private readonly ObservableCollection<Link> links;
    private readonly VisualCollection children;
    private readonly Dictionary<int, Line> lines = [];
    private readonly List<int> paintOrder = [];
    private readonly Line guide = new();
    private const int SpareLimit = 64;
    private readonly List<Line> spare = [];
    private bool orderDirty;
    internal int DrawingCount => lines.Count;
    internal int SpareCount => spare.Count;
    private readonly Pen probe = new(Brushes.Black, 1);
    private readonly PortScene ports = new();
    private readonly Projection projection = new();
    internal LinkHierarchy Hierarchy => projection.Hierarchy;
    private IEnumerable<LinkParent>? pendingParents;
    private bool parentsDirty;
    private readonly Dictionary<string, UIElement?> endpoints = new(StringComparer.Ordinal);
    private readonly List<string> previousGroups = [];
    private readonly Func<string, bool> collapsed;
    private readonly Dictionary<string, Anchor?> bounds = new(StringComparer.Ordinal);
    private readonly Dictionary<Transform, TransformWatch> observers = [];
    private readonly List<Transform> expired = [];
    private readonly HashSet<string> moved = new(StringComparer.Ordinal);
    private readonly HashSet<int> affected = [];
    private bool pending;
    private bool retired;
    private bool indexDirty = true;
    private bool projectionDirty = true;
    private bool checkVirtualGroups;
    private bool positionsDirty = true;
    private bool selectionDirty;
    private bool scanOnLayout;
    private int highlighted = -1;
    internal RefreshMetrics? Metrics { get; set; }

    internal LinkAdorner(FrameworkElement host, ObservableCollection<Link> links) : base(host)
    {
        this.host = host;
        this.links = links;
        collapsed = IsCollapsed;
        children = new VisualCollection(this);
        children.Add(guide.Visual);
        children.Add(ports.Visual);
        IsHitTestVisible = false;
        ClipToBounds = true;
        Focusable = false;
        FollowTheme();
    }

    protected override int VisualChildrenCount => children.Count;
    protected override Visual GetVisualChild(int index) => children[index];

    internal void SetParents(IEnumerable<LinkParent>? parents)
    {
        pendingParents = parents;
        parentsDirty = true;
        RequestRefresh(reindex: true);
    }

    private bool IsCollapsed(string id)
    {
        if (!endpoints.TryGetValue(id, out var element))
            return Links.GetVirtualLayout(host)?.IsCollapsed(id) == true;
        if (element == null)
            return false;
        if (DependencyPropertyHelper.GetValueSource(element, Links.IsExpandedProperty).BaseValueSource
            != BaseValueSource.Default)
            return !Links.GetIsExpanded(element);
        return element switch
        {
            TreeViewItem item => !item.IsExpanded,
            Expander expander => !expander.IsExpanded,
            _ => !Links.GetIsExpanded(element)
        };
    }

    internal void Preview(UIElement? element, Point point, string? port = null)
    {
        previewDraft = element == null ? null : new LinkDraft(new(Links.GetId(element)!, port));
        MovePreview(point);
    }

    internal void RequestRefresh(bool reindex = false)
    {
        indexDirty |= reindex;
        positionsDirty = true;
        Schedule();
    }

    internal bool Replace(int index, Link previous, Link next)
    {
        if (projectionDirty || parentsDirty || trunks != null || motion != null || !projection.Replace(index, previous, next))
            return false;
        if (previous.Source != next.Source || previous.Target != next.Target)
            logicalIncident = null;
        focusDirty |= focusing || Links.GetFocusFilter(host) != null || Links.GetHighlightChain(host);
        selectionDirty = true;
        int owner = projection.OwnerOf(next);
        if (lines.TryGetValue(owner, out var drawing))
            drawing.InvalidateStyle();
        // A newly connected element may need transform and clip observers.
        if (previous.Source != next.Source || previous.Target != next.Target ||
            previous.SourcePort != next.SourcePort || previous.TargetPort != next.TargetPort)
            RequestRefresh();
        else
        {
            if (drawing != null)
                styleChanges.Add(owner);
            Schedule();
        }
        return true;
    }

    internal void ModelChanged()
    {
        animateNew = motion != null;
        logicalIncident = null;
        projectionDirty = true;
        RequestRefresh(reindex: true);
    }

    internal void SelectionChanged()
    {
        selectionDirty = true;
        focusDirty |= Links.GetHighlightChain(host);
        Schedule();
    }

    internal void VirtualLayoutChanged()
    {
        checkVirtualGroups = true;
        RequestRefresh(reindex: true);
    }

    private bool GroupsChanged()
    {
        // ItemLinkLayout reports view changes explicitly. A custom layout may
        // change its answer for an unrealized ancestor during recycling.
        if (checkVirtualGroups || Links.GetVirtualLayout(host) is not (null or ItemLinkLayout))
            return projection.AnyGroupChanged(collapsed);
        // A header can gain or lose its container as rows scroll past the viewport.
        // Without an adapter, an absent header always resolves as expanded.
        foreach (var id in previousGroups)
            if (!endpoints.ContainsKey(id) && projection.GroupChanged(id, collapsed))
                return true;
        foreach (var id in endpoints.Keys)
            if (projection.GroupChanged(id, collapsed))
                return true;
        return false;
    }

    internal void LayoutChanged()
    {
        // LayoutUpdated is dispatcher-wide. Most layouts only need fresh coordinates.
        if (!indexDirty && !scanOnLayout)
        {
            foreach (var endpoint in endpoints.Values)
            {
                if (endpoint == null || !AdornedElement.IsAncestorOf(endpoint))
                {
                    indexDirty = true;
                    break;
                }
            }
        }
        RequestRefresh(reindex: scanOnLayout);
    }

    private void Schedule()
    {
        if (pending || retired)
            return;

        pending = true;
        CompositionTarget.Rendering += OnFrame;
    }

    private void OnFrame(object? sender, EventArgs e) => Refresh();

    internal void Refresh()
    {
        // A previous Rendering subscriber may have detached this host on the same frame.
        if (retired)
            return;
        if (pending)
        {
            CompositionTarget.Rendering -= OnFrame;
            pending = false;
        }

        if (indexDirty)
        {
            Metrics?.Start();
            previousGroups.Clear();
            foreach (var id in endpoints.Keys)
                if (projection.TracksGroup(id))
                    previousGroups.Add(id);
            endpoints.Clear();
            scanOnLayout = false;
            Index(AdornedElement);
            projectionDirty = projectionDirty || parentsDirty || GroupsChanged();
            checkVirtualGroups = false;
            indexDirty = false;
            Metrics?.EndIndex();
        }
        if (positionsDirty)
        {
            ReadTheme();
            ReadMotion();
        }
        if (projectionDirty)
        {
            Metrics?.Start();
            if (parentsDirty)
            {
                projection.SetParents(pendingParents);
                pendingParents = null;
                parentsDirty = false;
                if (Metrics is { } counters)
                    counters.ParentPasses++;
            }
            projection.Update(links, collapsed, Links.GetBundleGroupLinks(host));
            ReconcileMotion();
            RebuildTrunks();
            Metrics?.EndProjection();
            projectionDirty = false;
            focusDirty |= focusing || Links.GetFocusFilter(host) != null || Links.GetHighlightChain(host);
        }
        bool focusChanged = focusDirty;
        if (focusChanged)
            ApplyFocus();
        Metrics?.Start();
        var updateTools = positionsDirty || selectionDirty || moved.Count != 0 || toolsDirty || styleChanges.Count != 0;
        var refreshAll = positionsDirty;
        if (refreshAll)
        {
            foreach (var watch in observers.Values)
                watch.Ids.Clear();
            RefreshLines();
            animateNew = false;
            positionsDirty = false;
        }
        else if (moved.Count != 0 || selectionDirty || styleChanges.Count != 0)
        {
            affected.Clear();
            if (styleChanges.Count != 0)
                affected.UnionWith(styleChanges);
            if (selectionDirty)
            {
                int peek = projection.OwnerOf(Links.GetPreviewLink(host));
                if (peek != previewIndex)
                {
                    if (lines.ContainsKey(previewIndex))
                        affected.Add(previewIndex);
                    if (lines.ContainsKey(peek))
                        affected.Add(peek);
                    previewIndex = peek;
                    orderDirty = true;
                }
                UpdateSelectionOwners(trackChanges: true);
            }
            var settings = ReadDrawingOptions();
            foreach (var id in moved)
            {
                bounds.Remove(id);
                if (endpoints.GetValueOrDefault(id) is { } element)
                    UpdatePorts(id, element, settings);
                projection.Collect(id, affected);
            }
            foreach (var index in affected)
                RefreshLine(index, settings);
        }
        selectionDirty = false;
        styleChanges.Clear();
        if (orderDirty)
            UpdateOrder();
        if (trunks != null)
        {
            if (updateTools)
                RefreshTrunks();
            else if (focusChanged)
                foreach (var trunk in trunks.Values)
                    SetTrunkEmphasis(trunk);
        }
        moved.Clear();
        Metrics?.EndDrawing();

        if (updateTools)
            RefreshTools();
        DrawPreview();
        if (bridgesDirty)
            ScheduleBridges();

        if (refreshAll)
        {
            foreach (var (transform, watch) in observers)
                if (watch.Ids.Count == 0)
                    expired.Add(transform);
            foreach (var transform in expired)
            {
                if (!transform.IsFrozen)
                    transform.Changed -= observers[transform].Changed;
                observers.Remove(transform);
            }
            expired.Clear();
        }
    }

    private void RefreshLines()
    {
        bounds.Clear();
        var settings = ReadDrawingOptions();
        bool watchView = settings.ShowOffscreen && Links.GetVirtualLayout(host) is ItemLinkLayout;
        ports.Begin();
        affected.Clear();
        foreach (var (id, element) in endpoints)
        {
            if (element == null)
                continue;
            UpdatePorts(id, element, settings);
            // A continuation needs one real, visible end. Measure even clipped
            // endpoints once to keep their transform subscriptions current.
            if ((watchView || projection.HasLinks(id)) && Resolve(id) != null)
                projection.Collect(id, affected);
        }
        ports.End();

        int peek = projection.OwnerOf(Links.GetPreviewLink(host));
        orderDirty |= previewIndex != peek;
        previewIndex = peek;
        UpdateSelectionOwners(trackChanges: false);
        // Retire last frame's paths before allocating replacements. The old
        // indices may no longer be valid after a collection reset.
        int idle = spare.Count;
        for (int i = paintOrder.Count - 1; i >= 0; i--)
            if (!affected.Contains(paintOrder[i]))
                Release(paintOrder[i], recycle: true);
        try
        {
            foreach (var index in affected)
                RefreshLine(index, settings);
        }
        finally
        {
            // A plain row that changed its ID may have exactly the same geometry.
            // Retain that geometry only for the duration of this refresh.
            for (int i = idle; i < spare.Count; ++i)
                if (spare[i].Route != null)
                    spare[i].Clear();
        }
    }

    private Line Acquire()
    {
        if (spare.Count == 0)
            return new Line();
        int last = spare.Count - 1;
        var line = spare[last];
        spare.RemoveAt(last);
        return line;
    }

    private void Release(int index, bool recycle = false)
    {
        if (!lines.Remove(index, out var line))
            return;
        orderDirty = true;
        motion?.Remove(line);
        if (spare.Count < SpareLimit)
        {
            if (!recycle || !line.CanReuse(commonPen))
                line.Clear();
            spare.Add(line);
        }
    }

    private readonly HashSet<int> additional = [];
    private bool IsSelected(int index) => index == highlighted || additional.Contains(index);

    private void UpdateSelectionOwners(bool trackChanges)
    {
        int next = projection.OwnerOf(Links.GetSelectedLink(host));
        var selection = Links.GetSelectedLinks(host);
        if (next == highlighted && selection.Count <= 1 && additional.Count == 0)
            return;

        if (trackChanges)
        {
            Mark(highlighted);
            Mark(next);
            foreach (int previous in additional)
                Mark(previous);
        }
        highlighted = next;
        additional.Clear();
        for (int i = 0; i < selection.Count - 1; i++)
        {
            int owner = projection.OwnerOf(selection[i]);
            if (owner >= 0 && owner != highlighted && additional.Add(owner) && trackChanges)
                Mark(owner);
        }
        orderDirty = true;

        void Mark(int index)
        {
            if (lines.ContainsKey(index))
                affected.Add(index);
        }
    }

    private void UpdateOrder()
    {
        bridgesDirty = true;
        paintOrder.Clear();
        foreach (var index in lines.Keys)
            if (!IsSelected(index) && index != previewIndex)
                paintOrder.Add(index);
        paintOrder.Sort();
        if (additional.Count != 0)
        {
            int start = paintOrder.Count;
            foreach (int index in additional)
                if (index != previewIndex && lines.ContainsKey(index))
                    paintOrder.Add(index);
            paintOrder.Sort(start, paintOrder.Count - start, null);
        }
        if (highlighted != previewIndex && lines.ContainsKey(highlighted))
            paintOrder.Add(highlighted);
        if (lines.ContainsKey(previewIndex))
            paintOrder.Add(previewIndex);

        // A recycled drawing can stay attached if it already has the right slot.
        int same = 0;
        while (same < paintOrder.Count && same < children.Count - 2 &&
               children[same] == lines[paintOrder[same]].Visual)
            same++;
        if (children.Count - 2 > same)
            children.RemoveRange(same, children.Count - 2 - same);
        for (int i = same; i < paintOrder.Count; i++)
            children.Insert(i, lines[paintOrder[i]].Visual);
        orderDirty = false;
    }

    internal LinkStatus Status(Link link)
    {
        EnsureFresh();
        int index = projection.OwnerOf(link);
        if (index < 0)
            return LinkStatus.NotInCollection;
        if (projection[index] is not { } edge)
            return projection.ExplainUnresolved(link);
        if (lines.TryGetValue(index, out var drawing))
        {
            if (!ReferenceEquals(link, links[index]))
                return LinkStatus.Bundled;
            return drawing.HasContinuation ? LinkStatus.Continuation : LinkStatus.Visible;
        }

        var source = EndpointStatus(edge.Start);
        var target = EndpointStatus(edge.End);
        if (source is not (LinkStatus.Visible or LinkStatus.Offscreen))
            return source;
        if (target is not (LinkStatus.Visible or LinkStatus.Offscreen))
            return target;
        return source == LinkStatus.Offscreen || target == LinkStatus.Offscreen
            ? LinkStatus.Offscreen : LinkStatus.Overlap;
    }

    private LinkStatus EndpointStatus(EndpointKey key)
    {
        if (!endpoints.TryGetValue(key.Id, out var element))
        {
            if (Links.GetVirtualLayout(host) is ItemLinkLayout views && views.IsAmbiguous(key.Id))
                return LinkStatus.DuplicateId;
            return Boundary(key) == null ? LinkStatus.Unrealized : LinkStatus.Offscreen;
        }
        if (element == null)
            return LinkStatus.DuplicateId;
        if (!element.IsVisible || element.RenderSize.Width <= 0 || element.RenderSize.Height <= 0)
            return LinkStatus.Hidden;
        if (key.Port != null)
        {
            int matches = Links.GetPorts(element)?.Count(port => port.Id == key.Port) ?? 0;
            if (matches == 0)
                return LinkStatus.MissingPort;
            if (matches > 1)
                return LinkStatus.DuplicatePort;
        }
        return Resolve(key.Id) == null || key.Port != null && ports.Find(key) == null
            ? LinkStatus.Offscreen : LinkStatus.Visible;
    }

    internal BundleLinks Members(Link link)
    {
        EnsureFresh();
        var index = projection.OwnerOf(link);
        if (index < 0 || projection[index] == null)
            return Links.NoMembers;
        var result = new List<Link>();
        for (int i = 0; i < links.Count; i++)
            if (projection.Owner(i) == index)
                result.Add(links[i]);
        return result.AsReadOnly();
    }

    private void UpdatePorts(string id, UIElement element, in DrawingOptions settings)
    {
        if (Links.GetPorts(element) is { Count: > 0 } list)
            ports.Update(element, id, Resolve(id), list, ink ?? settings.Stroke, Viewport(element), paper, settings.Template);
    }

    private Pen? commonPen;
    private readonly record struct DrawingOptions(Brush Stroke, double Thickness, LinkShape Shape, double Curvature,
        Func<Link, LinkAppearance?>? Resolve, Experimental.RouteBuilder? Builder, bool ShowOffscreen, DataTemplate? Template);

    private DrawingOptions ReadDrawingOptions()
    {
        var stroke = Links.GetStroke(host);
        var thickness = Links.GetThickness(host);
        if (!stroke.IsFrozen)
            commonPen = null;
        else if (commonPen == null || commonPen.Brush != stroke || commonPen.Thickness != thickness)
        {
            commonPen = new Pen(stroke, thickness) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            commonPen.Freeze();
        }
        return new DrawingOptions(stroke, thickness, Links.GetShape(host), Links.GetCurvature(host),
            Links.GetStyleResolver(host), Experimental.Routing.GetBuilder(host), Links.GetShowOffscreenLinks(host),
            Links.GetPortTemplate(host));
    }

    private void RefreshLine(int i, in DrawingOptions settings)
    {
        if (Metrics is { } metrics)
            metrics.RouteVisits++;
        var stroke = settings.Stroke;
        var resolver = settings.Resolve;
        var link = links[i];
        var existing = lines.GetValueOrDefault(i);
        var appearance = resolver == null ? null : existing != null ? existing.Style(link, resolver) : resolver(link);
        var shape = appearance?.Shape ?? link.Shape ?? settings.Shape;
        var curvature = settings.Curvature;
        var thickness = settings.Thickness;
        LinkRoute? route = null;
        Trunk? trunk = null;
        var builder = settings.Builder;
        Experimental.RouteRequest? request = null;
        bool clipStart = false, clipEnd = false;
        if (projection[i] is { } edge)
        {
            var a = Resolve(edge.Start.Id);
            var b = Resolve(edge.End.Id);
            var from = edge.Start.Port != null ? ports.Find(edge.Start) : null;
            var to = edge.End.Port != null ? ports.Find(edge.End) : null;
            clipStart = a == null || (edge.Start.Port != null && from == null);
            clipEnd = b == null || (edge.End.Port != null && to == null);
            if (!clipStart && !clipEnd)
            {
                var start = from ?? Attachment.Automatic(a!.Value, b!.Value.Center);
                var end = to ?? Attachment.Automatic(b!.Value, a!.Value.Center);
                if (start.Position != end.Position && (from != null || to != null ||
                    Vector.Multiply(end.Position - start.Position, b!.Value.Center - a!.Value.Center) > 0))
                    Build(start, end, edge.Lane, edge.Start);
            }
            else if (clipStart != clipEnd && settings.ShowOffscreen &&
                     Boundary(clipStart ? edge.Start : edge.End) is { } boundary)
            {
                var start = clipStart ? boundary : from ?? Attachment.Automatic(a!.Value, boundary.Position);
                var end = clipEnd ? boundary : to ?? Attachment.Automatic(b!.Value, boundary.Position);
                if (start.Position != end.Position)
                    Build(start, end, edge.Lane);
            }
        }

        void Build(Attachment start, Attachment end, double lane, EndpointKey? source = null)
        {
            if (trunks != null && source is { } key)
                trunk = Split(key, ref start, end);
            route = LinkRoute.Create(start, end, shape, curvature, lane, host.RenderSize);
            if (builder != null)
                request = new Experimental.RouteRequest(start.Position, start.Outward, end.Position, end.Outward,
                    new Rect(host.RenderSize), Experimental.Routing.GetClearance(host), lane, PixelsPerDip());
        }

        if (route == null)
        {
            Release(i);
            return;
        }
        var line = existing;
        if (line == null)
        {
            line = Acquire();
            if (resolver != null)
                line.Remember(link, appearance);
            lines.Add(i, line);
            orderDirty = true;
        }
        line.Stem = trunk;
        if (builder != null && request is { } parameters)
            route = line.RouteWith(builder, link, parameters, route.Value);
        if (motion != null)
            route = motion.Update(line, link, route.Value, existing == null && animateNew);
        if (focusing)
            SetEmphasis(line, Emphasized(i));
        var ends = default(EndStyle);
        if (appearance != null && projection[i] is { } visible)
        {
            ends = new EndStyle(clipStart || trunk != null ? LinkMarker.None : appearance.StartMarker,
                clipEnd ? LinkMarker.None : appearance.EndMarker,
                Compatibility.IsFinite(appearance.MarkerSize) ? appearance.MarkerSize : 12,
                ports.Clearance(visible.Start), ports.Clearance(visible.End), appearance.Dashed);
        }
        var width = link.Thickness is double t && t > 0 && Compatibility.IsFinite(t) ? t : thickness;
        if (appearance is { Thickness: > 0 } && Compatibility.IsFinite(appearance.Thickness))
            width = appearance.Thickness;
        double dpi = appearance?.Label == null ? 1 : PixelsPerDip();
        var label = LabelStyle.For(appearance, i == previewIndex || IsSelected(i), dpi, paper, ink);
        int revision = line.DrawingRevision;
        if (i == previewIndex)
            line.Draw(route, ink ?? Links.GetSelectionStroke(host), width + 4, null, clipStart, clipEnd, paper, true, Metrics, ends, label);
        else if (IsSelected(i))
            line.Draw(route, ink ?? Links.GetSelectionStroke(host), width + 2, null, clipStart, clipEnd, paper, true, Metrics, ends, label);
        else
            line.Draw(route, ink ?? appearance?.Stroke ?? stroke, width,
                ink == null && appearance?.Stroke == null ? link.Color : null, clipStart, clipEnd, paper, false, Metrics, ends, label, commonPen);
        bridgesDirty |= revision != line.DrawingRevision;
    }

    private Attachment? Boundary(EndpointKey key)
    {
        if (!endpoints.TryGetValue(key.Id, out var element))
        {
            var virtualEnd = Links.GetVirtualLayout(host)?.Locate(key.Id, key.Port);
            if (virtualEnd is not { } end || !new Rect(host.RenderSize).Contains(end.Position))
                return null;
            return new Attachment(end.Position, end.Side switch
            {
                Dock.Top => new Vector(0, -1), Dock.Bottom => new Vector(0, 1),
                Dock.Left => new Vector(-1, 0), _ => new Vector(1, 0)
            });
        }

        if (element == null || MeasureAnchor(element, allowOutside: true) is not { } anchor)
            return null;
        var viewport = Viewport(element);
        if (viewport.IsEmpty || viewport.Width <= 0 || viewport.Height <= 0)
            return null;
        var raw = anchor.Center;
        var outward = default(Vector);
        if (key.Port != null)
        {
            Port? match = null;
            if (Links.GetPorts(element) is not { } list)
                return null;
            foreach (var port in list)
            {
                if (port.Id != key.Port)
                    continue;
                if (match != null)
                    return null;
                match = port;
            }
            if (match == null)
                return null;
            (raw, outward) = Attachment.OnSide(anchor, match.Side, match.Offset);
        }
        var position = new Point(Compatibility.Clamp(raw.X, viewport.Left, viewport.Right),
            Compatibility.Clamp(raw.Y, viewport.Top, viewport.Bottom));
        if (key.Port == null)
        {
            outward = position - raw;
            if (outward.LengthSquared == 0)
                return null;
            outward.Normalize();
        }
        return new Attachment(position, outward);
    }

    private Rect Viewport(UIElement endpoint)
    {
        var clip = new Rect(host.RenderSize);
        for (var v = VisualTreeHelper.GetParent(endpoint); v != null && v != host;
            v = VisualTreeHelper.GetParent(v))
            if (v is ScrollContentPresenter viewport)
                clip.Intersect(viewport.TransformToAncestor(host).TransformBounds(new Rect(viewport.RenderSize)));
        return clip;
    }

    internal void EnsureFresh()
    {
        if (positionsDirty || selectionDirty || moved.Count != 0 || toolsDirty || focusDirty || styleChanges.Count != 0)
            Refresh();
    }

    internal PortHit? PickPort(Point point, UIElement? onTop, double minimumRadius = 0)
    {
        EnsureFresh();
        return ports.Hit(point, onTop, minimumRadius: minimumRadius);
    }

    internal PortHit? NearestPort(Point point, UIElement owner)
    {
        EnsureFresh();
        return ports.Hit(point, owner, includeBody: true);
    }

    internal bool PortExists(string id, string? port)
    {
        EnsureFresh();
        if (endpoints.GetValueOrDefault(id) is not { } owner)
            return false;
        var list = Links.GetPorts(owner);
        if (list == null || list.Count == 0)
            return port == null;
        return port != null && list.Count(p => p.Id == port) == 1 && ports.Find(new(id, port)) != null;
    }

    internal LinkRoute? RouteAt(int index) => lines.GetValueOrDefault(index)?.Route;

    internal StreamGeometry? PathFor(Link link)
    {
        EnsureFresh();
        return lines.GetValueOrDefault(projection.OwnerOf(link))?.Centerline;
    }
    internal LinkRoute? PreviewRoute => guide.Route;

    internal Link? HitLink(Point point, bool useBounds = true)
    {
        EnsureFresh();
        if (HitTrunk(point) is { } stem)
            return stem.Owners.Contains(highlighted) ? Links.GetSelectedLink(host) : links[stem.Owners[0]];
        int best = -1;
        double? distance = null;
        for (int slot = paintOrder.Count - 1; slot >= 0; slot--)
        {
            int i = paintOrder[slot];
            if (!lines[i].Contains(point, useBounds, Metrics))
                continue;
            if (best < 0)
            {
                best = i;
                continue;
            }

            // Only overlapping hit areas need a distance check. Keep the top stroke on ties.
            distance ??= lines[best].Distance(point, probe);
            if (distance <= .05)
                break;
            var candidate = lines[i].Distance(point, probe);
            if (candidate + .05 < distance)
            {
                best = i;
                distance = candidate;
            }
        }
        if (best < 0)
            return null;
        if (best == highlighted)
            return Links.GetSelectedLink(host);
        if (additional.Contains(best))
            foreach (var link in Links.GetSelectedLinks(host))
                if (projection.OwnerOf(link) == best)
                    return link;
        return links[best];
    }

    private void Index(DependencyObject parent)
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); ++i)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is not Visual || child is AdornerLayer ||
                child is FrameworkElement nested && Links.GetConnections(nested) != null)
                continue;

            if (child is UIElement element && Links.GetId(element) is { Length: > 0 } id)
            {
                // A duplicate ID has no unambiguous endpoint.
                if (!endpoints.TryAdd(id, element) ||
                    Links.GetVirtualLayout(host) is ItemLinkLayout views && views.IsAmbiguous(id))
                    endpoints[id] = null;
            }

            Index(child);
        }
    }

    private Anchor? Resolve(string id)
    {
        if (Compatibility.IsBlank(id))
            return null;
        if (bounds.TryGetValue(id, out var value))
            return value;
        var element = endpoints.GetValueOrDefault(id);
        scanOnLayout |= element == null && Links.GetVirtualLayout(host) == null;
        return bounds[id] = element != null ? MeasureAnchor(element) : null;
    }

    private Anchor? MeasureAnchor(UIElement element, bool allowOutside = false)
    {
        if (!element.IsVisible || element.RenderSize.IsEmpty || !AdornedElement.IsAncestorOf(element))
            return null;

        var size = element.RenderSize;
        var toHost = element.TransformToAncestor(AdornedElement);
        var zero = toHost.Transform(new Point());
        var anchor = new Anchor(zero, toHost.Transform(new Point(size.Width, 0)) - zero,
            toHost.Transform(new Point(0, size.Height)) - zero);

        var center = new Point(size.Width / 2, size.Height / 2);
        for (Visual? visual = element; visual != null && visual != AdornedElement;
            visual = VisualTreeHelper.GetParent(visual) as Visual)
        {
            // Animated RenderTransforms can move a control without a layout pass.
            var transform = VisualTreeHelper.GetTransform(visual);
            if (transform is { IsFrozen: false })
            {
                if (!observers.TryGetValue(transform, out var watch))
                {
                    observers.Add(transform, watch = new TransformWatch(this));
                    transform.Changed += watch.Changed;
                }
                if (Links.GetId(element) is { } id)
                    watch.Ids.Add(id);
            }

            if (!allowOutside && visual is ScrollContentPresenter viewport &&
                !new Rect(viewport.RenderSize).Contains(element.TranslatePoint(center, viewport)))
                return null;
        }

        return anchor.IsValid && (allowOutside || new Rect(AdornedElement.RenderSize).Contains(anchor.Center)) ? anchor : null;
    }

    // A Freezable may report the changed child of a TransformGroup as sender.
    // Associate the subscription with its visual transform instead.
    private sealed class TransformWatch(LinkAdorner owner)
    {
        internal HashSet<string> Ids { get; } = new(StringComparer.Ordinal);

        internal void Changed(object? sender, EventArgs e)
        {
            // A recycled endpoint has no transform subscription of its own.
            if (Links.GetShowOffscreenLinks(owner.host) && Links.GetVirtualLayout(owner.host) is ItemLinkLayout layout)
            {
                layout.InvalidateBounds();
                owner.RequestRefresh();
                return;
            }
            foreach (var id in Ids)
                owner.moved.Add(id);
            owner.Schedule();
        }
    }

    private void StopObserving()
    {
        foreach (var (transform, watch) in observers)
            if (!transform.IsFrozen)
                transform.Changed -= watch.Changed;
        observers.Clear();
    }

    public void Dispose()
    {
        retired = true;
        StopMotion();
        ports.Clear();
        StopBridges();
        if (pending)
            CompositionTarget.Rendering -= OnFrame;
        StopObserving();
    }

    private sealed partial class Line
    {
        internal DrawingVisual Visual { get; } = new();
        private LinkRoute? previous;
        internal LinkRoute? Route => previous;
        private Brush? stroke;
        private Brush? contrast;
        private bool dashed;
        private EndStyle ends;
        private MeasuredPath? measured;
        private DecoratedStroke? decorated;
        private Color? color;
        private Pen? pen;
        private StreamGeometry? path;
        internal StreamGeometry? Centerline => path;
        private Rect hitBounds;
        private Pen? hitPen;
        private bool startMarker;
        private bool endMarker;
        internal bool HasContinuation => startMarker || endMarker;
        internal double HandleInset(bool start)
        {
            if ((start ? decorated?.Start : decorated?.End) == null)
                return 22;
            return Math.Max(22, (start ? ends.StartRadius : ends.EndRadius) + ends.Size + 13);
        }
        internal bool IsStartMarker => startMarker;
        internal bool MarkerHit(Point point) => HasContinuation && previous is { } route &&
            (point - (startMarker ? route.Start : route.End)).LengthSquared <= 64;

        internal bool CanReuse(Pen? shared) =>
            shared != null && pen == shared && record == null && routed == null && Stem == null &&
            Label == null && !HasContinuation && Visual.Opacity == 1 && Visual.Clip == null;

        internal void Clear()
        {
            using var empty = Visual.RenderOpen();
            InvalidateStyle();
            MotionOwner = null;
            emphasis = fade = 1;
            if (Visual.Opacity != 1)
                Visual.Opacity = 1;
            Stem = null;
            previous = null;
            path = null;
            measured = null;
            decorated = null;
            ends = default;
            caption = null;
            Label = null;
            labelStyle = default;
            stroke = contrast = null;
            color = null;
            pen = hitPen = null;
            hitBounds = Rect.Empty;
            startMarker = endMarker = false;
        }

        private static readonly Pen DefaultHitPen = CreateHitPen();

        private static Pen CreateHitPen()
        {
            var pen = new Pen(Brushes.Black, 10);
            pen.Freeze();
            return pen;
        }

        internal bool Contains(Point point, bool useBounds, RefreshMetrics? metrics)
        {
            if (metrics != null)
                metrics.PickVisits++;
            if (path == null || useBounds && !hitBounds.Contains(point))
                return false;
            if (metrics != null)
                metrics.StrokeTests++;
            hitPen ??= pen!.Thickness <= 4 ? DefaultHitPen : new Pen(Brushes.Black, pen.Thickness + 6);
            return MarkerContains(point) || (decorated?.Stroke ?? path).StrokeContains(hitPen, point);
        }

        private bool MarkerContains(Point point) =>
            decorated is { } art && (art.Start?.FillContains(point) == true || art.End?.FillContains(point) == true);

        internal double Distance(Point point, Pen probe)
        {
            if (MarkerContains(point))
                return 0;
            // Find the narrowest stroke containing the point on the rendered geometry.
            double low = 0, high = hitPen!.Thickness;
            for (int i = 0; i < 10 && high - low > .05; i++)
            {
                probe.Thickness = low + (high - low) / 2;
                if ((decorated?.Stroke ?? path!).StrokeContains(probe, point, .025, ToleranceType.Absolute))
                    high = probe.Thickness;
                else
                    low = probe.Thickness;
            }
            return high / 2;
        }

        internal void Draw(LinkRoute? value, Brush brush, double thickness, Color? tint,
            bool clipStart = false, bool clipEnd = false, Brush? paper = null, bool active = false,
            RefreshMetrics? metrics = null, EndStyle decorations = default, LabelStyle label = default, Pen? shared = null)
        {
            bool patterned = paper == null ? decorations.Dashed : active;
            bool restyle = pen == null || stroke != brush || color != tint || pen.Thickness != thickness ||
                paper != contrast || dashed != patterned || ends != decorations;
            if (value == previous && (value == null || !restyle && startMarker == clipStart &&
                endMarker == clipEnd && labelStyle == label))
                return;

            if (label.Text != labelStyle.Text || label.Width != labelStyle.Width ||
                label.Dpi != labelStyle.Dpi || label.Foreground != labelStyle.Foreground)
                caption = null;
            labelStyle = label;
            if (metrics != null)
                metrics.RouteDraws++;
            startMarker = clipStart;
            endMarker = clipEnd;
            if (ends != decorations)
                decorated = null;
            ends = decorations;
            if (restyle && value != null)
            {
                contrast = paper;
                dashed = patterned;
                stroke = brush;
                color = tint;
                if (!dashed && !ends.HasSymbols && tint == null && shared?.Brush == brush && shared.Thickness == thickness)
                    pen = shared;
                else
                {
                    pen = new Pen(tint.HasValue ? new SolidColorBrush(tint.Value) : brush, thickness)
                    {
                        StartLineCap = ends.Start == LinkMarker.None ? PenLineCap.Round : PenLineCap.Flat,
                        EndLineCap = ends.End == LinkMarker.None ? PenLineCap.Round : PenLineCap.Flat
                    };
                    if (dashed)
                        pen.DashStyle = DashStyles.Dash;
                    if (tint.HasValue || brush.IsFrozen)
                        pen.Freeze();
                }
                hitPen = null;
            }
            Paint(value);
        }

        internal void Paint(LinkRoute? value)
        {
            DrawingRevision++;
            if (value != previous)
            {
                path = value?.Geometry();
                measured = null;
                decorated = null;
            }
            previous = value;
            using var drawing = Visual.RenderOpen();
            if (path == null || pen == null)
                return;
            if (ends.HasSymbols && decorated == null)
                decorated = DecoratedStroke.Create(path, measured ??= new MeasuredPath(value!.Value), ends);
            var visible = decorated?.Stroke ?? path;
            hitBounds = Rect.Inflate(visible.Bounds, pen.Thickness / 2 + 5, pen.Thickness / 2 + 5);
            if (contrast != null)
                drawing.DrawGeometry(null, new Pen(contrast, pen.Thickness + 3), visible);
            drawing.DrawGeometry(null, pen, visible);
            if (decorated is { } art)
            {
                if (art.Start != null)
                {
                    hitBounds.Union(art.Start.Bounds);
                    drawing.DrawGeometry(pen!.Brush, null, art.Start);
                }
                if (art.End != null)
                {
                    hitBounds.Union(art.End.Bounds);
                    drawing.DrawGeometry(pen!.Brush, null, art.End);
                }
            }
            if (value is { } route && (startMarker || endMarker))
                drawing.DrawEllipse(contrast ?? Brushes.White, pen, startMarker ? route.Start : route.End, 4, 4);
            if (labelStyle.Text != null || Label != null)
                DrawCaption(drawing, value!.Value, labelStyle);
        }
    }
}
