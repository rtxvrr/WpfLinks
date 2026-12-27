// SPDX-License-Identifier: MPL-2.0
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace WpfLinks;

/// <summary>Tracks vertical item views by stable endpoint ID and reveals their original rows.</summary>
/// <remarks>Use one instance per host. Bind Links.Id and Links.Ports in the item template.
/// Provide Links.Parents for groups. The adapter observes collection views while loaded and
/// uses realized port positions to locate offscreen rows of variable height.</remarks>
public sealed partial class ItemLinkLayout : IVirtualLinkLayout, IDisposable
{
    private readonly FrameworkElement host;
    private readonly List<Column> columns = [];
    private bool disposed;

    /// <summary>Installs the adapter on a host that has no existing virtual layout.</summary>
    public ItemLinkLayout(FrameworkElement host)
    {
        if (host == null)
            throw new ArgumentNullException(nameof(host));
        if (Links.GetVirtualLayout(host) != null)
            throw new InvalidOperationException("The host already has a virtual layout.");
        this.host = host;
        Links.SetVirtualLayout(host, this);
    }

    /// <summary>Registers a vertical item view. Use the same ID and port as the item template.</summary>
    /// <typeparam name="T">The type of the items in the control.</typeparam>
    /// <param name="view">A ListBox, ListView, DataGrid, TreeView or ItemsControl.</param>
    /// <param name="id">Returns an immutable, host-wide unique ID for an item.</param>
    /// <param name="side">The left or right edge facing the opposite view.</param>
    /// <param name="port">The port name, or null for automatic attachment.</param>
    /// <param name="isCollapsed">Reads group state by ID when the group has no container.</param>
    /// <param name="expand">Expands a group synchronously. For a flat view, update its items here.</param>
    /// <param name="children">Enumerates TreeView children in display order, including collapsed branches.</param>
    /// <param name="additionalPorts">Other named ports along the same edge, including group ports.</param>
    public void Add<T>(ItemsControl view, Func<T, string> id, Dock side, string? port = null,
        Func<string, bool>? isCollapsed = null, Action<string>? expand = null,
        Func<T, IEnumerable<T>>? children = null, params string[] additionalPorts)
    {
        CheckActive();
        if (view == null)
            throw new ArgumentNullException(nameof(view));
        if (id == null)
            throw new ArgumentNullException(nameof(id));
        if (side != Dock.Left && side != Dock.Right)
            throw new ArgumentOutOfRangeException(nameof(side));
        if (port != null && Compatibility.IsBlank(port))
            throw new ArgumentException("Expected a nonblank port name.", nameof(port));
        if (additionalPorts == null)
            throw new ArgumentNullException(nameof(additionalPorts));
        var ports = new HashSet<string?>(StringComparer.Ordinal) { port };
        foreach (var extra in additionalPorts)
            if (Compatibility.IsBlank(extra) || !ports.Add(extra))
                throw new ArgumentException("Expected distinct nonblank port names.", nameof(additionalPorts));
        if (children != null && view is not TreeView)
            throw new ArgumentException("Use child enumeration only with a TreeView.", nameof(children));
        if (columns.Any(column => column.View == view))
            throw new ArgumentException("This view is already registered.", nameof(view));

        var column = new Column(this, view, side, ports, isCollapsed, expand,
            item => item is T value ? id(value) : null,
            children == null ? null : item => children((T)item).Cast<object>());
        columns.Add(column);
        column.Attach();
        Links.Refresh(host);
    }

    /// <summary>Rebuilds item indices after a change outside the observed collection views.</summary>
    public void Refresh()
    {
        CheckActive();
        foreach (var column in columns)
            column.Invalidate();
        Links.Refresh(host);
    }

    /// <summary>Returns the collapsed state of a unique group in a registered view.</summary>
    public bool IsCollapsed(string groupId) =>
        Find(groupId) is { } row && row.Column.IsCollapsed(groupId);

    /// <summary>Locates a recycled endpoint on the corresponding viewport edge.</summary>
    public OffscreenEndpoint? Locate(string id, string? port)
    {
        if (Find(id) is not { } row || !row.Column.Accepts(port))
            return null;
        return row.Column.Boundary(row.Order);
    }

    internal bool IsAmbiguous(string id)
    {
        Find(id, out bool ambiguous);
        return ambiguous;
    }

    private Row? Find(string? id) => Find(id, out _);

    private Row? Find(string? id, out bool ambiguous)
    {
        ambiguous = false;
        if (disposed || Compatibility.IsBlank(id))
            return null;
        Row? match = null;
        foreach (var column in columns)
        {
            if (!column.TryFind(id!, out var row))
                continue;
            if (match != null || row == null)
            {
                ambiguous = true;
                return null;
            }
            match = row;
        }
        return match;
    }

    /// <summary>Requests a scroll to one original endpoint, expanding its ancestors first.</summary>
    /// <returns>True if the view accepted the request. WPF may realize the item on a later layout pass.</returns>
    public bool Reveal(string id, string? port = null)
    {
        CheckActive();
        var request = Plan(id, port, Parents());
        return request != null && Show(request);
    }

    /// <summary>Requests both original endpoints. A shared viewport scrolls to the target last.</summary>
    /// <returns>True if both rows were found and both scroll requests were accepted.</returns>
    public bool Reveal(Link link)
    {
        CheckActive();
        if (link == null)
            throw new ArgumentNullException(nameof(link));
        var parents = Parents();
        var source = Plan(link.Source, link.SourcePort, parents);
        var target = Plan(link.Target, link.TargetPort, parents);
        return source != null && target != null && Show(source) && Show(target);
    }

    private sealed class Request(Column column, List<string> path)
    {
        internal readonly Column Column = column;
        internal readonly List<string> Path = path;
    }

    private Dictionary<string, string?> Parents()
    {
        var parents = new Dictionary<string, string?>(StringComparer.Ordinal);
        if (Links.GetParents(host) is { } edges)
            foreach (var edge in edges)
                if (edge != null && !Compatibility.IsBlank(edge.Child) &&
                    !parents.TryAdd(edge.Child, edge.Parent))
                    parents[edge.Child] = null;
        return parents;
    }

    private Request? Plan(string id, string? port, Dictionary<string, string?> parents)
    {
        if (Compatibility.IsBlank(id))
            return null;
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var path = new List<string>();
        Column? owner = null;
        bool missing = false;
        bool collapsed = false;
        while (seen.Add(id))
        {
            path.Add(id);
            var row = Find(id, out bool ambiguous);
            if (ambiguous)
                return null;
            if (row == null)
                missing = true;
            else
            {
                if (!row.Value.Column.Accepts(port) || owner != null && owner != row.Value.Column)
                    return null;
                owner = row.Value.Column;
                if (path.Count > 1 && owner.IsCollapsed(id))
                    collapsed = true;
            }

            if (!parents.TryGetValue(id, out var parent))
                parent = row?.Parent;
            else if (Compatibility.IsBlank(parent))
                return null;
            if (parent == null)
            {
                if (owner == null || !owner.IsAttached || missing && !collapsed || collapsed && !owner.CanExpand)
                    return null;
                path.Reverse();
                return new Request(owner, path);
            }
            id = parent;
        }
        return null;
    }

    private bool Show(Request request)
    {
        var column = request.Column;
        var path = request.Path;
        for (int i = 0; i < path.Count - 1; i++)
        {
            var id = path[i];
            if (Find(id)?.Column != column)
                return false;
            if (column.IsCollapsed(id) && !column.Expand(id))
                return false;
        }
        var target = path[path.Count - 1];
        return Find(target) is { } row && row.Column == column && column.Scroll(target, row);
    }

    private void CheckActive()
    {
        host.Dispatcher.VerifyAccess();
        if (disposed)
            throw new ObjectDisposedException(nameof(ItemLinkLayout));
    }

    /// <summary>Detaches all observers and removes this adapter if it is still installed.</summary>
    public void Dispose()
    {
        host.Dispatcher.VerifyAccess();
        if (disposed)
            return;
        disposed = true;
        foreach (var column in columns)
            column.Detach();
        columns.Clear();
        if (ReferenceEquals(Links.GetVirtualLayout(host), this))
            Links.SetVirtualLayout(host, null);
    }

    private readonly record struct Row(Column Column, object Item, int Index, int Order, string? Parent);

    private sealed partial class Column(ItemLinkLayout layout, ItemsControl view, Dock side, HashSet<string?> ports,
        Func<string, bool>? isCollapsed, Action<string>? expand, Func<object, string?> identify,
        Func<object, IEnumerable<object>>? children)
    {
        internal ItemsControl View => view;
        internal bool Accepts(string? name) => ports.Contains(name);
        internal bool CanExpand => expand != null;
        internal bool IsAttached => listening && layout.host.IsAncestorOf(view);
        private Dictionary<string, Row?>? rows;
        private bool listening;
        private DispatcherOperation? pending;

        internal bool IsCollapsed(string id) => isCollapsed?.Invoke(id) == true;

        internal bool Expand(string id)
        {
            if (expand == null)
                return false;
            expand(id);
            Links.Refresh(layout.host);
            return !IsCollapsed(id);
        }

        internal void Attach()
        {
            view.Loaded += Loaded;
            view.Unloaded += Unloaded;
            if (view.IsLoaded)
                Loaded(view, null);
        }

        private void Loaded(object sender, RoutedEventArgs? args)
        {
            if (listening)
                return;
            listening = true;
            ((INotifyCollectionChanged)view.Items).CollectionChanged += Changed;
            view.LayoutUpdated += LayoutUpdated;
            Invalidate();
            Links.Refresh(layout.host);
        }

        private void Unloaded(object sender, RoutedEventArgs? args)
        {
            if (!listening)
                return;
            listening = false;
            ((INotifyCollectionChanged)view.Items).CollectionChanged -= Changed;
            view.LayoutUpdated -= LayoutUpdated;
            pending?.Abort();
            pending = null;
            Invalidate();
            Links.Refresh(layout.host);
        }

        internal void Detach()
        {
            view.Loaded -= Loaded;
            view.Unloaded -= Unloaded;
            Unloaded(view, null);
        }

        private void Changed(object? sender, NotifyCollectionChangedEventArgs args)
        {
            Invalidate();
            Links.Refresh(layout.host);
        }

        private void LayoutUpdated(object? sender, EventArgs args) => bounds = null;

        internal void Invalidate()
        {
            rows = null;
            bounds = null;
        }

        internal bool TryFind(string id, out Row? row)
        {
            row = null;
            if (!IsAttached)
                return false;
            rows ??= IndexItems();
            return rows.TryGetValue(id, out row);
        }

        private Dictionary<string, Row?> IndexItems()
        {
            var result = new Dictionary<string, Row?>(view.Items.Count, StringComparer.Ordinal);
            if (children == null)
            {
                for (int i = 0; i < view.Items.Count; i++)
                {
                    var item = view.Items[i];
                    var id = identify(item);
                    if (!Compatibility.IsBlank(id) && !result.TryAdd(id!, new Row(this, item, i, i, null)))
                        result[id!] = null;
                }
                return result;
            }

            var stack = new Stack<Row>();
            for (int i = view.Items.Count - 1; i >= 0; i--)
                stack.Push(new Row(this, view.Items[i], i, 0, null));

            // A depth-first index preserves vertical order even when a branch is recycled.
            int order = 0;
            while (stack.Count != 0)
            {
                var current = stack.Pop();
                var id = identify(current.Item);
                if (Compatibility.IsBlank(id))
                    continue;
                if (!result.TryAdd(id!, current with { Order = order++ }))
                {
                    result[id!] = null;
                    continue;
                }
                var items = children(current.Item).ToArray();
                for (int i = items.Length - 1; i >= 0; i--)
                    stack.Push(new Row(this, items[i], i, 0, id));
            }
            return result;
        }
    }
}
