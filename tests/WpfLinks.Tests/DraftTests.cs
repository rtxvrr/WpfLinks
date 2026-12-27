// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Xunit;

namespace WpfLinks.Tests;

public partial class WindowTests
{
    [Fact]
    public Task TwoClicksKeepModelKeysAcrossContainerReuse() => WithWindow(decorator =>
    {
        var host = new Canvas();
        var row = AddPort(host, "first", 10, 20);
        AddPort(host, "last", 240, 20);
        ObservableCollection<Link> records = [];
        Links.SetConnections(host, records);
        decorator.Child = host;
        var overlay = GetAdorner(host);
        Assert.False(Links.ChooseEndpoint(host, "first", "p"));
        Links.SetTwoStep(host, true);
        int sequence = 0;
        Links.SetNewLinkId(host, () => (++sequence).ToString());
        Links.SetEndpointExists(host, (id, port) => port == "p" && id is "first" or "last");
        Assert.False(Links.ChooseEndpoint(host, "first", "absent"));
        Assert.True(Links.ChooseEndpoint(host, "first", "p"));
        Assert.False(host.IsMouseCaptured);
        Assert.Equal("first", Links.GetPendingSource(host));
        Assert.Equal("p", Links.GetPendingPort(host));
        Links.SetId(row, "recycled");
        Links.Synchronize(host);
        Assert.Null(overlay.PreviewRoute);
        Assert.Empty(records);
        Assert.Equal(0, sequence);
        Assert.True(Links.ChooseEndpoint(host, "last", "p"));
        Assert.Equal(new Link("first", "last").WithPorts("p", "p").WithId("1"), Assert.Single(records));
        Assert.Null(Links.GetPendingSource(host));
        Assert.Null(Links.GetPendingPort(host));
    });

    [Fact]
    public Task DiscardsMissingOrCancelledSourcesWithoutWriting() => WithWindow(decorator =>
    {
        var host = new Canvas();
        var row = AddPort(host, "source", 10, 20);
        AddPort(host, "target", 240, 20);
        ObservableCollection<Link> records = [];
        Links.SetConnections(host, records);
        Links.SetTwoStep(host, true);
        bool alive = true;
        Links.SetEndpointExists(host, (id, _) => id != "source" || alive);
        decorator.Child = host;
        GetAdorner(host);

        void Check(Action stop)
        {
            Assert.True(Links.ChooseEndpoint(host, "source", "p"));
            stop();
            Links.Synchronize(host);
            Assert.Null(Links.GetPendingSource(host));
            Assert.Empty(records);
            Assert.False(host.IsMouseCaptured);
        }

        Check(() => Links.CancelEdit(host));
        Check(() => { alive = false; Links.Refresh(host); });
        alive = true;
        Check(() => Links.SetTwoStep(host, false));
        Links.SetTwoStep(host, true);
        Check(records.Clear);
        Check(() => Links.SetConnections(host, []));
        Check(() => Links.SetPorts(row, []));
        Links.SetPorts(row, [new Port { Id = "p" }]);
        Check(() => { decorator.Child = null; DrainDispatcher(); });
    });

    [Fact]
    public Task HighlightsOnlyVisiblePortsAndRechecksACompetingInsert() => WithWindow(decorator =>
    {
        var host = new Canvas();
        AddPort(host, "a", 10, 20);
        var target = AddPort(host, "b", 240, 20);
        for (int i = 2; i < 1000; i++)
            AddPort(host, $"hidden-{i}", 240, i * 40 + 300);
        ObservableCollection<Link> records = [];
        Links.SetConnections(host, records);
        Links.SetTwoStep(host, true);
        Links.SetHighlightTargets(host, true);
        Links.SetPortRules(host, (id, _) => id == "b" ? new PortRule(capacity: 1) : null);
        int hints = 0, checks = 0;
        Links.SetHintFilter(host, link =>
        {
            Assert.Equal("b", link.Target);
            hints++;
            return LinkValidation.Allowed;
        });
        Links.SetValidator(host, _ => { checks++; return LinkValidation.Allowed; });
        decorator.Child = host;
        var overlay = GetAdorner(host);
        Assert.True(Links.ChooseEndpoint(host, "a", "p"));
        Links.Synchronize(host);
        for (int i = 0; i < 300; i++)
            overlay.Hover(new PortHit(target, "p"));
        Assert.True(Links.GetTargetHint(host)?.IsAllowed);
        Assert.Equal(1, hints);
        Assert.Equal(0, checks);
        records.Add(new Link("hidden-200", "b").WithPorts("p", "p"));
        Links.Synchronize(host);
        overlay.Hover(new PortHit(target, "p"));
        Assert.Equal("capacity", Links.GetTargetHint(host)?.Code);
        Assert.False(Links.ChooseEndpoint(host, "b", "p"));
        Assert.Equal("capacity", Links.GetLastResult(host)?.Code);
        Assert.Null(Links.GetTargetHint(host));
        Assert.Single(records);
        records.Clear();
        Assert.True(Links.ChooseEndpoint(host, "a", "p"));
        Assert.True(Links.ChooseEndpoint(host, "b", "p"));
        Assert.Equal(1, checks);
    });

    [Fact]
    public Task HandlesFollowSelectionAndKeepTheOppositeBundleMember() => WithWindow(decorator =>
    {
        var host = new Canvas();
        var left = AddPort(host, "left", 10, 20);
        var right = AddPort(host, "right", 240, 20);
        Links.SetIsExpanded(left, false);
        Links.SetIsExpanded(right, false);
        Links.SetParents(host, [new("childA", "left", "p"), new("childB", "right", "p")]);
        var first = new Link("left", "right").WithPorts("p", "p");
        var second = new Link("childB", "childA").WithPorts("out", "in").WithId("member")
            .WithStyle(Colors.Firebrick, 4, LinkShape.Wave);
        ObservableCollection<Link> records = [first, second];
        Links.SetConnections(host, records);
        Links.SetBundleGroupLinks(host, true);
        Links.SetSelectedLink(host, second);
        decorator.Child = host;
        var overlay = GetAdorner(host);
        Assert.Null(overlay.GetHandle(true));
        Links.SetAllowReconnect(host, true);
        var source = Assert.IsType<Point>(overlay.GetHandle(true));
        var target = Assert.IsType<Point>(overlay.GetHandle(false));
        Assert.True(source.X > target.X);
        var draft = new LinkDraft(new("childA", "in"), second, true);
        Assert.True(overlay.StillValid(draft));
        var replacement = draft.Propose(new("another", "out"));
        Assert.Equal(second with { Source = "another" }, replacement);
        Assert.True(Links.Reconnect(host, second, replacement).IsAllowed);
        Assert.Same(replacement, Links.GetSelectedLink(host));
        Assert.Same(first, records[0]);
        Assert.Same(replacement, records[1]);
        Assert.Null(overlay.GetHandle(true));
    });

    private static BareEndpoint AddPort(Canvas host, string id, int x, int y)
    {
        var element = new BareEndpoint();
        Place(host, element, id, x, y);
        Links.SetPorts(element, [new Port { Id = "p", Side = x < 100 ? Dock.Right : Dock.Left }]);
        return element;
    }
}
