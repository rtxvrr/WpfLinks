// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;
using System.Windows;

namespace WpfLinks;

internal sealed class LinkIdentity : IEqualityComparer<Link>
{
    internal static readonly LinkIdentity Instance = new();

    public bool Equals(Link? x, Link? y) => ReferenceEquals(x, y);
    public int GetHashCode(Link link) => RuntimeHelpers.GetHashCode(link);
}

public static partial class Links
{
    private static readonly ReadOnlyCollection<Link> EmptySelection = new List<Link>().AsReadOnly();
    private static readonly DependencyProperty SelectionProperty = DependencyProperty.RegisterAttached(
        "Selection", typeof(ReadOnlyCollection<Link>), typeof(Links), new PropertyMetadata(EmptySelection));

    /// <summary>Identifies the option to toggle individual paths with Ctrl-click.</summary>
    public static readonly DependencyProperty IsMultiSelectionEnabledProperty = DependencyProperty.RegisterAttached(
        "IsMultiSelectionEnabled", typeof(bool), typeof(Links), new PropertyMetadata(false));

    /// <summary>Gets whether Ctrl-click toggles the clicked link.</summary>
    public static bool GetIsMultiSelectionEnabled(FrameworkElement host) =>
        (bool)host.GetValue(IsMultiSelectionEnabledProperty);

    /// <summary>Enables Ctrl-click on a path. A plain click still selects one path.</summary>
    public static void SetIsMultiSelectionEnabled(FrameworkElement host, bool value) =>
        host.SetValue(IsMultiSelectionEnabledProperty, value);

    /// <summary>Occurs after the primary link or the set of selected instances changes.</summary>
    public static readonly RoutedEvent SelectionChangedEvent = EventManager.RegisterRoutedEvent(
        "SelectionChanged", RoutingStrategy.Direct, typeof(RoutedEventHandler), typeof(Links));

    /// <summary>Registers a handler for selection changes on this host.</summary>
    public static void AddSelectionChangedHandler(FrameworkElement host, RoutedEventHandler handler) =>
        host.AddHandler(SelectionChangedEvent, handler);

    /// <summary>Removes a selection change handler.</summary>
    public static void RemoveSelectionChangedHandler(FrameworkElement host, RoutedEventHandler handler) =>
        host.RemoveHandler(SelectionChangedEvent, handler);

    /// <summary>Returns a snapshot in selection order. The last item is the primary link.</summary>
    public static ReadOnlyCollection<Link> GetSelectedLinks(FrameworkElement host) =>
        (ReadOnlyCollection<Link>)host.GetValue(SelectionProperty);

    /// <summary>Replaces the selection with distinct instances from the current collection.
    /// The last item becomes the primary link. An empty sequence clears the selection.</summary>
    public static void SelectLinks(FrameworkElement host, IEnumerable<Link> selection)
    {
        if (selection == null)
            throw new ArgumentNullException(nameof(selection));
        var requested = selection.ToList();
        if (requested.Count != 0)
        {
            var links = GetConnections(host);
            var remaining = new HashSet<Link>(requested, LinkIdentity.Instance);
            if (links == null || remaining.Count != requested.Count || remaining.Contains(null!))
                throw new ArgumentException("Select distinct links from the host collection.", nameof(selection));
            foreach (var link in links)
                if (remaining.Remove(link) && remaining.Count == 0)
                    break;
            if (remaining.Count != 0)
                throw new ArgumentException("A link is not in the host collection.", nameof(selection));
        }
        SetSelection(host, requested);
    }

    internal static void ToggleSelection(FrameworkElement host, Link link)
    {
        var next = GetSelectedLinks(host).ToList();
        int index = next.FindIndex(x => ReferenceEquals(x, link));
        if (index >= 0)
            next.RemoveAt(index);
        else
            next.Add(link);
        SetSelection(host, next);
    }

    private static void OnPrimaryChanged(FrameworkElement host)
    {
        var primary = GetSelectedLink(host);
        if (!ReferenceEquals(GetSelectedLinks(host).LastOrDefault(), primary))
            host.SetValue(SelectionProperty, primary == null ? EmptySelection : new List<Link> { primary }.AsReadOnly());
        NotifySelection(host);
    }

    private static void NotifySelection(FrameworkElement host)
    {
        Session(host)?.SelectionChanged();
        host.RaiseEvent(new RoutedEventArgs(SelectionChangedEvent, host));
    }

    internal static void SetSelection(FrameworkElement host, List<Link> next)
    {
        if (GetSelectedLinks(host).SequenceEqual(next, LinkIdentity.Instance))
            return;
        var primary = next.LastOrDefault();
        host.SetValue(SelectionProperty, next.AsReadOnly());
        if (ReferenceEquals(GetSelectedLink(host), primary))
            NotifySelection(host);
        else
        {
            UpdateSelection(host, primary);
            // A legacy one-way binding can refuse a write to the primary link.
            if (!ReferenceEquals(GetSelectedLink(host), primary))
                OnPrimaryChanged(host);
        }
    }

    internal static void RebindSelection(FrameworkElement host, ObservableCollection<Link>? links, bool matchIds = true)
    {
        var selected = GetSelectedLinks(host);
        if (selected.Count == 0)
            return;
        if (links == null)
        {
            SetSelection(host, []);
            return;
        }

        // Match live instances first. Never guess from a pair of endpoints or a duplicated ID.
        var originals = new HashSet<Link>(selected, LinkIdentity.Instance);
        var present = new HashSet<Link>(LinkIdentity.Instance);
        var ids = new Dictionary<string, Link?>(StringComparer.Ordinal);
        var ambiguous = new HashSet<string>(StringComparer.Ordinal);
        if (matchIds)
            foreach (var link in selected)
                if (!Compatibility.IsBlank(link.Id) && !ids.TryAdd(link.Id!, null))
                    ambiguous.Add(link.Id!);
        foreach (var link in links)
        {
            if (link == null)
                continue;
            if (originals.Contains(link))
                present.Add(link);
            if (link.Id != null && ids.TryGetValue(link.Id, out var previous))
            {
                if (previous != null)
                    ambiguous.Add(link.Id);
                ids[link.Id] = link;
            }
        }

        var next = new List<Link>();
        foreach (var link in selected)
        {
            if (present.Contains(link))
                next.Add(link);
            else if (link.Id != null && !ambiguous.Contains(link.Id) &&
                ids.TryGetValue(link.Id, out var replacement) && replacement != null &&
                present.Add(replacement))
                next.Add(replacement);
        }
        SetSelection(host, next);
    }
}
