// SPDX-License-Identifier: MPL-2.0
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using Xunit;

namespace WpfLinks.Tests;

public partial class WindowTests
{
    [Fact]
    public Task DragAssistReleasesTimerAndGroupHandlersOnStop() => WithWindow(decorator =>
    {
        var host = new Canvas();
        var header = new Expander { Header = "Group" };
        Place(host, header, "g", 10, 10);
        Links.SetExpandOnHover(host, true);
        Links.SetHoverDelay(host, TimeSpan.Zero);
        decorator.Child = host;
        DrainDispatcher();
        var reference = OpenAndCancel(host, header);
        for (int i = 0; i < 4 && reference.IsAlive; i++)
        {
            DrainDispatcher();
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }
        Assert.False(reference.IsAlive);
        GC.KeepAlive(host);
    });

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference OpenAndCancel(Canvas host, Expander header)
    {
        var assist = new DragAssist(host, _ => header, _ => { });
        assist.Move(new Point(20, 20));
        assist.Tick(TimeSpan.Zero);
        Assert.True(header.IsExpanded);
        assist.Stop(false);
        Assert.False(header.IsExpanded);
        Assert.Null(Links.GetHoverGroup(host));
        return new WeakReference(assist);
    }

    [Fact]
    public Task DragAssistWaitsForMovementAndResetsHoverOnRecycledIds() => WithWindow(decorator =>
    {
        var host = new Canvas();
        var header = new BareEndpoint();
        Place(host, header, "outer", 10, 10);
        decorator.Child = host;
        DrainDispatcher();
        var groups = new Dictionary<string, bool> { ["outer"] = false, ["inner"] = false, ["manual"] = true };
        var changes = new List<string>();
        Links.SetGroupExpanded(host, id => groups.TryGetValue(id, out var value) ? value : null);
        Links.SetGroupExpansionChanged(host, (id, value) =>
        {
            changes.Add($"{id}:{value}");
            groups[id] = value;
        });
        Assert.False(Links.GetAutoScroll(host));
        Assert.False(Links.GetExpandOnHover(host));
        Assert.Throws<ArgumentException>(() => Links.SetHoverDelay(host, TimeSpan.FromTicks(-1)));
        Links.SetHoverDelay(host, TimeSpan.FromMilliseconds(200));
        var assist = new DragAssist(host, _ => header, _ => { }, useTimer: false);
        var point = new Point(20, 20);
        assist.Move(point);
        assist.Tick(TimeSpan.FromSeconds(1));
        Assert.Empty(changes);
        Links.SetExpandOnHover(host, true);
        assist.Move(point);
        Assert.Equal("outer", Links.GetHoverGroup(host));
        assist.Tick(TimeSpan.FromMilliseconds(199));
        Links.SetId(header, "inner");
        assist.Tick(TimeSpan.FromMilliseconds(1));
        Assert.Empty(changes);
        Assert.Equal("inner", Links.GetHoverGroup(host));
        assist.Tick(TimeSpan.FromMilliseconds(200));
        Assert.True(groups["inner"]);
        Links.SetId(header, "outer");
        assist.Move(point);
        assist.Tick(TimeSpan.FromMilliseconds(200));
        Assert.True(groups["outer"]);
        Links.SetId(header, "manual");
        assist.Move(point);
        Assert.Null(Links.GetHoverGroup(host));
        assist.Stop(false);
        assist.Stop(false);
        assist.Tick(TimeSpan.FromSeconds(1));
        Assert.Equal(new[] { "inner:True", "outer:True", "outer:False", "inner:False" }, changes);
        Assert.True(groups["manual"]);
    });

    [Fact]
    public Task DragAssistPreservesBindingsAndCommittedExpansion() => WithWindow(decorator =>
    {
        var host = new Canvas();
        var outer = new Expander { Header = "Outer", Width = 100 };
        var inner = new TreeViewItem { Header = "Inner" };
        outer.Content = inner;
        Links.SetId(inner, "inner");
        Place(host, outer, "outer", 10, 10);
        var model = new CheckBox { IsChecked = false };
        outer.SetBinding(Expander.IsExpandedProperty, new Binding(nameof(CheckBox.IsChecked))
        {
            Source = model, Mode = BindingMode.TwoWay
        });
        Links.SetExpandOnHover(host, true);
        Links.SetHoverDelay(host, TimeSpan.FromMilliseconds(100));
        decorator.Child = host;
        DrainDispatcher();
        UIElement? header = outer;
        var assist = new DragAssist(host, _ => header, _ => { }, useTimer: false);
        assist.Tick(TimeSpan.FromSeconds(1));
        Assert.False(outer.IsExpanded);
        assist.Move(new Point(20, 20));
        assist.Tick(TimeSpan.FromMilliseconds(100));
        DrainDispatcher();
        Assert.True(outer.IsExpanded);
        Assert.True(model.IsChecked);
        header = inner;
        assist.Move(new Point(20, 45));
        assist.Tick(TimeSpan.FromMilliseconds(100));
        Assert.True(inner.IsExpanded);
        assist.Pause();
        Assert.Null(Links.GetHoverGroup(host));
        Assert.True(inner.IsExpanded);
        assist.Stop(false);
        DrainDispatcher();
        Assert.False(inner.IsExpanded);
        Assert.False(outer.IsExpanded);
        Assert.False(model.IsChecked);
        Assert.True(BindingOperations.IsDataBound(outer, Expander.IsExpandedProperty));

        header = outer;
        var committed = new DragAssist(host, _ => header, _ => { }, useTimer: false);
        committed.Move(new Point(20, 20));
        committed.Tick(TimeSpan.FromMilliseconds(100));
        committed.Stop(true);
        Assert.True(outer.IsExpanded);

        header = inner;
        DrainDispatcher();
        var manual = new DragAssist(host, _ => header, _ => { }, useTimer: false);
        manual.Move(new Point(20, 45));
        manual.Tick(TimeSpan.FromMilliseconds(100));
        Assert.True(inner.IsExpanded);
        inner.IsExpanded = false;
        inner.IsExpanded = true;
        manual.Stop(false);
        Assert.True(inner.IsExpanded);
    });

    [Fact]
    public Task DragAssistScrollsOnlyTheNearestViewerAndRepicksRecycledRows() => WithWindow(decorator =>
    {
        var host = new Canvas();
        var inner = Column("left");
        var other = Column("right");
        var outer = new ScrollViewer
        {
            Width = 145, Height = 150, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
            Content = new StackPanel { Children = { inner, new Border { Height = 500 } } }
        };
        host.Children.Add(outer);
        Canvas.SetLeft(other, 165);
        host.Children.Add(other);
        Links.SetAutoScroll(host, true);
        decorator.Child = host;
        DrainDispatcher();
        var points = new List<string?>();
        var assist = new DragAssist(host, _ => null, point =>
        {
            var row = host.InputHitTest(point) as UIElement;
            points.Add(row == null ? null : Links.GetId(row));
        }, useTimer: false);
        var near = new Point(50, 149);
        assist.Move(near);
        assist.Tick(TimeSpan.FromMilliseconds(179));
        DrainDispatcher();
        Assert.Equal(0, inner.VerticalOffset);
        Assert.Empty(points);
        assist.Tick(TimeSpan.FromMilliseconds(41));
        DrainDispatcher();
        var fast = inner.VerticalOffset;
        Assert.True(fast > 0);
        Assert.Equal(0, outer.VerticalOffset);
        Assert.Equal(0, other.VerticalOffset);
        var row = Assert.IsType<Border>(host.InputHitTest(near));
        Links.SetId(row, "recycled");
        assist.Tick(TimeSpan.FromMilliseconds(40));
        Assert.Equal("recycled", points.Last());
        DrainDispatcher();
        assist.Move(new Point(50, 75));
        var left = inner.VerticalOffset;
        assist.Tick(TimeSpan.FromMilliseconds(250));
        DrainDispatcher();
        Assert.Equal(left, inner.VerticalOffset);
        assist.Move(new Point(200, 125));
        assist.Tick(TimeSpan.FromMilliseconds(220));
        DrainDispatcher();
        Assert.InRange(other.VerticalOffset, 0.1, fast - 0.1);
        Assert.Equal(left, inner.VerticalOffset);
        Assert.Equal(0, outer.VerticalOffset);
        assist.Stop(false);
        var offset = other.VerticalOffset;
        var count = points.Count;
        assist.Move(new Point(200, 149));
        assist.Tick(TimeSpan.FromSeconds(1));
        DrainDispatcher();
        Assert.Equal(offset, other.VerticalOffset);
        Assert.Equal(count, points.Count);

        static ScrollViewer Column(string name)
        {
            var rows = new StackPanel();
            for (int i = 0; i < 40; i++)
            {
                var row = new Border { Background = Brushes.Transparent, Height = 20 };
                Links.SetId(row, $"{name}{i}");
                rows.Children.Add(row);
            }
            return new ScrollViewer
            {
                Width = 145, Height = 150, Content = rows, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden
            };
        }
    });
}
