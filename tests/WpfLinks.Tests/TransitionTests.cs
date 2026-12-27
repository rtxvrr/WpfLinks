// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media;
using WpfLinks.Experimental;
using Xunit;

namespace WpfLinks.Tests;

public partial class WindowTests
{
    [Fact]
    public Task FitsTemplatesToPortsAndKeepsInputOnTheOwner() => WithWindow(decorator =>
    {
        var host = new CountingCanvas();
        var endpoint = new Button { Width = 60, Height = 40, Content = "Source" };
        var shift = new TranslateTransform();
        endpoint.RenderTransform = shift;
        var port = new Port { Id = "out", Radius = 10, Fill = Brushes.Coral };
        Links.SetPorts(endpoint, [port]);
        Place(host, endpoint, "a", 30, 40);
        Links.SetConnections(host, []);
        Links.SetPortTemplate(host, (DataTemplate)XamlReader.Parse("""
            <DataTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
                <Border Background="{Binding Fill}" />
            </DataTemplate>
            """));
        decorator.Child = host;
        var overlay = GetAdorner(host);

        var marker = Assert.Single(PortLayer(overlay).Children.OfType<DrawingVisual>());
        var presenter = Assert.Single(marker.Children.OfType<ContentPresenter>());
        Assert.False(presenter.IsHitTestVisible);
        Assert.Same(port, presenter.DataContext);
        Assert.Equal(new Size(20, 20), presenter.RenderSize);
        var border = Assert.IsType<Border>(VisualTreeHelper.GetChild(presenter, 0));
        Assert.Same(Brushes.Coral, border.Background);
        Assert.Equal(new Point(90, 60), presenter.TranslatePoint(new Point(10, 10), host));
        Assert.Same(endpoint, overlay.PickPort(new Point(90, 60), null)?.Owner);
        int arranges = host.Arranges;
        shift.X = 12;
        overlay.Refresh();
        Assert.Equal(arranges, host.Arranges);
        Assert.Equal(new Point(102, 60), presenter.TranslatePoint(new Point(10, 10), host));
        port.Fill = Brushes.RoyalBlue;
        DrainDispatcher();
        Assert.Same(Brushes.RoyalBlue, border.Background);

        port.Template = (DataTemplate)XamlReader.Parse("""
            <DataTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
                <TextBlock Text="{Binding Id}" />
            </DataTemplate>
            """);
        port.Radius = 14;
        DrainDispatcher();
        Assert.Equal(new Size(28, 28), presenter.RenderSize);
        Assert.Equal("out", Assert.IsType<TextBlock>(VisualTreeHelper.GetChild(presenter, 0)).Text);
        Links.SetHighContrast(host, true);
        overlay.EnsureFresh();
        Assert.Empty(marker.Children);
        Assert.Equal("out", overlay.PickPort(new Point(102, 60), null)?.PortId);
        Links.SetHighContrast(host, false);
        overlay.EnsureFresh();
        Assert.Single(marker.Children.OfType<ContentPresenter>());
        host.Children.Remove(endpoint);
        DrainDispatcher();
        overlay.EnsureFresh();
        Assert.DoesNotContain(marker, PortLayer(overlay).Children.Cast<Visual>());
    });

    [Fact]
    public Task KeepsTransitionIdentityAcrossImmutableReplacements() => WithWindow(decorator =>
    {
        var host = new Canvas();
        Place(host, new BareEndpoint(), "a", 10, 20);
        Place(host, new BareEndpoint(), "b", 220, 20);
        Place(host, new BareEndpoint(), "c", 220, 130);
        var original = new Link("a", "b").WithId("route");
        var links = new ObservableCollection<Link> { original };
        var overlay = MotionHost(decorator, host, links);
        TimeSpan time = default;
        overlay.MotionClock = () => time;
        var visual = Assert.IsType<DrawingVisual>(VisualTreeHelper.GetChild(overlay, 0));
        var first = overlay.RouteAt(0)!.Value;
        links[0] = original with { Shape = LinkShape.Arc };
        overlay.EnsureFresh();
        Assert.Same(visual, VisualTreeHelper.GetChild(overlay, 0));
        Assert.Equal(first, overlay.RouteAt(0));
        Assert.Empty(PortLayer(overlay).Children);
        time += TimeSpan.FromMilliseconds(100);
        overlay.AdvanceMotion();
        Assert.NotEqual(first, overlay.RouteAt(0));

        links[0] = links[0] with { Target = "c" };
        overlay.EnsureFresh();
        Assert.Single(PortLayer(overlay).Children);
        Assert.Equal(.1, visual.Opacity, 4);
        var next = overlay.RouteAt(0)!.Value;
        Assert.InRange(next.End.Y, 130, 160);
        Assert.Same(links[0], Links.HitTest(host, next.At(.5)));
        Assert.Null(Links.HitTest(host, first.At(.5)));
        Links.SetTransitionDuration(host, TimeSpan.Zero);
        overlay.EnsureFresh();
        Assert.Empty(PortLayer(overlay).Children);
        Assert.Equal(1, visual.Opacity);
    });

    [Fact]
    public Task FadesOnlyModelEditsAndKeepsPickingAndExportCurrent() => WithWindow(decorator =>
    {
        var host = new CountingCanvas();
        Place(host, new BareEndpoint(), "a", 10, 20);
        Place(host, new BareEndpoint(), "b", 220, 20);
        Place(host, new BareEndpoint(), "c", 220, 130);
        var fixedLink = new Link("a", "c");
        var added = new Link("a", "b");
        var links = new ObservableCollection<Link> { fixedLink };
        var overlay = MotionHost(decorator, host, links);
        TimeSpan time = default;
        overlay.MotionClock = () => time;
        var original = VisualTreeHelper.GetChild(overlay, 0);

        links.Insert(0, added);
        overlay.EnsureFresh();
        var visual = Assert.IsType<DrawingVisual>(VisualTreeHelper.GetChild(overlay, 0));
        Assert.Same(original, VisualTreeHelper.GetChild(overlay, 1));
        Assert.Equal(.1, visual.Opacity, 4);
        var point = overlay.RouteAt(0)!.Value.At(.5);
        Assert.Same(added, Links.HitTest(host, point));
        time = TimeSpan.FromMilliseconds(100);
        overlay.AdvanceMotion();
        Assert.Equal(.55, visual.Opacity, 4);
        Links.SetFocusFilter(host, link => ReferenceEquals(link, fixedLink));
        overlay.EnsureFresh();
        Assert.Equal(.55 * .15, visual.Opacity, 4);
        time += TimeSpan.FromMilliseconds(100);
        overlay.AdvanceMotion();
        Assert.Equal(.15, visual.Opacity, 4);
        links.RemoveAt(0);
        overlay.EnsureFresh();
        Assert.Same(original, VisualTreeHelper.GetChild(overlay, 0));
        Assert.Null(Links.HitTest(host, point));
        Assert.Single(LinkScene.Capture(host).Paths);
        var exit = Assert.Single(PortLayer(overlay).Children.OfType<DrawingVisual>());
        time += TimeSpan.FromMilliseconds(100);
        overlay.AdvanceMotion();
        Assert.Equal(.075, exit.Opacity, 4);
        time += TimeSpan.FromMilliseconds(100);
        overlay.AdvanceMotion();
        Assert.Empty(PortLayer(overlay).Children);
        links.Add(added);
        overlay.EnsureFresh();
        links.Clear();
        overlay.EnsureFresh();
        Assert.NotEmpty(PortLayer(overlay).Children);
        Links.SetConnections(host, null);
        Assert.Empty(PortLayer(overlay).Children);
    });

    [Fact]
    public Task MorphsTheActualPathAndStopsAtTheCurrentPortOnMotionChanges() => WithWindow(decorator =>
    {
        var host = new CountingCanvas();
        var shift = new TranslateTransform();
        Place(host, new BareEndpoint(), "a", 10, 20);
        Place(host, new BareEndpoint { RenderTransform = shift }, "b", 220, 20);
        var link = new Link("a", "b");
        Links.SetStyleResolver(host, _ => new LinkAppearance { Label = "Route", EndMarker = LinkMarker.Arrow });
        var overlay = MotionHost(decorator, host, [link]);
        TimeSpan time = default;
        overlay.MotionClock = () => time;
        var initial = overlay.RouteAt(0)!.Value;
        Links.SetShape(host, LinkShape.Arc);
        overlay.EnsureFresh();
        Assert.Equal(initial, overlay.RouteAt(0));
        time += TimeSpan.FromMilliseconds(100);
        overlay.AdvanceMotion();
        var current = overlay.RouteAt(0)!.Value;
        Assert.Equal(initial.Start, current.Start);
        Assert.Equal(initial.End, current.End);
        Assert.True(current.At(.5).Y > initial.At(.5).Y + 5);
        Assert.Same(link, Links.HitTest(host, current.At(.5)));
        Assert.True(Links.GetLabel(host, link)!.Value.Bounds.Contains(current.At(.5)));

        Links.SetShape(host, LinkShape.Wave);
        overlay.EnsureFresh();
        Assert.Equal(current, overlay.RouteAt(0));
        shift.Y = 30;
        overlay.EnsureFresh();
        Assert.Equal(220, overlay.RouteAt(0)!.Value.End.X);
        Assert.InRange(overlay.RouteAt(0)!.Value.End.Y, 50, 80);
        var moved = overlay.RouteAt(0);
        time += TimeSpan.FromMilliseconds(400);
        overlay.AdvanceMotion();
        Assert.Equal(moved, overlay.RouteAt(0));

        Links.SetShape(host, LinkShape.Arc);
        overlay.EnsureFresh();
        Assert.Equal(moved, overlay.RouteAt(0));
        overlay.Resources[SystemParameters.ClientAreaAnimationKey] = false;
        overlay.EnsureFresh();
        Assert.NotEqual(moved, overlay.RouteAt(0));
        var stopped = overlay.RouteAt(0);
        Links.SetShape(host, LinkShape.Wave);
        overlay.EnsureFresh();
        Assert.NotEqual(stopped, overlay.RouteAt(0));
        Assert.Throws<ArgumentException>(() => Links.SetTransitionDuration(host, TimeSpan.FromSeconds(3)));
    });

    [Fact]
    public Task IgnoresAFrameAlreadyQueuedBeforeDetach() => WithWindow(decorator =>
    {
        var host = new Canvas();
        var source = new BareEndpoint { RenderTransform = new TranslateTransform() };
        Links.SetPorts(source, [new Port { Id = "out" }]);
        Place(host, source, "a", 10, 20);
        Place(host, new BareEndpoint(), "b", 220, 20);
        var overlay = MotionHost(decorator, host, [new Link("a", "b").WithPorts("out", null)]);
        Assert.NotEmpty(PortLayer(overlay).Children);
        Links.SetShape(host, LinkShape.Wave);
        Links.SetConnections(host, null);
        Assert.Empty(PortLayer(overlay).Children);
        overlay.Refresh();
        Assert.Empty(PortLayer(overlay).Children);
    });

    [Fact]
    public Task ReleasesActiveTransitionsAndTemplatePresentersWhenUnloaded() => WithWindow(decorator =>
    {
        var links = new ObservableCollection<Link> { new("a", "b") };
        var detached = DetachMovingHost(decorator, links);
        DrainDispatcher();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        Assert.All(detached, reference => Assert.False(reference.IsAlive));
        GC.KeepAlive(links);
    });

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference[] DetachMovingHost(AdornerDecorator decorator, ObservableCollection<Link> links)
    {
        var host = new Canvas();
        var source = new BareEndpoint();
        Links.SetPorts(source, [new Port { Id = "out" }]);
        Links.SetPortTemplate(host, (DataTemplate)XamlReader.Parse("""
            <DataTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
                <Border Background="Red" />
            </DataTemplate>
            """));
        Place(host, source, "a", 10, 20);
        Place(host, new BareEndpoint(), "b", 220, 20);
        var overlay = MotionHost(decorator, host, links);
        overlay.MotionClock = () => TimeSpan.Zero;
        var marker = Assert.Single(PortLayer(overlay).Children.OfType<DrawingVisual>());
        var presenter = Assert.Single(marker.Children.OfType<ContentPresenter>());
        links.Clear();
        overlay.EnsureFresh();
        var outgoing = Assert.Single(PortLayer(overlay).Children.OfType<DrawingVisual>(), x => x != marker);
        decorator.Child = null;
        DrainDispatcher();
        Assert.Null(Links.Session(host));
        return [new(host), new(overlay), new(presenter), new(outgoing)];
    }

    private static LinkAdorner MotionHost(AdornerDecorator decorator, Canvas host, ObservableCollection<Link> links)
    {
        Links.SetConnections(host, links);
        Links.SetHighContrast(host, false);
        Links.SetTransitionDuration(host, TimeSpan.FromMilliseconds(200));
        decorator.Child = host;
        var overlay = GetAdorner(host);
        overlay.Resources[SystemParameters.ClientAreaAnimationKey] = true;
        overlay.EnsureFresh();
        return overlay;
    }

    private static DrawingVisual PortLayer(LinkAdorner overlay) => (DrawingVisual)VisualTreeHelper.GetChild(
        overlay, VisualTreeHelper.GetChildrenCount(overlay) - 1);
}
