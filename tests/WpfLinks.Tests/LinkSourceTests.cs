// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Controls;
using Xunit;

namespace WpfLinks.Tests;

public partial class WindowTests
{
    private sealed class Assignment(string name) : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;
        internal string Name { get; private set; } = name;
        internal void Rename(string value)
        {
            Name = value;
            PropertyChanged?.Invoke(this, new(nameof(Name)));
        }
    }

    private static Link Map(Assignment record) => new Link(record.Name, "target").WithPorts("out", "in");

    [Fact]
    public Task MirrorsSourceEventsOnlyOnceAndPreservesEditIdentity() => WithWindow(_ =>
    {
        var row = new Assignment("a");
        ObservableCollection<Assignment> rows = [row, new("b")];
        using var source = new LinkSource<Assignment>(rows, Map, (link, _) => new Assignment(link.Source));
        var host = new Grid();
        Links.SetConnections(host, source);
        var changes = new List<NotifyCollectionChangedAction>();
        source.CollectionChanged += (_, e) => changes.Add(e.Action);
        row.Rename("first");
        rows[1] = new("second");
        rows.Move(1, 0);
        var request = new Link("third", "target").WithPorts("out", "in");
        Assert.True(Links.Create(host, request).IsAllowed);
        Assert.Same(request, source[2]);
        var changed = request with { Source = "fourth" };
        Assert.True(Links.Reconnect(host, request, changed).IsAllowed);
        Assert.Same(changed, source[2]);
        Assert.Equal("fourth", rows[2].Name);
        Assert.True(Links.DeleteSelected(host));
        Assert.Equal(new[] { "second", "first" }, rows.Select(x => x.Name));
        Assert.Equal(new[] { NotifyCollectionChangedAction.Replace, NotifyCollectionChangedAction.Replace,
            NotifyCollectionChangedAction.Move, NotifyCollectionChangedAction.Add,
            NotifyCollectionChangedAction.Replace, NotifyCollectionChangedAction.Remove }, changes);
        Assert.Throws<InvalidOperationException>(() => source.Add(new("inconsistent", "other")));
        Assert.Equal(2, rows.Count);
        rows.Clear();
        row.Rename("detached");
        Assert.Empty(source);
        Assert.Equal(7, changes.Count);
    });

    [Fact]
    public Task DetachesOldRecordsAndSupportsRepeatedOccurrences() => WithWindow(_ =>
    {
        var item = new Assignment("new");
        var rows = new ObservableCollection<Assignment> { item, item };
        using var source = new LinkSource<Assignment>([], Map);
        var retired = SwapSources(source, rows);
        for (int i = 0; i < 4 && retired.Any(w => w.IsAlive); i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }
        Assert.All(retired, w => Assert.False(w.IsAlive));
        var host = new Grid();
        Links.SetConnections(host, source);
        Assert.Equal("read-only", Links.Create(host, new("x", "y")).Code);
        int notifications = 0;
        source.CollectionChanged += (_, _) => notifications++;
        item.Rename("updated");
        Assert.Equal(2, notifications);
        Assert.NotSame(source[0], source[1]);
        rows.RemoveAt(0);
        item.Rename("single");
        Assert.Equal(4, notifications);
        Assert.Equal("single", source[0].Source);
        source.Dispose();
        rows.Clear();
        item.Rename("old");
        Assert.Equal(5, notifications);
        Assert.Empty(source);
    });

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference[] SwapSources(LinkSource<Assignment> links, ObservableCollection<Assignment> current)
    {
        var removed = new Assignment("before");
        var old = new ObservableCollection<Assignment> { removed };
        links.ReplaceSource(old);
        old[0] = new Assignment("replaced");
        removed.Rename("stale");
        Assert.Equal("replaced", links[0].Source);
        var refs = new WeakReference[] { new(old), new(removed), new(old[0]) };
        links.ReplaceSource(current);
        old[0].Rename("stale");
        old.Clear();
        Assert.Equal(2, links.Count);
        return refs;
    }
}
