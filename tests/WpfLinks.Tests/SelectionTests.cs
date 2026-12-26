// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using Xunit;

namespace WpfLinks.Tests;

public partial class WindowTests
{
    [Fact]
    public Task ClearsASelectionRemovedWhileUnloaded() => WithWindow(decorator =>
    {
        var host = new Grid();
        var links = new ObservableCollection<Link> { new("a", "b") };
        Links.SetConnections(host, links);
        decorator.Child = host;
        DrainDispatcher();
        Links.SetSelectedLink(host, links[0]);
        decorator.Child = null;
        DrainDispatcher();
        links.Clear();
        decorator.Child = host;
        DrainDispatcher();
        Assert.Null(Links.GetSelectedLink(host));
    });

    [Fact]
    public Task SelectsTheCurveWithoutConsumingControlInput() => WithWindow(decorator =>
    {
        var host = new Canvas { Background = Brushes.Transparent };
        var first = new BareEndpoint();
        var second = new BareEndpoint();
        Place(host, first, "first", 10, 10);
        Place(host, second, "second", 245, 170);
        Links.SetPorts(first, [new Port { Id = "out" }]);
        Links.SetPorts(second, [new Port { Id = "in", Side = Dock.Left }]);
        var link = new Link("first", "second") { SourcePort = "out", TargetPort = "in" };
        var model = new SelectionModel();
        var links = new ObservableCollection<Link> { link };
        Links.SetConnections(host, links);
        host.SetBinding(Links.SelectedLinkProperty, new Binding(nameof(SelectionModel.Current)) { Source = model });
        decorator.Child = host;
        var overlay = GetAdorner(host);
        var route = Assert.IsType<LinkRoute>(overlay.RouteAt(0));
        var onCurve = route.At(.25);
        var chord = route.Start + (route.End - route.Start) * .25;
        Assert.Null(Links.HitTest(host, chord));
        Assert.Same(link, Links.HitTest(host, onCurve));
        var session = Assert.IsType<LinkSession>(Links.Session(host));
        Assert.True(session.SelectAt(onCurve));
        DrainDispatcher();
        Assert.Same(link, model.Current);
        Assert.True(BindingOperations.IsDataBound(host, Links.SelectedLinkProperty));

        var editor = new TextBox { Width = 70, Height = 40, Text = "Edit" };
        Canvas.SetLeft(editor, onCurve.X - 30);
        Canvas.SetTop(editor, onCurve.Y - 20);
        host.Children.Add(editor);
        DrainDispatcher();
        Assert.Null(Links.HitTest(host, onCurve));
        Assert.False(session.SelectAt(onCurve));
        Assert.Same(link, Links.GetSelectedLink(host));
        host.Children.Remove(editor);
        DrainDispatcher();
        Assert.True(Links.DeleteSelected(host));
        DrainDispatcher();
        Assert.Empty(links);
        Assert.Null(model.Current);
        Assert.False(Links.DeleteSelected(host));
        Assert.Null(Links.HitTest(host, onCurve));
    });

    [Fact]
    public Task DeletesTheSelectedInstanceEvenForEqualRecords() => WithWindow(decorator =>
    {
        var host = new Canvas { Background = Brushes.White };
        Place(host, new BareEndpoint(), "a", 20, 20);
        Place(host, new BareEndpoint(), "b", 220, 20);
        var first = new Link("a", "b");
        var second = first with { };
        var links = new ObservableCollection<Link> { first, second };
        Links.SetConnections(host, links);
        decorator.Child = host;
        var overlay = GetAdorner(host);
        var point = overlay.RouteAt(1)!.Value.At(.5);
        var session = Links.Session(host)!;
        Assert.Same(second, Links.HitTest(host, point));
        Links.SetIsSelectionEnabled(host, false);
        Assert.False(session.SelectAt(point));
        Links.SetIsSelectionEnabled(host, true);
        Assert.True(session.SelectAt(point));
        Assert.True(Links.DeleteSelected(host));
        Assert.Same(first, Assert.Single(links));
        Links.SetSelectedLink(host, first);
        links.Clear();
        Assert.Null(Links.GetSelectedLink(host));
        links.Add(first);
        Links.SetSelectedLink(host, first);
        Links.SetConnections(host, [second]);
        Assert.Null(Links.GetSelectedLink(host));
    });

    private sealed class SelectionModel
    {
        public Link? Current { get; set; }
    }
}
