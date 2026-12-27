// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Xunit;

namespace WpfLinks.Tests;

public partial class WindowTests(ITestOutputHelper output)
{
    [Fact]
    public Task HandlesCaptureReentrancy() => WithWindow(decorator =>
    {
        var host = new Canvas();
        var start = new BareEndpoint();
        Place(host, start, "start", 10, 10);
        decorator.Child = host;
        DrainDispatcher();
        using var session = new LinkSession(host, [], decorator.AdornerLayer);
        host.GotMouseCapture += (_, _) => session.Dispose();
        Assert.False(session.Begin(start, new Point(15, 15)));
        Assert.False(host.IsMouseCaptured);
        Assert.Null(decorator.AdornerLayer.GetAdorners(host));
    });

    [Fact]
    public Task HidesOverlapsAndTracksReplacedControls() => WithWindow(decorator =>
    {
        var host = new Canvas();
        var source = new Border { Width = 80, Height = 40 };
        var target = new Border { Width = 80, Height = 40 };
        Place(host, source, "a", 0, 40);
        Place(host, target, "b", 60, 40);
        Links.SetConnections(host, [new Link("a", "b")]);
        decorator.Child = host;
        var overlay = GetAdorner(host);
        Assert.Empty(Lines(overlay));
        Canvas.SetLeft(target, 100);
        Assert.Single(Lines(overlay));
        var transform = new TranslateTransform();
        target.RenderTransform = transform;
        DrainDispatcher();
        transform.X = -40;
        DrainDispatcher();
        Assert.Empty(Drawings(overlay));
        host.Children.Remove(target);
        DrainDispatcher();
        Assert.Empty(Drawings(overlay));
        Place(host, new Border { Width = 30, Height = 20 }, "b", 190, 60);
        DrainDispatcher();
        Assert.Single(Drawings(overlay));
        var duplicate = new Border { Width = 20, Height = 20 };
        Place(host, duplicate, "b", 150, 100);
        DrainDispatcher();
        Assert.Empty(Drawings(overlay));
        host.Children.Remove(duplicate);
        DrainDispatcher();
        Assert.Single(Drawings(overlay));
        Links.SetConnections(host, null);
        Assert.Null(decorator.AdornerLayer.GetAdorners(host));
    });

    [Fact]
    public Task CancelsOnEscapeCaptureLossAndDisposal() => WithWindow(decorator =>
    {
        var host = new Canvas { Background = Brushes.White };
        var start = new BareEndpoint();
        var finish = new BareEndpoint();
        Place(host, start, "a", 20, 40);
        Place(host, finish, "b", 200, 40);
        decorator.Child = host;
        DrainDispatcher();
        var links = new ObservableCollection<Link>();
        using var session = new LinkSession(host, links, decorator.AdornerLayer);
        Assert.Equal(ModifierKeys.Shift, Links.GetModifiers(host));

        Assert.True(session.Begin(start, new Point(140, 50)));
        var adorner = GetAdorner(host);
        Assert.Single(Lines(adorner));
        var escape = new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(host),
            Environment.TickCount, Key.Escape) { RoutedEvent = Keyboard.PreviewKeyDownEvent, Source = host };
        InputManager.Current.ProcessInput(escape);
        Assert.True(escape.Handled);
        Assert.False(host.IsMouseCaptured);
        Assert.Empty(Lines(adorner));
        session.Complete(finish);
        Assert.Empty(links);

        Assert.True(session.Begin(start, new Point(100, 50)));
        host.ReleaseMouseCapture();
        session.Complete(finish);
        Assert.Empty(links);
        Assert.True(session.Begin(start, new Point(100, 50)));
        session.Dispose();
        Assert.False(host.IsMouseCaptured);
        Assert.Empty(links);
    });

    [Fact]
    public Task ResolvesFrontmostControlAndRejectsAmbiguousDrops() => WithWindow(decorator =>
    {
        var host = new Canvas { Background = Brushes.White };
        var source = new BareEndpoint();
        var target = new BareEndpoint();
        var lower = new BareEndpoint();
        Place(host, source, "a", 20, 40);
        Place(host, target, "b", 200, 40);
        Place(host, lower, "c", 200, 40);
        Panel.SetZIndex(target, 1);
        decorator.Child = host;
        DrainDispatcher();
        var links = new ObservableCollection<Link>();
        Links.SetConnections(host, links);
        var session = Assert.IsType<LinkSession>(Links.Session(host));
        var point = new Point(210, 50);
        Assert.Same(target, session.Hit(point));
        Assert.True(session.Begin(source, point));
        session.Complete(session.Hit(point));
        Assert.Equal(new Link("a", "b"), Assert.Single(links));
        Assert.False(Links.Create(host, new Link("b", "a")).IsAllowed);
        Assert.False(Links.Create(host, new Link("a", "a")).IsAllowed);
        Assert.Single(links);
        Links.SetId(lower, "b");
        links.Clear();
        Assert.True(session.Begin(source, point));
        session.Complete(target);
        Assert.Empty(links);
        Assert.Null(session.Hit(new Point(120, 45)));
        Assert.Null(session.Hit(new Point(-1, 0)));
    });

    [Fact]
    public Task MovingOneEndpointDoesNotArrangeTheHost() => WithWindow(decorator =>
    {
        var host = new CountingCanvas();
        var shift = new TranslateTransform();
        var links = new ObservableCollection<Link>();
        Place(host, new BareEndpoint(), "a", 10, 90);
        for (int i = 0; i < 200; i++)
        {
            var endpoint = new BareEndpoint();
            if (i == 0)
                endpoint.RenderTransform = shift;
            Place(host, endpoint, $"b{i}", 200, i);
            links.Add(new Link("a", $"b{i}"));
        }
        Links.SetConnections(host, links);
        decorator.Child = host;
        var adorner = GetAdorner(host);
        var before = Lines(adorner);
        Assert.Equal(200, before.Length);
        shift.X = 12;
        DrainDispatcher();
        var after = Drawings(adorner);
        Assert.NotEqual(before[0], after[0]);
        Assert.Equal(before.Skip(1), after.Skip(1));

        var count = host.Arranges;
        for (int i = 0; i < 30; i++)
        {
            shift.X = i % 20;
            adorner.Refresh();
        }
        var timer = Stopwatch.StartNew();
        for (int i = 0; i < 300; i++)
        {
            shift.X = i % 20;
            adorner.Refresh();
        }
        timer.Stop();
        Assert.Equal(19, shift.X);
        Assert.Equal(219, adorner.RouteAt(0)!.Value.End.X, 4);
        DrainDispatcher();
        Assert.Equal(count, host.Arranges);
        output.WriteLine($"200 links, 300 synchronous updates: {timer.Elapsed.TotalMilliseconds:F2} ms");
    });

    private sealed class CountingCanvas : Canvas
    {
        public int Arranges { get; private set; }

        protected override Size ArrangeOverride(Size size)
        {
            Arranges++;
            return base.ArrangeOverride(size);
        }
    }

    [Fact]
    public Task TracksSharedEndpointsAndCollectionReplacement() => WithWindow(decorator =>
    {
        var host = new Canvas { Background = Brushes.Transparent };
        var source = new BareEndpoint();
        var right = new Border { Width = 40, Height = 30 };
        Place(host, source, "source", 20, 40);
        Place(host, right, "right", 180, 40);
        Place(host, new Button { Width = 40, Height = 30 }, "below", 20, 140);
        var horizontal = new Link("source", "right");
        var vertical = new Link("source", "below");
        var original = new ObservableCollection<Link> { horizontal, vertical };
        Links.SetConnections(host, original);
        decorator.Child = host;

        var adorner = GetAdorner(host);
        Assert.False(adorner.IsHitTestVisible);
        Assert.Same(source, host.InputHitTest(new Point(40, 55)));
        var initial = Lines(adorner);
        Assert.Equal(2, initial.Length);
        var across = Assert.Single(initial, bounds => bounds.Width > bounds.Height);
        var down = Assert.Single(initial, bounds => bounds.Height > bounds.Width);

        Canvas.SetLeft(right, 210);
        var moved = Lines(adorner);
        Assert.Contains(down, moved);
        Assert.Equal(across.Right + 30, Assert.Single(moved, b => b.Width > b.Height).Right, 3);

        right.Height = 90;
        var resized = Assert.Single(Lines(adorner), b => b.Width > b.Height);
        Assert.True(resized.Bottom > across.Bottom);
        right.Height = 30;
        var translation = new TranslateTransform();
        right.RenderTransform = translation;
        translation.X = -20;
        var translated = Assert.Single(Lines(adorner), b => b.Width > b.Height);
        Assert.Equal(across.Right + 10, translated.Right, 3);

        Links.SetId(source, "renamed");
        Assert.Empty(Lines(adorner));
        Links.SetId(source, "source");
        Assert.Equal(2, Lines(adorner).Length);

        var replacement = new ObservableCollection<Link> { horizontal };
        Links.SetConnections(host, replacement);
        original.Clear();
        Assert.Equal(translated, Assert.Single(Lines(GetAdorner(host))));
        replacement.Add(vertical);
        Assert.Equal(2, Drawings(GetAdorner(host)).Length);
        replacement.Clear();
        Assert.Empty(Drawings(GetAdorner(host)));
    });

    [Fact]
    public Task HidesLinksWhileAnEndpointCenterIsOutsideTheViewport() => WithWindow(decorator =>
    {
        var content = new Canvas { Height = 400 };
        Place(content, new BareEndpoint(), "top", 20, 20);
        Place(content, new BareEndpoint(), "bottom", 140, 100);
        var scroll = new ScrollViewer
        {
            Content = content,
            Height = 160,
            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden
        };
        var host = new Grid { Children = { scroll } };
        Links.SetConnections(host, new ObservableCollection<Link> { new("top", "bottom") });
        decorator.Child = host;
        var adorner = GetAdorner(host);
        var initial = Assert.Single(Lines(adorner));

        scroll.ScrollToVerticalOffset(20);
        DrainDispatcher();
        var scrolled = Assert.Single(Lines(adorner));
        Assert.Equal(initial.Top - 20, scrolled.Top, 3);

        scroll.ScrollToVerticalOffset(40);
        DrainDispatcher();
        Assert.Empty(Lines(adorner));
        scroll.ScrollToTop();
        DrainDispatcher();
        Assert.Equal(initial, Assert.Single(Lines(adorner)));
    });

    [Fact]
    public Task ReloadsCurrentLinksAndReleasesTheDetachedHost() => WithWindow(decorator =>
    {
        var links = new ObservableCollection<Link> { new("a", "b") };
        var detached = ReloadAndDetach(decorator, links);
        DrainDispatcher();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        Assert.False(detached.IsAlive);
        GC.KeepAlive(links);
    });

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference ReloadAndDetach(AdornerDecorator decorator, ObservableCollection<Link> links)
    {
        var host = new Canvas();
        Place(host, new BareEndpoint(), "a", 20, 40);
        Place(host, new BareEndpoint(), "b", 180, 40);
        Place(host, new BareEndpoint(), "c", 20, 140);
        Links.SetConnections(host, links);
        decorator.Child = host;
        Assert.Single(Lines(GetAdorner(host)));

        decorator.Child = null;
        DrainDispatcher();
        Assert.False(host.IsLoaded);
        Assert.Null(decorator.AdornerLayer.GetAdorners(host));
        links.Add(new Link("a", "c"));
        decorator.Child = host;
        Assert.Equal(2, Lines(GetAdorner(host)).Length);
        decorator.Child = null;
        return new WeakReference(host);
    }

    private static void Place(Canvas canvas, UIElement element, string id, double x, double y)
    {
        Links.SetId(element, id);
        Canvas.SetLeft(element, x);
        Canvas.SetTop(element, y);
        canvas.Children.Add(element);
    }

    private static LinkAdorner GetAdorner(FrameworkElement host)
    {
        DrainDispatcher();
        var layer = AdornerLayer.GetAdornerLayer(host);
        var adorners = layer.GetAdorners(host) ?? [];
        return Assert.Single(adorners.OfType<LinkAdorner>());
    }

    private static Rect[] Lines(LinkAdorner adorner)
    {
        adorner.AdornedElement.UpdateLayout();
        adorner.Refresh();
        return Drawings(adorner);
    }

    private static Rect[] Drawings(LinkAdorner adorner) =>
        Enumerable.Range(0, VisualTreeHelper.GetChildrenCount(adorner))
            .Select(i => (DrawingVisual)VisualTreeHelper.GetChild(adorner, i))
            .Select(visual => visual.ContentBounds)
            .Where(bounds => !bounds.IsEmpty)
            .ToArray();

    // Let queued layout, Loaded and rendering callbacks finish before inspecting the layer.
    private static void DrainDispatcher() =>
        Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);

    private static Task WithWindow(Action<AdornerDecorator> test)
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            try
            {
                var decorator = new AdornerDecorator();
                var window = new Window
                {
                    ShowActivated = false,
                    ShowInTaskbar = false,
                    WindowStyle = WindowStyle.None,
                    WindowStartupLocation = WindowStartupLocation.Manual,
                    Left = -10000,
                    Top = -10000,
                    Width = 320,
                    Height = 240,
                    Content = decorator
                };
                try
                {
                    window.Show();
                    test(decorator);
                }
                finally
                {
                    window.Close();
                }
                completion.SetResult();
            }
            catch (Exception error)
            {
                completion.SetException(error);
            }
            finally
            {
                dispatcher.InvokeShutdown();
            }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return completion.Task;
    }

    private sealed class BareEndpoint : UIElement
    {
        protected override Size MeasureCore(Size availableSize) => new(40, 30);

        protected override void OnRender(DrawingContext drawingContext) =>
            drawingContext.DrawRectangle(Brushes.Gray, null, new Rect(RenderSize));
    }
}
