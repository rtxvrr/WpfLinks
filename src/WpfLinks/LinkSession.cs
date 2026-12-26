// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace WpfLinks;

internal sealed class LinkSession : IDisposable
{
    private readonly FrameworkElement host;
    private readonly ObservableCollection<Link> links;
    private readonly AdornerLayer layer;
    private readonly LinkAdorner overlay;
    private readonly Window? window;
    private UIElement? source;
    private string? sourceId;
    private MouseButton dragButton;
    private bool disposed;

    internal LinkSession(FrameworkElement host, ObservableCollection<Link> links, AdornerLayer layer)
    {
        this.host = host;
        this.links = links;
        this.layer = layer;
        window = Window.GetWindow(host);
        overlay = new LinkAdorner(host, links);
        layer.Add(overlay);
        host.PreviewMouseDown += Start;
        host.LayoutUpdated += LayoutUpdated;
        links.CollectionChanged += CollectionChanged;
        QueueRefresh();
    }

    internal void QueueRefresh()
    {
        if (!disposed)
            overlay.RequestRefresh(reindex: true);
    }

    internal void RefreshStyle() => overlay.RequestRefresh();

    private void LayoutUpdated(object? sender, EventArgs e)
    {
        if (!disposed && (links.Count > 0 || source != null))
            overlay.LayoutChanged();
    }

    private void CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) => QueueRefresh();

    private void Start(object sender, MouseButtonEventArgs e)
    {
        if (Mouse.Captured != null ||
            !Links.MatchesGesture(host, e.ChangedButton, Keyboard.Modifiers, Keyboard.IsKeyDown))
            return;

        var hit = Hit(e.GetPosition(host));
        if (hit != null && Begin(hit, e.GetPosition(host)))
            e.Handled = true;
    }

    internal bool Begin(UIElement element, Point point)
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
        dragButton = Links.GetDragButton(host);
        host.LostMouseCapture += LostCapture;
        host.PreviewMouseMove += Move;
        host.PreviewMouseUp += Finish;
        InputManager.Current.PreProcessInput += CheckEscape;
        if (window != null)
            window.Deactivated += Cancel;
        overlay.Preview(element, point);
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
            overlay.Preview(source, e.GetPosition(host));
        e.Handled = true;
    }

    private void Finish(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != dragButton)
            return;

        e.Handled = true;
        Complete(Hit(e.GetPosition(host)));
    }

    internal void Complete(UIElement? target)
    {
        var origin = source;
        var from = sourceId;
        Cancel();
        if (origin != null && target != null && !disposed && origin.IsVisible && origin.IsEnabled && from != null
            && host.IsAncestorOf(origin) && Links.GetId(origin) == from && Links.GetId(target) is { } to
            && overlay.IsUniquePair(origin, from, target, to))
            Connect(links, from, to);
    }

    internal static void Connect(ObservableCollection<Link> links, string from, string to)
    {
        if (string.IsNullOrWhiteSpace(from) || string.IsNullOrWhiteSpace(to) || from == to)
            return;

        foreach (var link in links)
            if ((link.Source == from && link.Target == to) || (link.Source == to && link.Target == from))
                return;
        links.Add(new Link(from, to));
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
        host.PreviewMouseDown -= Start;
        host.LayoutUpdated -= LayoutUpdated;
        links.CollectionChanged -= CollectionChanged;
        overlay.Dispose();
        layer.Remove(overlay);
    }
}
