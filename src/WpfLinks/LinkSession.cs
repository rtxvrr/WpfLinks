// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace WpfLinks;

internal sealed partial class LinkSession : IDisposable
{
    private readonly FrameworkElement host;
    private readonly ObservableCollection<Link> links;
    private ObservableCollection<LinkParent>? parents;
    private readonly AdornerLayer layer;
    private readonly LinkAdorner overlay;
    private readonly Window? window;
    private readonly UIElement inputRoot;
    private LinkDraft? draft;
    private bool dragging;
    internal DragAssist? Assistance { get; private set; }
    private MouseButton dragButton;
    private BodyPress? press;
    private bool disposed;
    private bool capturing;

    private readonly record struct BodyPress(PortHit Endpoint, string Id, Point Start, MouseButton Button);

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
        ListenForContacts(Experimental.DirectInput.GetIsEnabled(host));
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

    internal void InvalidateStyle(Link? link) => overlay.InvalidateStyle(link);

    internal void RefreshStyle() => overlay.RequestRefresh();

    internal void SelectionChanged()
    {
        if (draft?.Original is { } original && !ReferenceEquals(Links.GetSelectedLink(host), original))
            Cancel();
        overlay.SelectionChanged();
    }

    internal void GestureChanged()
    {
        if (HasContact && tapping != Links.GetTwoStep(host))
            Cancel();
        if (draft != null && (!dragging && !HasContact && !KeyboardEditing && !Links.GetTwoStep(host) ||
            draft.Original != null && !Links.GetAllowReconnect(host)))
            Cancel();
        Links.Hint(host, null);
        overlay.InvalidateTools();
    }

    internal void ModelChanged()
    {
        if (draft != null)
            overlay.InvalidateTools();
        overlay.ModelChanged();
    }

    internal void VirtualLayoutChanged()
    {
        overlay.VirtualLayoutChanged();
        if (draft != null && Links.GetEndpointExists(host)?.Invoke(draft.Fixed.Id, draft.Fixed.Port) == false)
            Cancel();
    }

    internal LinkHierarchy Hierarchy
    {
        get
        {
            overlay.EnsureFresh();
            return overlay.Hierarchy;
        }
    }

    internal void Synchronize() => overlay.EnsureFresh();

    internal BundleLinks Members(Link link) => overlay.Members(link);

    internal void FocusChanged() => overlay.FocusChanged();
    internal bool IsEndpointVisible(string id) => overlay.IsEndpointVisible(id);

    internal void PreviewChanged() => overlay.SelectionChanged();

    internal System.Collections.ObjectModel.ReadOnlyCollection<LinkCandidate> InspectAt(Point point) =>
        CanStartHandle(point) && overlay.PickPort(point, null) == null ? overlay.InspectAt(point) : Links.NoCandidates;

    internal LinkStatus Status(Link link) => overlay.Status(link);

    internal LinkLabel? LabelFor(Link link) => overlay.LabelFor(link);

    internal StreamGeometry? PathFor(Link link) => overlay.PathFor(link);

    private void GroupChanged(object sender, RoutedEventArgs args) => QueueRefresh();

    private void LayoutUpdated(object? sender, EventArgs e)
    {
        if (!disposed)
            overlay.LayoutChanged();
    }

    private void CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (disposed || !ReferenceEquals(sender, links))
            return;
        if (e.Action == NotifyCollectionChangedAction.Reset)
            Cancel();
        if (e.Action != NotifyCollectionChangedAction.Replace || draft != null ||
            e.OldItems is not { Count: 1 } || e.NewItems is not { Count: 1 } ||
            e.OldItems[0] is not Link previous || e.NewItems[0] is not Link next ||
            !overlay.Replace(e.NewStartingIndex, previous, next))
            ModelChanged();
        if (e.Action is NotifyCollectionChangedAction.Remove or NotifyCollectionChangedAction.Replace
            or NotifyCollectionChangedAction.Reset)
        {
            var selected = Links.GetSelectedLinks(host);
            if (selected.Count > 0 && (e.OldItems == null ||
                e.OldItems.Cast<Link>().Any(old => selected.Any(x => ReferenceEquals(x, old)))))
                Links.RebindSelection(host, links, e.Action != NotifyCollectionChangedAction.Remove);
        }
    }

    private void CheckSelection() => Links.RebindSelection(host, links);

    private void HostKeyDown(object sender, KeyEventArgs e)
    {
        if (draft != null || !host.IsKeyboardFocused || Keyboard.Modifiers != ModifierKeys.None
            || !Links.GetIsSelectionEnabled(host) || Links.GetSelectedLink(host) == null)
            return;
        if (e.Key == Key.Delete)
            e.Handled = Links.DeleteSelected(host);
        else if (e.Key == Key.Escape)
        {
            Links.UpdateSelection(host, null);
            e.Handled = true;
        }
    }

    private void Start(object sender, MouseButtonEventArgs e)
    {
        if (IgnoreMouse(e.StylusDevice != null) || KeyboardEditing || Mouse.Captured != null || !host.IsVisible || !host.IsEnabled || !host.IsHitTestVisible)
            return;
        var point = e.GetPosition(host);
        if (!new Rect(host.RenderSize).Contains(point))
            return;
        bool plain = e.ChangedButton == MouseButton.Left && Keyboard.Modifiers == ModifierKeys.None;
        bool gesture = Links.MatchesGesture(host, e.ChangedButton, Keyboard.Modifiers, Keyboard.IsKeyDown);
        if (plain && draft == null && Links.GetAllowReconnect(host) &&
            overlay.GetHandle(true) is { } a && overlay.GetHandle(false) is { } b)
        {
            double first = (point - a).LengthSquared, second = (point - b).LengthSquared;
            if (Math.Min(first, second) <= 81 && CanStartHandle(point) &&
                BeginReconnect(first <= second, point))
            {
                e.Handled = true;
                return;
            }
        }
        bool clicks = Links.GetTwoStep(host);
        if ((gesture || plain && clicks) && Pick(point, out var fromBody) is { } endpoint)
        {
            if (clicks && !fromBody && (endpoint.PortId != null ? plain : gesture))
            {
                Choose(new(Links.GetId(endpoint.Owner)!, endpoint.PortId));
                e.Handled = true;
                return;
            }
            if (!gesture || draft != null)
                return;
            if (fromBody)
            {
                // Leave the down event with the control until the pointer crosses the drag threshold.
                press = new BodyPress(endpoint, Links.GetId(endpoint.Owner)!, e.GetPosition(inputRoot), e.ChangedButton);
                inputRoot.PreviewMouseMove += MoveFromBody;
                InputManager.Current.PreProcessInput += CheckBodyPress;
                if (window != null)
                    window.Deactivated += Cancel;
                return;
            }
            if (Begin(endpoint.Owner, point, endpoint.PortId))
            {
                e.Handled = true;
                return;
            }
        }
        bool toggle = Keyboard.Modifiers == ModifierKeys.Control && Links.GetIsMultiSelectionEnabled(host);
        if (e.ChangedButton == MouseButton.Left && (Keyboard.Modifiers == ModifierKeys.None || toggle)
            && SelectAt(point, toggle))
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

    internal bool CanStartHandle(Point point) => new Rect(host.RenderSize).Contains(point) &&
        Hit(point) == null && IsGap(point);

    internal bool SelectAt(Point point, bool toggle = false)
    {
        if (!Links.GetIsSelectionEnabled(host))
            return false;
        var link = HitLink(point);
        if (toggle)
        {
            if (link == null)
                return false;
            Links.ToggleSelection(host, link);
            return true;
        }
        if (Links.GetInspectCommand(host) is { } inspect && CanStartHandle(point) &&
            overlay.PickPort(point, null) == null)
        {
            bool repeat = link != null && ReferenceEquals(link, Links.GetSelectedLink(host));
            var candidates = overlay.InspectAt(point, markersOnly: !repeat);
            if ((candidates.Count > 1 || candidates.Count == 1 && candidates[0].RemoteSource != null)
                && inspect.CanExecute(candidates))
            {
                inspect.Execute(candidates);
                return true;
            }
        }
        if (link != null || (new Rect(host.RenderSize).Contains(point) && Hit(point) == null && IsGap(point)))
            Links.SetSelection(host, link == null ? [] : [link]);
        return link != null;
    }

    internal PortHit? Pick(Point point) => Pick(point, out _);

    internal PortHit? Pick(Point point, out bool fromBody)
    {
        fromBody = false;
        if (!host.IsVisible || !host.IsEnabled || !host.IsHitTestVisible ||
            !new Rect(host.RenderSize).Contains(point))
            return null;
        var top = Hit(point);
        if (top == null && !IsGap(point))
            return null;
        if (overlay.PickPort(point, top) is { } port)
            return port;
        if (top == null)
            return null;
        if (Links.GetPorts(top) is not { Count: > 0 })
            return new PortHit(top, null);
        if (!Links.GetAllowElementDrag(host))
            return null;
        var nearest = overlay.NearestPort(point, top);
        fromBody = nearest.HasValue;
        return nearest;
    }

    internal static bool ExceedsDragThreshold(Point start, Point current) =>
        Math.Abs(current.X - start.X) > SystemParameters.MinimumHorizontalDragDistance ||
        Math.Abs(current.Y - start.Y) > SystemParameters.MinimumVerticalDragDistance;

    private void MoveFromBody(object sender, MouseEventArgs e)
    {
        if (press is not { } candidate)
            return;
        if (!IsPressed(e, candidate.Button))
        {
            ClearBodyPress();
            return;
        }
        if (!ExceedsDragThreshold(candidate.Start, e.GetPosition(inputRoot)))
            return;

        ClearBodyPress();
        var element = candidate.Endpoint.Owner;
        // A button normally captures on mouse down. Transfer only its own capture.
        if (Mouse.Captured is { } captured &&
            (captured is not ButtonBase button || !host.IsAncestorOf(button)
                || (button != element && !button.IsAncestorOf(element))))
            return;
        if (!Links.GetAllowElementDrag(host) || Links.GetDragButton(host) != candidate.Button
            || !host.IsAncestorOf(element) || !element.IsVisible || !element.IsEnabled || !element.IsHitTestVisible
            || Links.GetId(element) != candidate.Id || !overlay.PortExists(candidate.Id, candidate.Endpoint.PortId))
            return;
        if (Begin(element, e.GetPosition(host), candidate.Endpoint.PortId))
            e.Handled = true;
    }

    private void CheckBodyPress(object sender, PreProcessInputEventArgs e)
    {
        // Release can be routed outside the host while the original control owns the click.
        var input = e.StagingItem.Input;
        if (input.RoutedEvent == Mouse.PreviewMouseUpEvent || input.RoutedEvent == Mouse.PreviewMouseDownEvent
            || input is KeyEventArgs { Key: Key.Escape } && input.RoutedEvent == Keyboard.PreviewKeyDownEvent)
            ClearBodyPress();
    }

    private void ClearBodyPress()
    {
        if (press == null)
            return;
        press = null;
        inputRoot.PreviewMouseMove -= MoveFromBody;
        InputManager.Current.PreProcessInput -= CheckBodyPress;
        if (window != null)
            window.Deactivated -= Cancel;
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
        return Links.GetId(element) is { } id && Capture(new LinkDraft(new(id, port)), point,
            Links.GetDragButton(host));
    }

    internal bool BeginReconnect(bool source, Point point)
    {
        if (!Links.GetAllowReconnect(host) || Links.GetSelectedLink(host) is not { } link ||
            overlay.GetHandle(source) == null)
            return false;
        var fixedEnd = source ? new EndpointKey(link.Target, link.TargetPort) :
            new EndpointKey(link.Source, link.SourcePort);
        var edit = new LinkDraft(fixedEnd, link, source);
        return overlay.StillValid(edit) && Capture(edit, point, MouseButton.Left);
    }

    internal bool Choose(EndpointKey key)
    {
        if (disposed || dragging || capturing || HasContact || KeyboardEditing || !Links.GetTwoStep(host))
            return false;
        var pending = draft;
        var target = overlay.VisibleEndpoint(key);
        if (target == null || disposed || !ReferenceEquals(pending, draft))
            return false;
        if (pending != null)
            return Submit(pending, target, key);
        draft = new LinkDraft(key);
        inputRoot.PreviewKeyDown += PendingKey;
        inputRoot.PreviewMouseMove += Hover;
        if (window != null)
            window.Deactivated += Cancel;
        overlay.SetDraft(draft);
        Links.ClearResult(host);
        Links.Pending(host, key);
        return draft != null;
    }

    private void PendingKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Cancel();
            e.Handled = true;
        }
    }

    private void Hover(object sender, MouseEventArgs e)
    {
        if (Links.GetHighlightTargets(host))
            overlay.Hover(Pick(e.GetPosition(host)));
    }

    private bool Capture(LinkDraft edit, Point point, MouseButton button)
    {
        if (disposed || capturing || draft != null)
            return false;
        capturing = true;
        try
        {
            if (!host.CaptureMouse())
                return false;
        }
        finally
        {
            capturing = false;
        }

        // GotMouseCapture can replace the binding, dispose this session or transfer capture.
        if (disposed || !host.IsMouseCaptured)
        {
            if (host.IsMouseCaptured)
                host.ReleaseMouseCapture();
            return false;
        }

        draft = edit;
        dragging = true;
        dragButton = button;
        host.LostMouseCapture += LostCapture;
        host.PreviewMouseMove += Move;
        host.PreviewMouseUp += Finish;
        InputManager.Current.PreProcessInput += CheckEscape;
        if (window != null)
            window.Deactivated += Cancel;
        overlay.SetDraft(edit, point);
        if (Links.GetAutoScroll(host) || Links.GetExpandOnHover(host))
            Assistance = new DragAssist(host, HoverOwner, overlay.MovePreview);
        return true;
    }

    private UIElement? HoverOwner(Point point) =>
        Hit(point) ?? (IsGap(point) ? overlay.PickPort(point, null)?.Owner : null);

    private static bool IsPressed(MouseEventArgs e, MouseButton button) =>
        (button switch
        {
            MouseButton.Right => e.RightButton,
            MouseButton.Middle => e.MiddleButton,
            MouseButton.XButton1 => e.XButton1,
            MouseButton.XButton2 => e.XButton2,
            _ => e.LeftButton
        }) == MouseButtonState.Pressed;

    private void Move(object sender, MouseEventArgs e)
    {
        if (!IsPressed(e, dragButton))
            Cancel();
        else
            MoveTo(e.GetPosition(host));
        e.Handled = true;
    }

    internal void MoveTo(Point point)
    {
        if (!dragging)
            return;
        overlay.MovePreview(point);
        Assistance?.Move(point);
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
        if (!dragging || draft is not { } edit || target == null || Links.GetId(target) is not { } id)
        {
            Cancel();
            return;
        }

        // Freeze scrolling before releasing capture. Keep the temporary expansion
        // until validation and the application command have seen the drop.
        var assist = Assistance;
        Assistance = null;
        bool committed = false;
        try
        {
            assist?.Pause();
            if (ReferenceEquals(draft, edit))
                committed = Submit(edit, target, new(id, targetPort));
        }
        finally
        {
            assist?.Stop(committed);
        }
    }

    private bool Submit(LinkDraft edit, UIElement target, EndpointKey key)
    {
        Cancel();
        if (disposed || draft != null)
            return false;
        // Releasing capture and querying virtual rows can both run application code.
        if (!overlay.StillValid(edit) || overlay.VisibleEndpoint(key) != target || disposed || draft != null)
            return false;
        var proposal = edit.Propose(key);
        if (edit.Original is { } existing)
        {
            if (proposal == existing)
                return false;
            return Links.Reconnect(host, existing, proposal).IsAllowed;
        }

        proposal = proposal with { Id = Links.GetNewLinkId(host)?.Invoke() };
        return !disposed && Links.Create(host, proposal).IsAllowed;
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
                && !Compatibility.IsBlank(Links.GetId(element)))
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
        ReleaseContact();
        ClearBodyPress();
        if (draft == null)
            return;

        draft = null;
        KeyboardEditing = false;
        var assist = Assistance;
        Assistance = null;
        bool captured = dragging;
        dragging = false;
        inputRoot.PreviewKeyDown -= PendingKey;
        inputRoot.PreviewMouseMove -= Hover;
        host.LostMouseCapture -= LostCapture;
        host.PreviewMouseMove -= Move;
        host.PreviewMouseUp -= Finish;
        InputManager.Current.PreProcessInput -= CheckEscape;
        if (window != null)
            window.Deactivated -= Cancel;
        overlay.SetDraft(null);
        assist?.Pause();
        if (captured && host.IsMouseCaptured)
            host.ReleaseMouseCapture();
        if (!captured)
            Links.Pending(host, null);
        Links.Hint(host, null);
        assist?.Stop(false);
    }

    public void Dispose()
    {
        if (disposed)
            return;
        disposed = true;
        Cancel();
        ListenForContacts(false);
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
