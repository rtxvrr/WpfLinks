// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using Xunit;

namespace WpfLinks.Tests;

public partial class WindowTests
{
    [Fact]
    [Trait("Category", "Capture")]
    public Task CiDragRollsBackOnDeactivationOrRejection() => WithWindow(_ =>
    {
        var host = new Canvas();
        using var window = new DeactivationWindow { Content = new AdornerDecorator { Child = host } };
        var source = AddPort(host, "source", 10, 20);
        var group = AddPort(host, "group", 240, 20);
        bool expanded = false;
        Links.SetConnections(host, []);
        Links.SetExpandOnHover(host, true);
        Links.SetGroupExpanded(host, id => id == "group" ? expanded : null);
        Links.SetGroupExpansionChanged(host, (_, value) => expanded = value);
        window.Show();
        GetAdorner(host);
        var session = Assert.IsType<LinkSession>(Links.Session(host));
        DragAssist Open()
        {
            Assert.True(session.Begin(source, new Point(50, 35), "p"));
            session.MoveTo(new Point(260, 35));
            Assert.Equal("group", Links.GetHoverGroup(host));
            var assist = Assert.IsType<DragAssist>(session.Assistance);
            assist.Tick(TimeSpan.FromMilliseconds(600));
            Assert.True(expanded);
            return assist;
        }

        var cancelled = Open();
        window.DeactivateForTest();
        cancelled.Tick(TimeSpan.FromSeconds(1));
        Assert.False(expanded);
        Assert.Null(session.Assistance);
        Assert.False(host.IsMouseCaptured);
        Open();
        Links.SetConnectionFilter(host, _ => false);
        session.Complete(group, "p");
        Assert.False(expanded);
        Assert.Empty(Links.GetConnections(host)!);
        Open();
        Links.SetConnectionFilter(host, null);
        session.Complete(group, "p");
        Assert.True(expanded);
        Assert.Single(Links.GetConnections(host)!);
        Assert.Null(session.Assistance);
    });

    [Fact]
    [Trait("Category", "Capture")]
    public Task CiDragEscapeClearsThePendingSource() => WithWindow(decorator =>
    {
        var fixture = new CiDragFixture(decorator);
        var host = fixture.Host;
        Links.SetTwoStep(host, true);
        Assert.True(Links.ChooseEndpoint(host, "source", "out"));
        Assert.False(host.IsMouseCaptured);
        var escape = new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(host),
            Environment.TickCount, Key.Escape) { RoutedEvent = Keyboard.PreviewKeyDownEvent };
        host.RaiseEvent(escape);
        Assert.True(escape.Handled);
        Assert.Null(Links.GetPendingSource(host));
        fixture.CiDragAssertUnchanged();
    });

    [Fact]
    [Trait("Category", "Capture")]
    public Task CiDragMovesBothHandlesInPlace() => WithWindow(decorator =>
    {
        var fixture = new CiDragFixture(decorator);
        var changes = new List<NotifyCollectionChangedEventArgs>();
        fixture.Records.CollectionChanged += (_, args) => changes.Add(args);

        fixture.CiDragBegin(source: true);
        fixture.Session.Complete(fixture.NewSource, "new-out");
        var moved = fixture.Records[1];
        Assert.Equal(fixture.Original with { Source = "new-source", SourcePort = "new-out" }, moved);
        Assert.Same(moved, Links.GetSelectedLink(fixture.Host));
        Assert.False(fixture.Host.IsMouseCaptured);

        fixture.CiDragBegin(source: false);
        fixture.Session.Complete(fixture.Busy, "new-in");
        var result = fixture.Records[1];
        Assert.Equal(moved with { Target = "busy", TargetPort = "new-in" }, result);
        Assert.Same(result, Links.GetSelectedLink(fixture.Host));
        Assert.False(fixture.Host.IsMouseCaptured);
        Assert.Equal(2, fixture.Records.Count);
        Assert.Same(fixture.Neighbor, fixture.Records[0]);
        Assert.Equal(2, changes.Count);
        Assert.All(changes, change =>
        {
            Assert.Equal(NotifyCollectionChangedAction.Replace, change.Action);
            Assert.Equal(1, change.OldStartingIndex);
            Assert.Equal(1, change.NewStartingIndex);
        });
    });

    [Fact]
    [Trait("Category", "Capture")]
    public Task CiDragRejectsCancelsAndLosesCaptureWithoutEditing() => WithWindow(decorator =>
    {
        var fixture = new CiDragFixture(decorator);
        var edits = new List<NotifyCollectionChangedAction>();
        fixture.Records.CollectionChanged += (_, args) => edits.Add(args.Action);
        fixture.CiDragBegin(source: false);
        Links.SetConnectionFilter(fixture.Host, _ => false);
        fixture.Session.Complete(fixture.Busy, "new-in");
        fixture.CiDragAssertUnchanged();
        Links.SetConnectionFilter(fixture.Host, null);

        fixture.CiDragBegin(source: true);
        fixture.Session.Cancel();
        fixture.Session.Complete(fixture.NewSource, "new-out");
        fixture.CiDragAssertUnchanged();

        fixture.CiDragBegin(source: false);
        fixture.Host.ReleaseMouseCapture();
        fixture.Session.Complete(fixture.Busy, "new-in");
        fixture.CiDragAssertUnchanged();
        Assert.Empty(edits);
    });

    [Fact]
    [Trait("Category", "Capture")]
    public Task CiDragRejectsMissingOrHiddenEndpoints() => WithWindow(decorator =>
    {
        foreach (bool source in new[] { true, false })
        foreach (bool remove in new[] { true, false })
        {
            var fixture = new CiDragFixture(decorator);
            fixture.CiDragBegin(source);
            if (remove)
                fixture.Host.Children.Remove(fixture.Source);
            else
                fixture.Target.Visibility = Visibility.Collapsed;
            DrainDispatcher();
            if (source)
                fixture.Session.Complete(fixture.NewSource, "new-out");
            else
                fixture.Session.Complete(fixture.Busy, "new-in");
            fixture.CiDragAssertUnchanged();
        }
    });

    [Fact]
    [Trait("Category", "Capture")]
    public Task CiDragDoesNotReplaceAnEqualRecordAfterRemoval() => WithWindow(decorator =>
    {
        var fixture = new CiDragFixture(decorator);
        fixture.CiDragBegin(source: false);
        var replacement = fixture.Original with { };
        fixture.Records.RemoveAt(1);
        fixture.Records.Add(replacement);
        fixture.Session.Complete(fixture.Busy, "new-in");
        Assert.Equal(2, fixture.Records.Count);
        Assert.Same(fixture.Neighbor, fixture.Records[0]);
        Assert.Same(replacement, fixture.Records[1]);
        Assert.Null(Links.GetSelectedLink(fixture.Host));
        Assert.False(fixture.Host.IsMouseCaptured);
    });

    [Fact]
    [Trait("Category", "Capture")]
    public Task CiDragRechecksCapacityAfterACompetingInsertion() => WithWindow(decorator =>
    {
        var fixture = new CiDragFixture(decorator);
        Links.SetPortRules(fixture.Host, (id, port) => id == "busy" ? new PortRule(capacity: 1) : null);
        fixture.CiDragBegin(source: false);
        var competing = new Link("other", "busy") { SourcePort = "out", TargetPort = "new-in" };
        fixture.Records.Add(competing);
        fixture.Session.Complete(fixture.Busy, "new-in");
        Assert.Equal(3, fixture.Records.Count);
        Assert.Same(fixture.Neighbor, fixture.Records[0]);
        Assert.Same(fixture.Original, fixture.Records[1]);
        Assert.Same(competing, fixture.Records[2]);
        Assert.Same(fixture.Original, Links.GetSelectedLink(fixture.Host));
        Assert.False(fixture.Host.IsMouseCaptured);
    });

    [Fact]
    [Trait("Category", "Capture")]
    public Task CiDragPreservesTheHiddenChildOfAReversedBundleMember() => WithWindow(decorator =>
    {
        foreach (bool source in new[] { true, false })
        {
            var host = new Canvas();
            var left = new BareEndpoint();
            var right = new BareEndpoint();
            var destination = new BareEndpoint();
            Place(host, left, "left", 10, 40);
            Place(host, right, "right", 230, 40);
            Place(host, destination, "new", 120, 160);
            Links.SetIsExpanded(left, false);
            Links.SetIsExpanded(right, false);
            Links.SetParents(host, [new("left-child", "left"), new("right-child", "right")]);
            var owner = new Link("left", "right");
            var member = new Link("right-child", "left-child")
            {
                SourcePort = "hidden-out", TargetPort = "hidden-in"
            };
            var links = new ObservableCollection<Link> { owner, member };
            Links.SetConnections(host, links);
            Links.SetBundleGroupLinks(host, true);
            Links.SetAllowReconnect(host, true);
            Links.SetSelectedLink(host, member);
            decorator.Child = host;
            var overlay = GetAdorner(host);
            Assert.Single(Lines(overlay));
            var session = Assert.IsType<LinkSession>(Links.Session(host));
            var handle = Assert.IsType<Point>(overlay.GetHandle(source));
            var opposite = Assert.IsType<Point>(overlay.GetHandle(!source));
            Assert.True(source ? handle.X > opposite.X : handle.X < opposite.X);
            Assert.True(session.BeginReconnect(source, handle));
            session.Complete(destination);
            Assert.Same(owner, links[0]);
            Assert.Equal(source ? "new" : "right-child", links[1].Source);
            Assert.Equal(source ? "left-child" : "new", links[1].Target);
            Assert.Equal(source ? null : "hidden-out", links[1].SourcePort);
            Assert.Equal(source ? "hidden-in" : null, links[1].TargetPort);
            Assert.False(host.IsMouseCaptured);
        }
    });

    private sealed class CiDragFixture
    {
        internal readonly Canvas Host = new();
        internal readonly BareEndpoint Source = new();
        internal readonly BareEndpoint Target = new();
        internal readonly BareEndpoint NewSource = new();
        internal readonly BareEndpoint Busy = new();
        internal readonly Link Neighbor = new("other", "spare") { SourcePort = "out", TargetPort = "in" };
        internal readonly Link Original = new("source", "target")
        {
            Id = "wire-17", SourcePort = "out", TargetPort = "in",
            Color = Colors.Teal, Thickness = 3.5, Shape = LinkShape.Wave
        };
        internal readonly ObservableCollection<Link> Records;
        internal readonly LinkSession Session;
        private readonly LinkAdorner overlay;

        internal CiDragFixture(AdornerDecorator decorator)
        {
            CiDragPlace(Source, "source", "out", 10, 20, Dock.Right);
            CiDragPlace(Target, "target", "in", 230, 20, Dock.Left);
            CiDragPlace(NewSource, "new-source", "new-out", 10, 90, Dock.Right);
            CiDragPlace(Busy, "busy", "new-in", 230, 90, Dock.Left);
            CiDragPlace(new BareEndpoint(), "other", "out", 10, 160, Dock.Right);
            CiDragPlace(new BareEndpoint(), "spare", "in", 230, 160, Dock.Left);
            Records = new ObservableCollection<Link> { Neighbor, Original };
            Links.SetConnections(Host, Records);
            Links.SetAllowReconnect(Host, true);
            Links.SetSelectedLink(Host, Original);
            decorator.Child = Host;
            overlay = GetAdorner(Host);
            Session = Assert.IsType<LinkSession>(Links.Session(Host));
        }

        private void CiDragPlace(BareEndpoint endpoint, string id, string port, double x, double y, Dock side)
        {
            Place(Host, endpoint, id, x, y);
            Links.SetPorts(endpoint, [new Port { Id = port, Side = side }]);
        }

        internal void CiDragBegin(bool source)
        {
            Links.Synchronize(Host);
            var handle = Assert.IsType<Point>(overlay.GetHandle(source));
            Assert.True(Session.BeginReconnect(source, handle));
            Assert.True(Host.IsMouseCaptured);
        }

        internal void CiDragAssertUnchanged()
        {
            Assert.False(Host.IsMouseCaptured);
            Assert.Equal(2, Records.Count);
            Assert.Same(Neighbor, Records[0]);
            Assert.Same(Original, Records[1]);
            Assert.Same(Original, Links.GetSelectedLink(Host));
        }
    }
}
