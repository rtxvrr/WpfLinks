// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace WpfLinks;

internal sealed class LinkSession : IDisposable
{
    private readonly FrameworkElement host;
    private readonly ObservableCollection<Link> links;
    private ObservableCollection<LinkParent>? parents;
    private readonly AdornerLayer layer;
    private readonly LinkAdorner overlay;
    private readonly Window? window;
    private readonly UIElement inputRoot;
    private UIElement? source;
    private string? sourceId;
    private string? sourcePort;
    private MouseButton dragButton;
    private bool disposed;

    internal LinkSession(FrameworkElement host, ObservableCollection<Link> links, AdornerLayer layer)
    {
        this.host = host;
        this.links = links;
        this.layer = layer;
        window = Window.GetWindow(host);
        inputRoot = PresentationSource.FromVisual(host)?.RootVisual as UIElement ?? host;
        overlay = new LinkAdorner(host, links);
        layer.Add(overlay);
        inputRoot.PreviewMouseDown += Start;
        host.PreviewKeyDown += HostKeyDown;
        host.LayoutUpdated += LayoutUpdated;
        host.AddHandler(TreeViewItem.ExpandedEvent, new RoutedEventHandler(GroupChanged), true);
        host.AddHandler(TreeViewItem.CollapsedEvent, new RoutedEventHandler(GroupChanged), true);
        host.AddHandler(Expander.ExpandedEvent, new RoutedEventHandler(GroupChanged), true);
        host.AddHandler(Expander.CollapsedEvent, new RoutedEventHandler(GroupChanged), true);
        links.CollectionChanged += CollectionChanged;
        SetParents(Links.GetParents(host));
        CheckSelection();
        QueueRefresh();
    }

    internal void SetParents(ObservableCollection<LinkParent>? value)
    {
        if (parents != null)
            parents.CollectionChanged -= ParentsChanged;
        parents = value;
        if (parents != null)
            parents.CollectionChanged += ParentsChanged;
        if (!disposed)
            overlay.SetParents(parents);
    }

    private void ParentsChanged(object? sender, NotifyCollectionChangedEventArgs args) =>
        overlay.SetParents(parents);

    internal void QueueRefresh()
    {
        if (!disposed)
            overlay.RequestRefresh(reindex: true);
    }

    internal void RefreshStyle() => overlay.RequestRefresh();

    internal IReadOnlyList<Link> Members(Link link) => overlay.Members(link);

    private void GroupChanged(object sender, RoutedEventArgs args) => QueueRefresh();

    private void LayoutUpdated(object? sender, EventArgs e)
    {
        if (!disposed)
            overlay.LayoutChanged();
    }

    private void CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        QueueRefresh();
        if (e.Action != NotifyCollectionChangedAction.Add)
            CheckSelection();
    }

    private void CheckSelection()
    {
        if (Links.GetSelectedLink(host) is { } selected
            && !links.Any(link => ReferenceEquals(link, selected)))
            host.SetCurrentValue(Links.SelectedLinkProperty, null);
    }

    private void HostKeyDown(object sender, KeyEventArgs e)
    {
        if (source != null || !host.IsKeyboardFocused || Keyboard.Modifiers != ModifierKeys.None
            || !Links.GetIsSelectionEnabled(host) || Links.GetSelectedLink(host) == null)
            return;
        if (e.Key == Key.Delete)
            e.Handled = Links.DeleteSelected(host);
        else if (e.Key == Key.Escape)
        {
            host.SetCurrentValue(Links.SelectedLinkProperty, null);
            e.Handled = true;
        }
    }

    private void Start(object sender, MouseButtonEventArgs e)
    {
        if (Mouse.Captured != null || !host.IsVisible || !host.IsEnabled || !host.IsHitTestVisible)
            return;
        var point = e.GetPosition(host);
        if (!new Rect(host.RenderSize).Contains(point))
            return;
        if (Links.MatchesGesture(host, e.ChangedButton, Keyboard.Modifiers, Keyboard.IsKeyDown)
            && Pick(point) is { } endpoint && Begin(endpoint.Owner, point, endpoint.PortId))
        {
            e.Handled = true;
            return;
        }
        if (e.ChangedButton == MouseButton.Left && Keyboard.Modifiers == ModifierKeys.None && SelectAt(point))
        {
            if (host.Focusable)
                host.Focus();
            e.Handled = true;
        }
    }

    internal Link? HitLink(Point point)
    {
        if (!new Rect(host.RenderSize).Contains(point) || Hit(point) != null || !IsGap(point)
            || overlay.PickPort(point, null) != null)
            return null;
        return overlay.HitLink(point);
    }

    internal bool SelectAt(Point point)
    {
        if (!Links.GetIsSelectionEnabled(host))
            return false;
        var link = HitLink(point);
        if (link != null || (new Rect(host.RenderSize).Contains(point) && Hit(point) == null && IsGap(point)))
            host.SetCurrentValue(Links.SelectedLinkProperty, link);
        return link != null;
    }

    internal PortHit? Pick(Point point)
    {
        if (!host.IsVisible || !host.IsEnabled || !host.IsHitTestVisible ||
            !new Rect(host.RenderSize).Contains(point))
            return null;
        var top = Hit(point);
        if (top == null && !IsGap(point))
            return null;
        if (overlay.PickPort(point, top) is { } port)
            return port;
        return top != null && Links.GetPorts(top) is not { Count: > 0 } ? new PortHit(top, null) : null;
    }

    // Clicks in transparent panel gaps can be routed to an ancestor outside the host.
    private bool IsGap(Point point)
    {
        var hit = inputRoot.InputHitTest(host.TranslatePoint(point, inputRoot));
        if (hit is not UIElement visual)
            return hit == null;
        if (visual == host || visual.IsAncestorOf(host))
            return true;
        if (!host.IsAncestorOf(visual))
            return false;
        for (DependencyObject? v = visual; v != host && v != null; v = VisualTreeHelper.GetParent(v))
            if (v is FrameworkElement nested && Links.GetConnections(nested) != null ||
                v is Control and not ScrollViewer && v.GetType() != typeof(ItemsControl))
                return false;
        return true;
    }

    internal bool Begin(UIElement element, Point point, string? port = null)
    {
        if (disposed || source != null || Links.GetId(element) is not { } id || !host.CaptureMouse())
            return false;

        // GotMouseCapture can replace the binding, dispose this session or transfer capture.
        if (disposed || !host.IsMouseCaptured)
        {
            if (host.IsMouseCaptured)
                host.ReleaseMouseCapture();
            return false;
        }

        source = element;
        sourceId = id;
        sourcePort = port;
        dragButton = Links.GetDragButton(host);
        host.LostMouseCapture += LostCapture;
        host.PreviewMouseMove += Move;
        host.PreviewMouseUp += Finish;
        InputManager.Current.PreProcessInput += CheckEscape;
        if (window != null)
            window.Deactivated += Cancel;
        overlay.Preview(element, point, port);
        return true;
    }

    private void Move(object sender, MouseEventArgs e)
    {
        var state = dragButton switch
        {
            MouseButton.Right => e.RightButton,
            MouseButton.Middle => e.MiddleButton,
            MouseButton.XButton1 => e.XButton1,
            MouseButton.XButton2 => e.XButton2,
            _ => e.LeftButton
        };
        if (state != MouseButtonState.Pressed)
            Cancel();
        else
            overlay.Preview(source, e.GetPosition(host), sourcePort);
        e.Handled = true;
    }

    private void Finish(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != dragButton)
            return;

        e.Handled = true;
        var endpoint = Pick(e.GetPosition(host));
        Complete(endpoint?.Owner, endpoint?.PortId);
    }

    internal void Complete(UIElement? target, string? targetPort = null)
    {
        var origin = source;
        var from = sourceId;
        var fromPort = sourcePort;
        Cancel();
        if (origin == null || target == null || disposed || !origin.IsVisible || !origin.IsEnabled
            || !origin.IsHitTestVisible || !target.IsHitTestVisible || !host.IsAncestorOf(target)
            || !target.IsVisible || !target.IsEnabled || from == null || !host.IsAncestorOf(origin)
            || Links.GetId(origin) != from || Links.GetId(target) is not { } to
            || !overlay.IsUniquePair(origin, from, target, to)
            || !overlay.PortExists(from, fromPort) || !overlay.PortExists(to, targetPort))
            return;

        var proposal = new Link(from, to) { SourcePort = fromPort, TargetPort = targetPort };
        if (Links.GetConnectionFilter(host)?.Invoke(proposal) != false && !disposed)
            Connect(links, from, to, fromPort, targetPort);
    }

    internal static void Connect(ObservableCollection<Link> links, string from, string to,
        string? fromPort = null, string? toPort = null)
    {
        if (string.IsNullOrWhiteSpace(from) || string.IsNullOrWhiteSpace(to) || from == to)
            return;

        foreach (var link in links)
            if ((link.Source == from && link.Target == to && link.SourcePort == fromPort && link.TargetPort == toPort)
                || (link.Source == to && link.Target == from && link.SourcePort == toPort && link.TargetPort == fromPort))
                return;
        links.Add(new Link(from, to) { SourcePort = fromPort, TargetPort = toPort });
    }

    // Mouse capture redirects OriginalSource. Ask the root which control is actually on top.
    internal UIElement? Hit(Point point)
    {
        var root = PresentationSource.FromVisual(host)?.RootVisual as UIElement ?? host;
        if (!new Rect(host.RenderSize).Contains(point))
            return null;

        var hit = root.InputHitTest(host.TranslatePoint(point, root)) as DependencyObject;
        UIElement? endpoint = null;
        while (hit != null && hit != host)
        {
            if (hit is FrameworkElement nested && Links.GetConnections(nested) != null)
                return null;
            if (endpoint == null && hit is UIElement element && element.IsEnabled
                && !string.IsNullOrWhiteSpace(Links.GetId(element)))
                endpoint = element;

            hit = hit switch
            {
                Visual or Visual3D => VisualTreeHelper.GetParent(hit),
                ContentElement content => ContentOperations.GetParent(content)
                    ?? (content as FrameworkContentElement)?.Parent,
                _ => null
            };
        }
        return hit == host ? endpoint : null;
    }

    private void CheckEscape(object sender, PreProcessInputEventArgs e)
    {
        if (e.StagingItem.Input is KeyEventArgs { Key: Key.Escape } key &&
            key.RoutedEvent == Keyboard.PreviewKeyDownEvent)
        {
            key.Handled = true;
            Cancel();
        }
    }

    private void LostCapture(object sender, MouseEventArgs e) => Cancel();
    private void Cancel(object? sender, EventArgs e) => Cancel();

    internal void Cancel()
    {
        if (source == null)
            return;

        source = null;
        sourceId = null;
        sourcePort = null;
        host.LostMouseCapture -= LostCapture;
        host.PreviewMouseMove -= Move;
        host.PreviewMouseUp -= Finish;
        InputManager.Current.PreProcessInput -= CheckEscape;
        if (window != null)
            window.Deactivated -= Cancel;
        overlay.Preview(null, default);
        QueueRefresh();
        if (host.IsMouseCaptured)
            host.ReleaseMouseCapture();
    }

    public void Dispose()
    {
        if (disposed)
            return;
        disposed = true;
        Cancel();
        inputRoot.PreviewMouseDown -= Start;
        host.PreviewKeyDown -= HostKeyDown;
        host.LayoutUpdated -= LayoutUpdated;
        host.RemoveHandler(TreeViewItem.ExpandedEvent, new RoutedEventHandler(GroupChanged));
        host.RemoveHandler(TreeViewItem.CollapsedEvent, new RoutedEventHandler(GroupChanged));
        host.RemoveHandler(Expander.ExpandedEvent, new RoutedEventHandler(GroupChanged));
        host.RemoveHandler(Expander.CollapsedEvent, new RoutedEventHandler(GroupChanged));
        links.CollectionChanged -= CollectionChanged;
        SetParents(null);
        overlay.Dispose();
        layer.Remove(overlay);
    }
}
