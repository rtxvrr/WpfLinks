// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Xunit;

namespace WpfLinks.Tests;

public partial class WindowTests
{
    [Fact]
    public Task InspectsEachMemberAndLeavesEditorsAlone() => WithWindow(decorator =>
    {
        var host = new Canvas { Background = Brushes.White };
        Place(host, new Border { Width = 40, Height = 40 }, "left", 10, 20);
        Place(host, new Border { Width = 40, Height = 40 }, "right", 230, 20);
        var links = new ObservableCollection<Link>(Enumerable.Range(0, 20)
            .Select(i => i % 2 == 0 ? new Link("a", "b") : new Link("b", "a")));
        Links.SetConnections(host, links);
        Links.SetParents(host, [new LinkParent("a", "left"), new LinkParent("b", "right")]);
        Links.SetIsExpanded((UIElement)host.Children[0], false);
        Links.SetIsExpanded((UIElement)host.Children[1], false);
        Links.SetBundleGroupLinks(host, true);
        var picker = new TestInspectionCommand();
        Links.SetInspectCommand(host, picker);
        decorator.Child = host;
        var adorner = GetAdorner(host);
        Assert.Single(Lines(adorner));
        var point = new Point(140, 40);
        var session = Assert.IsType<LinkSession>(Links.Session(host));
        Assert.Same(links[0], Links.HitTest(host, point));
        Assert.True(session.SelectAt(point));
        Assert.Null(picker.Selection);
        Assert.True(session.SelectAt(point));
        var choices = Assert.IsType<ReadOnlyCollection<LinkCandidate>>(picker.Selection);
        Assert.Equal(20, choices.Count);
        for (int i = 0; i < choices.Count; ++i)
        {
            Assert.Null(choices[i].RemoteSource);
            Assert.Same(links[i], choices[i].Link);
            Links.SetPreviewLink(host, links[(i + 1) % links.Count]);
            Links.SetSelectedLink(host, choices[i].Link);
            Assert.Same(links[i], Links.HitTest(host, point));
        }
        Links.SetPreviewLink(host, null);
        var editor = new TextBox { Width = 120, Height = 40 };
        Canvas.SetLeft(editor, 80);
        Canvas.SetTop(editor, 20);
        host.Children.Add(editor);
        host.UpdateLayout();
        Assert.Empty(Links.InspectAt(host, point));
        Assert.False(session.SelectAt(point));
        Assert.Same(links[19], Links.GetSelectedLink(host));
    });

    [Fact]
    public Task FocusPreservesGeometryAndMatchesEveryBundledMember() => WithWindow(decorator =>
    {
        var host = new Canvas { Background = Brushes.White };
        Place(host, new Border { Width = 40, Height = 40 }, "left", 10, 20);
        Place(host, new Border { Width = 40, Height = 40 }, "right", 230, 20);
        Place(host, new Border { Width = 40, Height = 40 }, "other", 230, 150);
        var links = new ObservableCollection<Link> { new("a", "b"), new("b", "a"), new("left", "other") };
        Links.SetConnections(host, links);
        Links.SetParents(host, [new LinkParent("a", "left"), new LinkParent("b", "right")]);
        Links.SetIsExpanded(host.Children[0], false);
        Links.SetIsExpanded(host.Children[1], false);
        Links.SetBundleGroupLinks(host, true);
        decorator.Child = host;
        var layer = GetAdorner(host);
        Assert.Equal(2, Lines(layer).Length);
        var path = Links.GetPath(host, links[2]);
        double Opacity(int i) => ((DrawingVisual)VisualTreeHelper.GetChild(layer, i)).Opacity;
        int visits = 0;
        Links.SetFocusFilter(host, link => { ++visits; return ReferenceEquals(link, links[1]); });
        Assert.True(Links.IsEndpointVisible(host, "left"));
        Assert.False(Links.IsEndpointVisible(host, "a"));
        Assert.Equal(1, Opacity(0));
        Assert.Equal(.15, Opacity(1));
        Assert.Same(path, Links.GetPath(host, links[2]));
        layer.RequestRefresh();
        layer.Refresh();
        Assert.Equal(3, visits);
        Links.SetFocusFilter(host, null);
        layer.Refresh();
        Assert.Equal(1, Opacity(1));
        Assert.Same(path, Links.GetPath(host, links[2]));
    });

    private sealed class TestInspectionCommand : ICommand
    {
        internal object? Selection { get; private set; }
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) => Selection = parameter;
        public event EventHandler? CanExecuteChanged { add { } remove { } }
    }
}
