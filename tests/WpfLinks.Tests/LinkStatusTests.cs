// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using Xunit;

namespace WpfLinks.Tests;

public partial class WindowTests
{
    [Fact]
    public Task DiagnosesTheCurrentContainerAndPortWithoutReloading() => WithWindow(decorator =>
    {
        var host = new Canvas();
        var link = new Link("a", "b") { TargetPort = "input" };
        LinkStatus Status() => Links.GetStatus(host, link);
        Place(host, new BareEndpoint(), "a", 10, 30);
        Links.SetConnections(host, [link]);
        Assert.Equal(LinkStatus.InactiveHost, Status());
        decorator.Child = host;
        DrainDispatcher();
        Assert.Equal(LinkStatus.Unrealized, Status());
        Assert.Equal(LinkStatus.NotInCollection, Links.GetStatus(host, link with { }));
        var target = new BareEndpoint();
        Place(host, target, "b", 210, 30);
        DrainDispatcher();
        Assert.Equal(LinkStatus.MissingPort, Status());
        Links.SetPorts(target, [new Port { Id = "input", Side = Dock.Left }]);
        Assert.Equal(LinkStatus.Visible, Status());
        var duplicate = new BareEndpoint();
        Place(host, duplicate, "b", 200, 80);
        DrainDispatcher();
        Assert.Equal(LinkStatus.DuplicateId, Status());
        Links.SetId(duplicate, "c");
        Assert.Equal(LinkStatus.Visible, Status());
        Links.GetPorts(target)!.Add(new Port { Id = "input" });
        Assert.Equal(LinkStatus.DuplicatePort, Status());
        Links.GetPorts(target)!.RemoveAt(1);
        Assert.Equal(LinkStatus.Visible, Status());
        target.Visibility = Visibility.Collapsed;
        DrainDispatcher();
        Assert.Equal(LinkStatus.Hidden, Status());
        target.Visibility = Visibility.Visible;
        Canvas.SetTop(target, 500);
        DrainDispatcher();
        Assert.Equal(LinkStatus.Offscreen, Status());
        Links.SetShowOffscreenLinks(host, true);
        Assert.Equal(LinkStatus.Continuation, Status());
        Canvas.SetTop(target, 30);
        DrainDispatcher();
        Assert.Equal(LinkStatus.Visible, Status());
        Links.SetConnections(host, null);
        Assert.Equal(LinkStatus.InactiveHost, Status());
    });

    [Fact]
    public Task DistinguishesInvalidAncestryFromGroupProjection() => WithWindow(decorator =>
    {
        var host = new Canvas();
        var left = new BareEndpoint();
        var right = new BareEndpoint();
        Place(host, left, "left", 10, 30);
        Place(host, right, "right", 230, 30);
        Links.SetIsExpanded(left, false);
        Links.SetIsExpanded(right, false);
        var link = new Link("a", "b");
        var invalid = new Link(" ", "b");
        Links.SetConnections(host, [new("left", "right"), link, invalid]);
        Links.SetBundleGroupLinks(host, true);
        decorator.Child = host;
        DrainDispatcher();
        LinkStatus Status() => Links.GetStatus(host, link);
        Assert.Equal(LinkStatus.InvalidEndpoint, Links.GetStatus(host, invalid));
        Links.SetParents(host, [new("a", "left"), new("left", "a")]);
        Assert.Equal(LinkStatus.ParentCycle, Status());
        Links.SetParents(host, [new("a", "left"), new("a", "right")]);
        Assert.Equal(LinkStatus.InvalidParent, Status());
        Links.SetParents(host, [new("a", "left"), new("b", "left")]);
        Assert.Equal(LinkStatus.SameEndpoint, Status());
        Links.SetParents(host, [new("a", "left"), new("b", "right")]);
        Assert.Equal(LinkStatus.Bundled, Status());
        Links.SetBundleGroupLinks(host, false);
        Assert.Equal(LinkStatus.Visible, Status());
        Canvas.SetLeft(right, 15);
        DrainDispatcher();
        Assert.Equal(LinkStatus.Overlap, Status());
    });

    [Fact]
    public Task DistinguishesMissingLayerFromMissingContainers() => WithWindow(decorator =>
    {
        var window = Window.GetWindow(decorator);
        var host = new Grid();
        var link = new Link("a", "b");
        Links.SetConnections(host, [link]);
        window.Template = (ControlTemplate)XamlReader.Parse("""
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                             TargetType="Window">
                <ContentPresenter />
            </ControlTemplate>
            """);
        window.Content = host;
        DrainDispatcher();
        Assert.True(host.IsLoaded);
        Assert.Equal(LinkStatus.MissingAdornerLayer, Links.GetStatus(host, link));
    });
}
