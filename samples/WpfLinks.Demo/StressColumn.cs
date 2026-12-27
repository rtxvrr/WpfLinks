// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Controls;

namespace WpfLinks.Demo;

// Keep only visible rows in WPF. A fixed row height also gives us positions for recycled rows.
public sealed class StressColumn
{
    /// <summary>Height of a list item including the gap before the next row.</summary>
    public const double RowHeight = 40;

    private readonly ItemsControl list;
    private readonly IReadOnlyList<Group> groups;
    private readonly bool destination;
    private readonly Dictionary<string, int> indices = new(StringComparer.Ordinal);
    private ScrollViewer? viewer;
    private ScrollContentPresenter? viewport;

    internal StressColumn(ItemsControl list, IReadOnlyList<Group> groups)
    {
        this.list = list;
        this.groups = groups;
        destination = groups[0].IsDestination;
        list.Visibility = Visibility.Visible;
        Rebuild();
    }

    internal ScrollViewer Viewer =>
        viewer ??= ExplorerWindow.Descendants(list).OfType<ScrollViewer>().First();

    internal void Rebuild(bool keepOffset = false)
    {
        double offset = keepOffset ? Viewer.VerticalOffset : 0;
        var rows = new List<Entry>();
        indices.Clear();
        foreach (var group in groups)
        {
            Add(group);
            if (group.IsExpanded)
                foreach (var child in group.Children)
                    Add(child);
        }
        list.ItemsSource = rows;
        if (list.IsLoaded)
            Viewer.ScrollToVerticalOffset(offset);

        void Add(Entry entry)
        {
            indices.Add(entry.Id, rows.Count);
            rows.Add(entry);
        }
    }

    internal int RowsAway(string id)
    {
        if (!indices.TryGetValue(id, out int index))
            return 0;
        var y = index * RowHeight + 17 - Viewer.VerticalOffset;
        if (y < 0)
            return (int)Math.Floor(y / RowHeight);
        return (int)Math.Ceiling(Math.Max(0, y - Viewer.ViewportHeight) / RowHeight);
    }

    internal void Show(string id)
    {
        if (indices.TryGetValue(id, out var index))
            Viewer.ScrollToVerticalOffset(Math.Max(0, (index + .5) * RowHeight - Viewer.ViewportHeight / 2));
    }

    internal OffscreenEndpoint? Locate(FrameworkElement host, string id, string? port)
    {
        if (!indices.TryGetValue(id, out var index) || !list.IsLoaded)
            return null;
        var entry = (Entry)list.Items[index];
        if (port != (entry is Group ? "Group" : destination ? "In" : "Out"))
            return null;
        viewport ??= ExplorerWindow.Descendants(Viewer).OfType<ScrollContentPresenter>().FirstOrDefault();
        if (viewport == null || viewport.ActualHeight <= 0)
            return null;
        var rect = viewport.TransformToAncestor(host).TransformBounds(new Rect(viewport.RenderSize));
        var center = index * RowHeight + 17 - Viewer.VerticalOffset;
        if (center >= 0 && center <= rect.Height)
            return null;
        return new OffscreenEndpoint(new Point(destination ? rect.Left - 10 : rect.Right + 10,
            center < 0 ? rect.Top : rect.Bottom), destination ? Dock.Left : Dock.Right);
    }
}
