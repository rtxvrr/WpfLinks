// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace WpfLinks;

public sealed partial class ItemLinkLayout
{
    private sealed partial class Column
    {
        private readonly record struct ViewBounds(ScrollContentPresenter Viewport, int First, int Last, double X);
        private ViewBounds? bounds;

        internal OffscreenEndpoint? Boundary(int order)
        {
            bounds ??= Measure();
            if (bounds is not { } current || order >= current.First && order <= current.Last)
                return null;
            var viewport = current.Viewport;
            if (!layout.host.IsAncestorOf(viewport))
                return null;
            var point = new Point(current.X, order < current.First ? 0 : viewport.ActualHeight);
            return new OffscreenEndpoint(viewport.TranslatePoint(point, layout.host), side);
        }

        // Order decides which edge to use. The height of an unrealized row cannot
        // change its order relative to a visible port, even when text wraps.
        private ViewBounds? Measure()
        {
            var panel = FindPanel(view);
            if (panel == null)
                return null;
            var viewport = FindViewport(panel);
            if (viewport == null || viewport.ActualHeight <= 0 || !layout.host.IsAncestorOf(viewport))
                return null;

            int first = int.MaxValue;
            int last = -1;
            double x = 0;
            Visit(panel);
            return last < 0 ? null : new ViewBounds(viewport, first, last, x);

            void Visit(DependencyObject node)
            {
                if (node is UIElement element && element.IsVisible &&
                    Links.GetId(element) is { } id && rows!.GetValueOrDefault(id) is { } row)
                {
                    var size = element.RenderSize;
                    var center = element.TranslatePoint(new Point(size.Width / 2, size.Height / 2), viewport);
                    if (center.Y >= 0 && center.Y <= viewport.ActualHeight)
                    {
                        first = Math.Min(first, row.Order);
                        last = Math.Max(last, row.Order);
                        x = element.TranslatePoint(new Point(side == Dock.Right ? size.Width : 0, size.Height / 2),
                            viewport).X;
                    }
                }
                for (int i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
                {
                    if (VisualTreeHelper.GetChild(node, i) is Visual child && child is not System.Windows.Documents.AdornerLayer)
                        Visit(child);
                }
            }
        }

        private static Panel? FindPanel(ItemsControl owner)
        {
            return Find(owner);

            Panel? Find(DependencyObject node)
            {
                if (node is Panel panel && panel.IsItemsHost && ItemsControl.GetItemsOwner(panel) == owner)
                    return panel;
                for (int i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
                {
                    if (VisualTreeHelper.GetChild(node, i) is Visual child &&
                        child is not ItemsControl && Find(child) is { } result)
                        return result;
                }
                return null;
            }
        }

        private static ScrollContentPresenter? FindViewport(Panel panel)
        {
            for (var node = VisualTreeHelper.GetParent(panel); node != null; node = VisualTreeHelper.GetParent(node))
                if (node is ScrollContentPresenter viewport)
                    return viewport;
            return null;
        }

        internal bool Scroll(string id, Row row)
        {
            pending?.Abort();
            pending = null;
            if (view is ListBox list)
            {
                // ScrollIntoView uses item equality. Prefer the verified view index
                // for applications where distinct records compare equal.
                if (!Bring(list, row))
                    list.ScrollIntoView(row.Item);
            }
#if !NET35
            else if (view is DataGrid grid)
                grid.ScrollIntoView(row.Item);
#endif
            else if (view is TreeView)
                return ScrollTree(id, row);
            else
                return Bring(view, row);
            return true;
        }

        private static bool Matches(ItemsControl owner, Row row)
        {
            if (row.Index >= owner.Items.Count)
                return false;
            var item = owner.Items[row.Index];
            return ReferenceEquals(item, row.Item) || row.Item.GetType().IsValueType && row.Item.Equals(item);
        }

        private static bool Bring(ItemsControl owner, Row row)
        {
            if (!Matches(owner, row))
                return false;
            if (owner.ItemContainerGenerator.ContainerFromIndex(row.Index) is FrameworkElement element)
            {
                element.BringIntoView();
                return true;
            }

            var panel = FindPanel(owner);
#if NET35 || NET40
            if (panel is VirtualizingStackPanel stack && stack.ScrollOwner is { } viewer && viewer.CanContentScroll)
            {
                viewer.ScrollToVerticalOffset(row.Index);
                return true;
            }
#else
            if (panel is VirtualizingPanel virtualizing)
            {
                virtualizing.BringIndexIntoViewPublic(row.Index);
                return true;
            }
#endif
            return false;
        }

        private bool ScrollTree(string id, Row target)
        {
            var path = new Stack<Row>();
            var current = target;
            path.Push(current);
            while (current.Parent is { } parent)
            {
                if (!TryFind(parent, out var item) || item == null)
                    return false;
                current = item.Value;
                path.Push(current);
            }
            return Continue(path.Count + 2);

            bool Continue(int remaining)
            {
                pending = null;
                if (!TryFind(id, out var actual) || actual != target)
                    return false;
                ItemsControl owner = view;
                foreach (var row in path)
                {
                    if (!Matches(owner, row))
                        return false;
                    if (owner.ItemContainerGenerator.ContainerFromIndex(row.Index) is not TreeViewItem node)
                    {
                        if (remaining <= 0)
                            return false;
                        // An expanded branch can acquire its item panel only on the next layout pass.
                        if (owner.IsMeasureValid && owner.IsArrangeValid && !Bring(owner, row))
                            return false;
                        pending = view.Dispatcher.BeginInvoke(DispatcherPriority.Loaded,
                            new Action(() => Continue(remaining - 1)));
                        return true;
                    }
                    owner = node;
                }
                ((TreeViewItem)owner).BringIntoView();
                return true;
            }
        }
    }
}
