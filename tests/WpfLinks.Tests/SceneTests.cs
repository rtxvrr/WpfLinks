// SPDX-License-Identifier: MPL-2.0
using System.Windows.Controls;
using System.Windows.Media;
using WpfLinks.Experimental;
using Xunit;

namespace WpfLinks.Tests;

public partial class WindowTests
{
    [Fact]
    public Task SnapshotOmitsPrivateCaptionsAndFreezesPaths() => WithWindow(decorator =>
    {
        var host = new Canvas { Background = Brushes.White };
        Place(host, new Button { Content = "local text", Width = 60, Height = 40 }, "a", 10, 20);
        Place(host, new Border { Width = 40, Height = 40 }, "b", 230, 20);
        var visible = new Link("a", "b").WithId("do not serialize");
        var hidden = new Link("a", "c");
        Links.SetConnections(host, [visible, hidden]);
        var brush = new SolidColorBrush(Colors.Teal) { Opacity = .8 };
        Links.SetStyleResolver(host, record => new LinkAppearance
        {
            Label = ReferenceEquals(record, visible) ? "Public" : "Private", Stroke = brush,
            Thickness = 3, Dashed = true, StartMarker = LinkMarker.Ring, EndMarker = LinkMarker.Diamond
        });
        decorator.Child = host;
        _ = GetAdorner(host);
        var snapshot = LinkScene.Capture(host);
        var exported = Assert.Single(snapshot.Paths);
        Assert.Null(exported.Label);
        Assert.True(exported.Stroke.IsFrozen);
        Assert.True(exported.StartMarker!.IsFrozen);
        Assert.True(exported.EndMarker!.IsFrozen);
        Assert.True(exported.Dashed);
        Assert.Equal(3, exported.Thickness);
        int checks = 0;
        var allowed = LinkScene.Capture(host, item => { ++checks; return ReferenceEquals(item, visible); });
        Assert.Equal(1, checks);
        Assert.Equal("Public", Assert.Single(allowed.Paths).Label?.Text);
        brush.Color = Colors.Red;
        brush.Opacity = 0;
        Assert.Empty(LinkScene.Capture(host).Paths);
        Links.SetConnections(host, null);
        Assert.Equal(Colors.Teal, exported.Color);
        Assert.Equal(.8, exported.Opacity);
        Assert.Equal(host.RenderSize, snapshot.Size);
        Assert.Empty(LinkScene.Capture(host).Paths);
    });
}
