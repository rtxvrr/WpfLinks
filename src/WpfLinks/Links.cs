// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace WpfLinks;

/// <summary>Attached properties for connecting controls inside a shared visual ancestor.</summary>
public static partial class Links
{
    /// <summary>Identifies the optional ID factory for new user-created links.</summary>
    public static readonly DependencyProperty NewLinkIdProperty = DependencyProperty.RegisterAttached(
        "NewLinkId", typeof(Func<string>), typeof(Links), new PropertyMetadata(null));

    /// <summary>Gets the factory used when submitting a new link from a gesture.</summary>
    public static Func<string>? GetNewLinkId(FrameworkElement host) =>
        (Func<string>?)host.GetValue(NewLinkIdProperty);

    /// <summary>Sets the factory. A rejected proposal may consume an ID. Reconnecting keeps the original ID.</summary>
    public static void SetNewLinkId(FrameworkElement host, Func<string>? value) =>
        host.SetValue(NewLinkIdProperty, value);

    /// <summary>Identifies the <see cref="GetParents"/> attached property.</summary>
    public static readonly DependencyProperty ParentsProperty = DependencyProperty.RegisterAttached(
        "Parents", typeof(ObservableCollection<LinkParent>), typeof(Links),
        new PropertyMetadata(null, ChangeParents));

    /// <summary>Gets the parent relationships for this host.</summary>
    public static ObservableCollection<LinkParent>? GetParents(FrameworkElement element) => (ObservableCollection<LinkParent>?)element.GetValue(ParentsProperty);

    /// <summary>Sets the parent relationships for this host.</summary>
    public static void SetParents(FrameworkElement element, ObservableCollection<LinkParent>? value) => element.SetValue(ParentsProperty, value);

    /// <summary>Identifies the <see cref="GetIsExpanded"/> attached property.</summary>
    public static readonly DependencyProperty IsExpandedProperty = DependencyProperty.RegisterAttached(
        "IsExpanded", typeof(bool), typeof(Links),
        new PropertyMetadata(true, PortsChanged));

    /// <summary>Gets whether child links appear at their own endpoints instead of this group.</summary>
    public static bool GetIsExpanded(UIElement element) => (bool)element.GetValue(IsExpandedProperty);

    /// <summary>Sets whether child links appear at their own endpoints instead of this group.</summary>
    public static void SetIsExpanded(UIElement element, bool value) => element.SetValue(IsExpandedProperty, value);

    private static void ChangeParents(DependencyObject sender, DependencyPropertyChangedEventArgs args) =>
        Session(sender)?.SetParents((ObservableCollection<LinkParent>?)args.NewValue);

    /// <summary>Identifies the <see cref="GetPorts"/> attached property.</summary>
    public static readonly DependencyProperty PortsProperty = DependencyProperty.RegisterAttached(
        "Ports", typeof(PortCollection), typeof(Links),
        new PropertyMetadata(null, PortsChanged));

    /// <summary>Gets the named connectors on this endpoint.</summary>
    public static PortCollection? GetPorts(UIElement element) => (PortCollection?)element.GetValue(PortsProperty);

    /// <summary>Sets the named connectors on this endpoint.</summary>
    public static void SetPorts(UIElement element, PortCollection? value) => element.SetValue(PortsProperty, value);

    /// <summary>Identifies the <see cref="GetConnectionFilter"/> attached property.</summary>
    public static readonly DependencyProperty ConnectionFilterProperty = DependencyProperty.RegisterAttached(
        "ConnectionFilter", typeof(Predicate<Link>), typeof(Links),
        new PropertyMetadata(null));

    /// <summary>Gets the optional predicate applied before a gesture adds a link.</summary>
    public static Predicate<Link>? GetConnectionFilter(FrameworkElement element) => (Predicate<Link>?)element.GetValue(ConnectionFilterProperty);

    /// <summary>Sets the optional predicate applied before a gesture adds a link.</summary>
    public static void SetConnectionFilter(FrameworkElement element, Predicate<Link>? value) => element.SetValue(ConnectionFilterProperty, value);

    private static void PortsChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        if (sender is UIElement element)
            NotifyAncestor(element);
    }

    /// <summary>Identifies the collection owned by a link host.</summary>
    public static readonly DependencyProperty ConnectionsProperty = DependencyProperty.RegisterAttached(
        "Connections", typeof(ObservableCollection<Link>), typeof(Links), new PropertyMetadata(null, ChangeHost));

    /// <summary>Identifies a connection endpoint by its case-sensitive ID.</summary>
    public static readonly DependencyProperty IdProperty = DependencyProperty.RegisterAttached(
        "Id", typeof(string), typeof(Links), new PropertyMetadata(null, ChangeId));

    /// <summary>Identifies the modifier keys required to start a drag. Defaults to Shift.</summary>
    public static readonly DependencyProperty ModifiersProperty = DependencyProperty.RegisterAttached(
        "Modifiers", typeof(ModifierKeys), typeof(Links), new PropertyMetadata(ModifierKeys.Shift));

    private static readonly DependencyProperty SessionProperty = DependencyProperty.RegisterAttached(
        "Session", typeof(LinkSession), typeof(Links));

    internal static LinkSession? Session(DependencyObject host) => host.GetValue(SessionProperty) as LinkSession;

    /// <summary>Gets the collection bound to the host.</summary>
    public static ObservableCollection<Link>? GetConnections(FrameworkElement host) =>
        (ObservableCollection<Link>?)host.GetValue(ConnectionsProperty);

    /// <summary>Enables links on a loaded host, or detaches them when the collection is null.</summary>
    public static void SetConnections(FrameworkElement host, ObservableCollection<Link>? value) =>
        host.SetValue(ConnectionsProperty, value);

    /// <summary>Gets the endpoint's ID.</summary>
    public static string? GetId(UIElement element) => (string?)element.GetValue(IdProperty);

    /// <summary>Marks an endpoint. Pass null to remove the marker.</summary>
    public static void SetId(UIElement element, string? value) => element.SetValue(IdProperty, value);

    /// <summary>Gets the exact modifier combination that starts a link.</summary>
    public static ModifierKeys GetModifiers(FrameworkElement host) => (ModifierKeys)host.GetValue(ModifiersProperty);

    /// <summary>Sets the modifier keys. None reserves plain left drags on marked controls.</summary>
    public static void SetModifiers(FrameworkElement host, ModifierKeys value) => host.SetValue(ModifiersProperty, value);

    private static void ChangeHost(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        if (sender is not FrameworkElement host)
            return;

        if (args.OldValue != null)
        {
            host.Loaded -= Attach;
            host.Unloaded -= Detach;
            Detach(host, null);
            if (GetSelectedLink(host) is { } selected &&
                (args.NewValue is not ObservableCollection<Link> next || !next.Any(x => ReferenceEquals(x, selected))))
                Links.UpdateSelection(host, null);
        }

        if (args.NewValue != null)
        {
            host.Loaded += Attach;
            host.Unloaded += Detach;
            if (host.IsLoaded)
                Attach(host, null);
        }
        NotifyAncestor(host);
    }

    private static void Attach(object sender, RoutedEventArgs? args)
    {
        var host = (FrameworkElement)sender;
        if (host.GetValue(SessionProperty) == null && GetConnections(host) is { } links
            && AdornerLayer.GetAdornerLayer(host) is { } layer)
            host.SetValue(SessionProperty, new LinkSession(host, links, layer));
    }

    private static void Detach(object sender, RoutedEventArgs? args)
    {
        var host = (FrameworkElement)sender;
        if (host.GetValue(SessionProperty) is LinkSession session)
        {
            host.ClearValue(SessionProperty);
            session.Dispose();
        }
    }

    private static void ChangeId(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        if (sender is FrameworkElement endpoint)
        {
            endpoint.Loaded -= EndpointLoaded;
            if (args.NewValue != null)
                endpoint.Loaded += EndpointLoaded;
        }
        if (sender is UIElement element)
        {
            // A plain UIElement can join a loaded tree with a preassigned ID.
            element.IsVisibleChanged -= EndpointVisibilityChanged;
            element.IsEnabledChanged -= EndpointVisibilityChanged;
            element.IsHitTestVisibleChanged -= EndpointVisibilityChanged;
            if (args.NewValue != null)
            {
                element.IsVisibleChanged += EndpointVisibilityChanged;
                element.IsEnabledChanged += EndpointVisibilityChanged;
                element.IsHitTestVisibleChanged += EndpointVisibilityChanged;
            }
            NotifyAncestor(element);
        }
    }

    private static void EndpointVisibilityChanged(object sender, DependencyPropertyChangedEventArgs args) =>
        NotifyAncestor((UIElement)sender);

    private static void EndpointLoaded(object sender, RoutedEventArgs args) => NotifyAncestor((UIElement)sender);

    private static void NotifyAncestor(UIElement element)
    {
        for (var parent = VisualTreeHelper.GetParent(element); parent != null; parent = VisualTreeHelper.GetParent(parent))
        {
            if (parent.GetValue(SessionProperty) is LinkSession session)
            {
                session.QueueRefresh();
                return;
            }
        }
    }
}
