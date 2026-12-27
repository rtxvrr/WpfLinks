// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using WpfLinks.Experimental;
using Xunit;

namespace WpfLinks.Tests;

public partial class WindowTests
{
    [Fact]
    public Task RecognizesOneLogicalContactPerGestureWithoutOpeningADevice() => WithWindow(decorator =>
    {
        var host = new Canvas { Background = Brushes.White };
        var first = new Border { Width = 90, Height = 50, Background = Brushes.AliceBlue };
        var last = new Border { Width = 65, Height = 50, Background = Brushes.AliceBlue };
        Place(host, first, "A", 10, 25);
        Place(host, last, "B", 220, 25);
        Links.SetPorts(first, [new Port { Id = "out" }]);
        Links.SetPorts(last, [new Port { Id = "in", Side = Dock.Left }]);
        Links.SetConnections(host, []);
        Links.SetUniqueness(host, LinkUniqueness.Parallel);
        decorator.Child = host;
        var layer = GetAdorner(host);
        var session = Assert.IsType<LinkSession>(Links.Session(host));
        var down = new Point(115, 50);
        var up = new Point(217, 50);
        object contact = new(), other = new();
        Assert.False(session.StartContact(contact, down));
        DirectInput.SetIsEnabled(host, true);
        DirectInput.SetGripRadius(host, 10);
        Assert.False(session.StartContact(contact, down));
        DirectInput.SetGripRadius(host, 18);
        Assert.False(session.StartContact(contact, new Point(40, 50)));
        Assert.True(session.IgnoreMouse(promoted: true));
        Assert.False(session.IgnoreMouse(promoted: false));
        for (int i = 0; i < 20; ++i)
        {
            Assert.True(session.StartContact(contact, down));
            Assert.False(session.StartContact(other, down));
            Assert.False(session.EndContact(other, up));
            Assert.True(session.MoveContact(contact, up));
            layer.Refresh();
            Assert.NotNull(layer.PreviewRoute);
            Assert.True(session.EndContact(contact, up));
            Assert.False(session.EndContact(contact, up));
            Assert.Equal(i + 1, Links.GetConnections(host)!.Count);
            Assert.False(DirectInput.HasContact(host));
        }
        Assert.True(session.StartContact(contact, down));
        Links.CancelEdit(host);
        layer.Refresh();
        Assert.Null(layer.PreviewRoute);
        Assert.False(session.EndContact(contact, up));
        Links.SetTwoStep(host, true);
        Assert.True(session.StartContact(contact, down) && session.EndContact(contact, down));
        Assert.Equal("A", Links.GetPendingSource(host));
        Assert.True(session.StartContact(contact, up) && session.EndContact(contact, up));
        Assert.Equal(21, Links.GetConnections(host)!.Count);
        Assert.True(session.StartContact(contact, down));
        DirectInput.SetIsEnabled(host, false);
        Assert.False(session.IgnoreMouse(promoted: true));
        Assert.False(DirectInput.HasContact(host));
        Assert.Null(Links.GetPendingSource(host));
    });
}
