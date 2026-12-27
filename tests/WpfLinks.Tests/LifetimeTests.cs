// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using Xunit;

namespace WpfLinks.Tests;

public partial class WindowTests
{
    [Fact]
    public Task ReleasesPreviousSessionsAcross100ReloadsAndReconnections() => WithWindow(decorator =>
    {
        var root = new Canvas();
        var host = new Canvas { Width = 320, Height = 110 };
        var other = new Canvas { Width = 320, Height = 110 };
        using var second = new DeactivationWindow { Content = new AdornerDecorator { Child = other } };
        Place(other, new BareEndpoint(), "a", 20, 40);
        Place(other, new BareEndpoint(), "b", 200, 40);
        var independent = new TrackedCollection<Link> { new("a", "b") };
        Links.SetConnections(other, independent);
        decorator.Child = root;
        second.Show();
        var otherOverlay = GetAdorner(other);
        var otherSession = Assert.IsType<LinkSession>(Links.Session(other));
        var originalRoute = otherOverlay.RouteAt(0);
        Assert.NotNull(originalRoute);
        var retired = new List<(string Name, WeakReference Reference)>();
        var publishers = new List<object>();

        Place(host, new BareEndpoint(), "b", 200, 40);
        AttachInitialLinks(host);
        root.Children.Add(host);
        for (int i = 0; i < 100; i++)
        {
            ReloadAndReconnect(root, host, i, retired, publishers);
            Assert.Same(otherSession, Links.Session(other));
            Assert.Equal(1, independent.Subscribers);
            Assert.Equal(originalRoute, otherOverlay.RouteAt(0));
        }

        // Keep the publishers alive so a forgotten subscription cannot hide in a cycle.
        AssertCollected(retired);
        GC.KeepAlive(publishers);
        ReleasePublishers(publishers, retired);
        AssertCollected(retired);
        Assert.Same(otherSession, Links.Session(other));
        independent.Clear();
        DrainDispatcher();
        Assert.Empty(Drawings(otherOverlay));
        Assert.Single(Drawings(GetAdorner(host)));
        GC.KeepAlive(root);
    });

    // Keep the first retired collection out of the stack frame that requests GC.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void AttachInitialLinks(Canvas host) =>
        Links.SetConnections(host, new TrackedCollection<Link> { new("a", "b") });

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ReloadAndReconnect(Canvas root, Canvas host, int cycle,
        List<(string Name, WeakReference Reference)> retired, List<object> publishers)
    {
        var layer = AdornerLayer.GetAdornerLayer(host);
        if (cycle != 0)
            host.Children.RemoveAt(1);
        var links = (TrackedCollection<Link>)Links.GetConnections(host)!;
        var parents = new TrackedCollection<LinkParent>();
        Links.SetParents(host, parents);
        var shift = new TranslateTransform();
        var container = new Canvas { Width = 80, Height = 100, RenderTransform = shift };
        Place(container, new BareEndpoint(), "a", 20, 40);
        host.Children.Add(container);
        var overlay = GetAdorner(host);
        Assert.Equal(1, links.Subscribers);
        Assert.Equal(1, parents.Subscribers);
        var before = overlay.RouteAt(0)!.Value;
        shift.X = 10;
        DrainDispatcher();
        Assert.Equal(before.Start.X + 10, overlay.RouteAt(0)!.Value.Start.X, 4);
        Retire("unloaded session", Links.Session(host)!);
        Retire("unloaded adorner", overlay);
        root.Children.Remove(host);
        DrainDispatcher();
        Assert.False(host.IsLoaded);
        Assert.Null(Links.Session(host));
        Assert.Null(layer.GetAdorners(host));
        Assert.Equal(0, links.Subscribers);
        Assert.Equal(0, parents.Subscribers);

        root.Children.Add(host);
        Retire("reconnected adorner", GetAdorner(host));
        Retire("reconnected session", Links.Session(host)!);
        Assert.Equal(1, links.Subscribers);
        Assert.Equal(1, parents.Subscribers);
        var replacement = new TrackedCollection<Link> { new("a", "b") };
        Links.SetConnections(host, replacement);
        Assert.Equal(0, links.Subscribers);
        Assert.Equal(1, replacement.Subscribers);
        Assert.Equal(1, parents.Subscribers);
        Links.SetParents(host, null);
        Assert.Equal(0, parents.Subscribers);
        var current = GetAdorner(host);
        var route = current.RouteAt(0);
        Assert.NotNull(route);
        Links.SetSelectedLink(host, replacement[0]);
        links.Clear();
        parents.Add(new LinkParent("a", "b"));
        Assert.Same(replacement[0], Links.GetSelectedLink(host));
        Links.SetSelectedLink(host, null);

        host.Children.Remove(container);
        container.RenderTransform = Transform.Identity;
        Place(host, new BareEndpoint(), "a", 30, 40);
        DrainDispatcher();
        shift.X = 20;
        DrainDispatcher();
        Assert.Equal(route, current.RouteAt(0));
        Retire("container", container);
        publishers.Add(links);
        publishers.Add(parents);
        publishers.Add(shift);

        void Retire(string name, object value) =>
            retired.Add(($"cycle {cycle}: {name}", new WeakReference(value)));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ReleasePublishers(List<object> publishers,
        List<(string Name, WeakReference Reference)> retired)
    {
        retired.Clear();
        for (int i = 0; i < publishers.Count; i++)
            retired.Add(($"cycle {i / 3}: {publishers[i].GetType()}", new WeakReference(publishers[i])));
        publishers.Clear();
    }

    private static void AssertCollected(List<(string Name, WeakReference Reference)> retired)
    {
        // WPF can release visual resources on a later dispatcher turn.
        for (int attempt = 0; attempt < 5; attempt++)
        {
            DrainDispatcher();
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            if (retired.All(item => !item.Reference.IsAlive))
                return;
        }
        Assert.Empty(retired.Where(item => item.Reference.IsAlive).Select(item => item.Name));
    }

    private sealed class TrackedCollection<T> : ObservableCollection<T>
    {
        internal int Subscribers { get; private set; }

        public override event NotifyCollectionChangedEventHandler? CollectionChanged
        {
            add { base.CollectionChanged += value; Subscribers++; }
            remove { base.CollectionChanged -= value; Subscribers--; }
        }
    }

    [Fact]
    [Trait("Category", "Capture")]
    public Task CancelsGestureOnWindowDeactivation() => WithWindow(_ =>
    {
        var decorator = new AdornerDecorator();
        using var window = new DeactivationWindow { Content = decorator };
        var host = new Canvas();
        var source = new BareEndpoint();
        var target = new BareEndpoint();
        Place(host, source, "a", 20, 40);
        Place(host, target, "b", 200, 40);
        var links = new ObservableCollection<Link>();
        Links.SetConnections(host, links);
        decorator.Child = host;
        window.Show();
        var overlay = GetAdorner(host);
        var session = Assert.IsType<LinkSession>(Links.Session(host));
        bool? reentered = null;
        host.GotMouseCapture += (_, _) => reentered = session.Begin(source, new Point(90, 50));
        Assert.True(session.Begin(source, new Point(140, 50)));
        Assert.False(reentered);
        Assert.Single(Lines(overlay));
        window.DeactivateForTest();
        Assert.False(host.IsMouseCaptured);
        Assert.Empty(Lines(overlay));
        session.Complete(target);
        Assert.Empty(links);

        int additions = 0;
        links.CollectionChanged += (_, e) =>
        {
            if (e.Action == NotifyCollectionChangedAction.Add)
                additions++;
        };
        Assert.True(session.Begin(source, new Point(140, 50)));
        session.Complete(target);
        Assert.Single(links);
        Assert.Equal(1, additions);
    });

    private sealed class DeactivationWindow : Window, IDisposable
    {
        internal DeactivationWindow()
        {
            ShowActivated = false;
            ShowInTaskbar = false;
            WindowStyle = WindowStyle.None;
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = Top = -10000;
            Width = 320;
            Height = 240;
            Opacity = 0;
        }

        public void Dispose() => Close();
        internal void DeactivateForTest() => OnDeactivated(EventArgs.Empty);
    }
}
