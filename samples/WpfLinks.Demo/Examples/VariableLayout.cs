// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Controls;

namespace WpfLinks.Demo;

// Estimates choose a boundary for an unrealized item. WPF remains the authority
// for row realization and the adorner measures every live port independently.
internal sealed class VariableLayout : IVirtualLinkLayout
{
    private readonly FrameworkElement host;
    private readonly ListBox list;
    private readonly Dictionary<string, int> indices;
    private readonly HashSet<int> measured = [];
    private ScrollContentPresenter? viewport;
    private VirtualizingStackPanel? panel;
    private double wrapWidth;
    private double origin;
    private double rightInset = 12;
    internal ScrollViewer? Viewer { get; private set; }
    internal RowHeightIndex Heights { get; private set; }
    internal int Measured => measured.Count;
    internal int Realized => panel?.Children.Count ?? 0;

    internal VariableLayout(FrameworkElement host, ListBox list, VariableRowsPage.Row[] records)
    {
        this.host = host;
        this.list = list;
        indices = records.ToDictionary(row => row.Id, row => row.Index);
        Heights = new RowHeightIndex(records.Length, 72);
        list.Loaded += Loaded;
        list.Unloaded += Unloaded;
    }

    internal bool Exists(string id, string? port) =>
        port == "out" && indices.ContainsKey(id) || port == "in" && id is "Live" or "Preview" or "Archive";

    private void Loaded(object sender, RoutedEventArgs e)
    {
        list.LayoutUpdated -= Measure;
        list.LayoutUpdated += Measure;
        Measure(null, EventArgs.Empty);
    }

    private void Unloaded(object sender, RoutedEventArgs e)
    {
        list.LayoutUpdated -= Measure;
        Disconnect();
    }

    private void Disconnect()
    {
        if (Viewer != null)
            Viewer.ScrollChanged -= Scrolled;
        Viewer = null;
        viewport = null;
        panel = null;
    }

    private void Scrolled(object sender, ScrollChangedEventArgs e)
    {
        if (ReferenceEquals(e.OriginalSource, Viewer))
            Links.Refresh(host);
    }

    private void Measure(object? sender, EventArgs args)
    {
        bool changed = false;
        if (panel == null || viewport == null || !list.IsAncestorOf(panel) || !viewport.IsAncestorOf(panel))
        {
            Disconnect();
            panel = ExplorerWindow.Descendants(list).OfType<VirtualizingStackPanel>().FirstOrDefault();
            if (panel?.ScrollOwner is not { } viewer)
                return;
            viewport = ExplorerWindow.Descendants(viewer).OfType<ScrollContentPresenter>()
                .FirstOrDefault(p => p.IsAncestorOf(panel));
            if (viewport == null)
                return;
            Viewer = viewer;
            viewer.ScrollChanged += Scrolled;
            changed = true;
        }

        if (viewport.ActualWidth <= 0 || !panel.IsArrangeValid)
            return;
        if (Math.Abs(viewport.ActualWidth - wrapWidth) > .1)
        {
            wrapWidth = viewport.ActualWidth;
            Heights = new RowHeightIndex(indices.Count, 72);
            measured.Clear();
            changed = true;
        }

        bool aligned = false;
        foreach (var child in panel.Children)
        {
            if (child is not ListBoxItem { DataContext: VariableRowsPage.Row row, ActualHeight: > 0 } item ||
                !item.IsArrangeValid)
                continue;
            if (measured.Add(row.Index) || Heights[row.Index] != item.ActualHeight)
            {
                Heights[row.Index] = item.ActualHeight;
                changed = true;
            }
            if (aligned || item.TranslatePoint(default, viewport).Y + item.ActualHeight <= 0)
                continue;
            origin = Heights.Offset(row.Index) - item.TranslatePoint(default, viewport).Y;
            var endpoint = ExplorerWindow.Descendants(item).FirstOrDefault(x => Links.GetId(x) == row.Id);
            if (endpoint != null)
                rightInset = viewport.ActualWidth - endpoint.TranslatePoint(new Point(endpoint.ActualWidth, 0), viewport).X;
            aligned = true;
        }
        if (changed)
            Links.Refresh(host);
    }

    public bool IsCollapsed(string groupId) => false;

    public OffscreenEndpoint? Locate(string id, string? port)
    {
        if (port != "out" || !indices.TryGetValue(id, out int index) ||
            viewport == null || !host.IsAncestorOf(viewport) || viewport.ActualHeight <= 0)
            return null;
        var center = Heights.Offset(index) + Heights[index] * .5 - origin;
        if (center >= 0 && center <= viewport.ActualHeight)
            return null;
        var edge = new Point(viewport.ActualWidth - rightInset, center < 0 ? 0 : viewport.ActualHeight);
        return new OffscreenEndpoint(viewport.TranslatePoint(edge, host), Dock.Right);
    }
}
