// SPDX-License-Identifier: MPL-2.0
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Threading;

namespace WpfLinks;

internal sealed class DragAssist
{
    private const double ScrollDelay = 180;
    private readonly FrameworkElement host;
    private readonly Func<Point, UIElement?> hit;
    private readonly Action<Point> refresh;
    private readonly DispatcherTimer? timer;
    private readonly Stopwatch clock = new();
    private readonly List<Group> opened = new();
    private Point point;
    private bool moved, paused, stopped, pendingRefresh, observingGroups;
    private Edge edge;
    private double edgeTime, remainder;
    private Group? hover;
    private double hoverTime;

    internal DragAssist(FrameworkElement host, Func<Point, UIElement?> hit, Action<Point> refresh)
        : this(host, hit, refresh, true) { }

    internal DragAssist(FrameworkElement host, Func<Point, UIElement?> hit, Action<Point> refresh, bool useTimer)
    {
        this.host = host;
        this.hit = hit;
        this.refresh = refresh;
        if (useTimer)
            timer = new DispatcherTimer(DispatcherPriority.Input, host.Dispatcher)
            {
                Interval = TimeSpan.FromMilliseconds(40)
            };
    }

    internal void Move(Point position)
    {
        if (paused)
            return;
        moved = true;
        point = position;
        FindTargets(clock.Elapsed.TotalMilliseconds);
        if (paused || timer == null || timer.IsEnabled || (hover == null && edge.Viewer == null))
            return;
        clock.Reset();
        clock.Start();
        timer.Tick += OnTick;
        timer.Start();
    }

    private void OnTick(object? sender, EventArgs args)
    {
        var elapsed = clock.Elapsed;
        clock.Reset();
        clock.Start();
        Tick(elapsed);
        if (!pendingRefresh && hover == null && edge.Viewer == null)
            StopTimer();
    }

    internal void Tick(TimeSpan elapsed)
    {
        if (paused || !moved)
            return;
        // ScrollViewer applies its offset during layout. Recheck the recycled row on the next tick.
        bool update = pendingRefresh;
        pendingRefresh = false;
        var previous = edge;
        var previousHover = hover;
        FindTargets(0);
        if (paused)
            return;
        double ms = Math.Max(0, elapsed.TotalMilliseconds);
        if (hover != null && ReferenceEquals(previousHover, hover))
        {
            hoverTime += ms;
            if (hoverTime >= Links.GetHoverDelay(host).TotalMilliseconds)
            {
                var group = hover;
                hover = null;
                Links.SetHoverGroup(host, null);
                if (paused)
                    return;
                if (group.Owner != null && !observingGroups)
                {
                    host.AddHandler(Expander.CollapsedEvent, new RoutedEventHandler(GroupCollapsed), true);
                    host.AddHandler(TreeViewItem.CollapsedEvent, new RoutedEventHandler(GroupCollapsed), true);
                    observingGroups = true;
                }
                opened.Add(group);
                group.Set(true);
                if (paused)
                    return;
                Links.Refresh(host);
                update = pendingRefresh = true;
            }
        }
        if (edge.Viewer != null && previous.SameDirection(edge))
        {
            double old = edgeTime;
            edgeTime += ms;
            double active = Math.Min(100, edgeTime - Math.Max(old, ScrollDelay));
            if (active > 0 && edge.Scroll(active, ref remainder))
                update = pendingRefresh = true;
        }
        if (update && !paused)
            refresh(point);
    }

    private void GroupCollapsed(object sender, RoutedEventArgs args)
    {
        // A later manual reopening belongs to the user, even if both changes occur between ticks.
        opened.RemoveAll(group => group.Owner == args.OriginalSource);
    }

    private void FindTargets(double elapsedBeforeMove)
    {
        var next = Links.GetAutoScroll(host) ? FindEdge() : default;
        if (!edge.SameDirection(next))
        {
            edgeTime = -elapsedBeforeMove;
            remainder = 0;
        }
        edge = next;

        for (int i = opened.Count - 1; i >= 0; i--)
            if (opened[i].Read() != true)
                opened.RemoveAt(i);
        var candidate = Links.GetExpandOnHover(host) ? FindGroup() : null;
        if (paused || (candidate?.Id == hover?.Id && candidate?.Owner == hover?.Owner))
            return;
        hover = candidate;
        hoverTime = -elapsedBeforeMove;
        Links.SetHoverGroup(host, hover?.Id);
    }

    private Group? FindGroup()
    {
        if (!new Rect(host.RenderSize).Contains(point) ||
            hit(point) is not { IsEnabled: true, IsVisible: true, IsHitTestVisible: true } owner ||
            Links.GetId(owner) is not { } id || Compatibility.IsBlank(id))
            return null;
        if (Links.GetGroupExpanded(host) is { } read && Links.GetGroupExpansionChanged(host) is { } write)
        {
            if (read(id) != false)
                return null;
            return hover?.Id == id && hover.Owner == null ? hover :
                new Group(id, null, () => read(id), value => write(id, value));
        }

        var property = owner switch
        {
            Expander => Expander.IsExpandedProperty,
            TreeViewItem => TreeViewItem.IsExpandedProperty,
            _ => null
        };
        if (property == null || (bool)owner.GetValue(property))
            return null;
        if (hover?.Id == id && hover.Owner == owner)
            return hover;
#if NET35
        // CLR 2 WPF has no SetCurrentValue. Leave existing bindings to the model callbacks.
        if (BindingOperations.IsDataBound(owner, property))
            return null;
#endif
        return new Group(id, owner, () => (bool)owner.GetValue(property), value =>
        {
            if (Links.GetId(owner) != id)
                return;
#if NET35
            if (!BindingOperations.IsDataBound(owner, property))
                owner.SetValue(property, value);
#else
            owner.SetCurrentValue(property, value);
#endif
        });
    }

    private sealed class Group(string id, UIElement? owner, Func<bool?> read, Action<bool> set)
    {
        internal string Id => id;
        internal UIElement? Owner => owner;
        internal bool? Read() => read();
        internal void Set(bool value) => set(value);
    }

    private Edge FindEdge()
    {
        if (!new Rect(host.RenderSize).Contains(point))
            return default;
        var root = PresentationSource.FromVisual(host)?.RootVisual as UIElement ?? host;
        var item = root.InputHitTest(host.TranslatePoint(point, root)) as DependencyObject;
        Edge found = default;
        ScrollContentPresenter? viewport = null;
        while (item != null && item != host)
        {
            if (item is FrameworkElement nested && Links.GetConnections(nested) != null)
                return default;
            if (item is ScrollContentPresenter presenter)
                viewport = presenter;
            if (item is ScrollViewer viewer && viewport != null)
            {
                if (found.Viewer == null && viewer.IsEnabled && viewer.IsVisible)
                    found = Edge.At(viewer, viewport, host.TranslatePoint(point, viewport));
                viewport = null;
            }
            item = item switch
            {
                Visual or System.Windows.Media.Media3D.Visual3D => VisualTreeHelper.GetParent(item),
                ContentElement content => ContentOperations.GetParent(content)
                    ?? (content as FrameworkContentElement)?.Parent,
                _ => null
            };
        }
        return item == host ? found : default;
    }

    private readonly struct Edge(ScrollViewer viewer, bool horizontal, double velocity, double ratio)
    {
        internal ScrollViewer? Viewer => viewer;

        internal bool SameDirection(Edge other) =>
            Viewer == other.Viewer && horizontal == other.IsHorizontal && Math.Sign(velocity) == other.Direction;

        private bool IsHorizontal => horizontal;
        private int Direction => Math.Sign(velocity);

        internal static Edge At(ScrollViewer viewer, ScrollContentPresenter viewport, Point point)
        {
            var size = viewport.RenderSize;
            if (!new Rect(size).Contains(point) || size.Width <= 0 || size.Height <= 0)
                return default;
            double x = Speed(point.X, size.Width, viewer.HorizontalOffset, viewer.ScrollableWidth);
            double y = Speed(point.Y, size.Height, viewer.VerticalOffset, viewer.ScrollableHeight);
            if (x == 0 && y == 0)
                return default;
            bool horizontal = Math.Abs(x) > Math.Abs(y);
            double units = horizontal ? viewer.ViewportWidth / size.Width : viewer.ViewportHeight / size.Height;
            return new Edge(viewer, horizontal, horizontal ? x : y, units);
        }

        private static double Speed(double position, double size, double offset, double limit)
        {
            double band = Math.Min(32, size / 3);
            double distance = Math.Min(position, size - position);
            if (distance >= band)
                return 0;
            bool towardStart = position < size / 2;
            if (towardStart ? offset <= 0 : offset >= limit)
                return 0;
            double speed = 120 + 720 * (1 - distance / band);
            return towardStart ? -speed : speed;
        }

        internal bool Scroll(double ms, ref double remainder)
        {
            double step = velocity * ms / 1000 * ratio + remainder;
            // A logical viewport may count rows. Carry fractional steps until a row is due.
            double amount = viewer.CanContentScroll ? Math.Truncate(step) : step;
            remainder = step - amount;
            if (amount == 0)
                return false;
            if (horizontal)
                viewer.ScrollToHorizontalOffset(Compatibility.Clamp(viewer.HorizontalOffset + amount, 0, viewer.ScrollableWidth));
            else
                viewer.ScrollToVerticalOffset(Compatibility.Clamp(viewer.VerticalOffset + amount, 0, viewer.ScrollableHeight));
            return true;
        }
    }

    private void StopTimer()
    {
        if (timer != null)
        {
            timer.Stop();
            timer.Tick -= OnTick;
        }
        clock.Reset();
    }

    internal void Pause()
    {
        if (paused)
            return;
        paused = true;
        StopTimer();
        if (observingGroups)
        {
            host.RemoveHandler(Expander.CollapsedEvent, new RoutedEventHandler(GroupCollapsed));
            host.RemoveHandler(TreeViewItem.CollapsedEvent, new RoutedEventHandler(GroupCollapsed));
            observingGroups = false;
        }
        edge = default;
        hover = null;
        Links.SetHoverGroup(host, null);
    }

    internal void Stop(bool committed)
    {
        if (stopped)
            return;
        stopped = true;
        Pause();
        if (!committed)
        {
            for (int i = opened.Count - 1; i >= 0; i--)
                if (opened[i].Read() == true)
                    opened[i].Set(false);
            if (opened.Count != 0)
                Links.Refresh(host);
        }
        opened.Clear();
    }
}
