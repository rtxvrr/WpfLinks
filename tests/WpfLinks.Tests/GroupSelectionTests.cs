// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using Xunit;

namespace WpfLinks.Tests;

public partial class WindowTests
{
    [Fact]
    public Task DetachedCollectionCannotClearSelectionInTheNewSession() => WithWindow(decorator =>
    {
        var host = new Grid();
        var link = new Link("source", "sink").WithId("a");
        ObservableCollection<Link> old = [link];
        old.CollectionChanged += (_, _) => Links.SetConnections(host, [link]);
        Links.SetConnections(host, old);
        decorator.Child = host;
        DrainDispatcher();
        Links.SelectLinks(host, [link]);
        old.RemoveAt(0);
        Assert.Same(link, Links.GetSelectedLink(host));
        Assert.Same(link, Assert.Single(Links.GetSelectedLinks(host)));
    });

    [Fact]
    public Task RebindsByIdAndNeverByEqualEndpoints() => WithWindow(decorator =>
    {
        var host = new Grid();
        var rows = new ObservableCollection<Assignment> { new("a"), new("b") };
        using var source = new LinkSource<Assignment>(rows, item => new Link("source", "sink").WithId(item.Name));
        Links.SetConnections(host, source);
        var model = new SelectionModel();
        host.SetBinding(Links.SelectedLinkProperty, new Binding(nameof(SelectionModel.Current)) { Source = model });
        decorator.Child = host;
        DrainDispatcher();
        Links.SelectLinks(host, [source[1]]);
        source.ReplaceSource([new("b"), new("a")]);
        DrainDispatcher();
        Assert.Same(source[0], model.Current);
        Assert.True(BindingOperations.IsDataBound(host, Links.SelectedLinkProperty));
        var replacement = source[0] with { Target = "next" };
        Links.SetConnections(host, [source[1], replacement]);
        Assert.Same(replacement, Links.GetSelectedLink(host));
        Assert.True(Links.DeleteSelected(host));
        Assert.Same(source[1], Assert.Single(Links.GetConnections(host)!));
        Assert.Null(model.Current);

        Links.SetSelectedLink(host, source[1]);
        Links.SetConnections(host, [source[1] with { }, source[1] with { }]);
        Assert.Empty(Links.GetSelectedLinks(host));
        Links.SetSelectedLink(host, Links.GetConnections(host)![0]);
        Links.GetConnections(host)!.RemoveAt(0);
        Assert.Null(Links.GetSelectedLink(host));
        var again = source[1];
        Links.SetConnections(host, [again, again with { }]);
        Links.SelectLinks(host, Links.GetConnections(host)!);
        Links.SetConnections(host, [again with { }]);
        Assert.Empty(Links.GetSelectedLinks(host));
    });

    [Fact]
    public Task FollowsARecordThroughReplacementAndReload() => WithWindow(decorator =>
    {
        var host = new Grid();
        var row = new Assignment("initial");
        using var source = new LinkSource<Assignment>([row], item => new Link(item.Name, "sink").WithId("link"));
        Links.SetConnections(host, source);
        decorator.Child = host;
        DrainDispatcher();
        Links.SelectLinks(host, source);
        row.Rename("next");
        Assert.Same(source[0], Links.GetSelectedLink(host));
        Assert.Equal("next", Links.GetSelectedLink(host)!.Source);
        decorator.Child = null;
        DrainDispatcher();
        source.ReplaceSource([new("last")]);
        decorator.Child = host;
        DrainDispatcher();
        Assert.Same(source[0], Links.GetSelectedLink(host));
        Assert.Equal("last", Links.GetSelectedLink(host)!.Source);
    });

    [Fact]
    public Task KeepsOnlyUnambiguousSelectionsAcrossAReset() => WithWindow(decorator =>
    {
        var host = new Grid();
        var first = new Link("a", "b").WithId("a");
        var second = first.WithId("b");
        var third = first.WithId(null);
        Links.SetConnections(host, [first, second, third]);
        decorator.Child = host;
        DrainDispatcher();
        Links.SelectLinks(host, [third, first, second]);
        var old = Links.GetSelectedLinks(host);
        var replacement = first with { };
        Links.SetConnections(host, [third with { }, replacement, second with { }, second with { }]);
        Assert.Same(replacement, Assert.Single(Links.GetSelectedLinks(host)));
        Assert.Same(replacement, Links.GetSelectedLink(host));
        Assert.Equal(3, old.Count);
        Assert.Throws<ArgumentException>(() => Links.SelectLinks(host, [replacement, replacement]));
        Assert.Throws<ArgumentException>(() => Links.SelectLinks(host, [first]));
        Assert.Same(replacement, Links.GetSelectedLink(host));
    });

    [Fact]
    public Task TogglesSelectedPathsAndHighlightsConnectedComponents() => WithWindow(decorator =>
    {
        var host = new Canvas { Background = Brushes.Transparent };
        Place(host, new BareEndpoint(), "a", 10, 10);
        Place(host, new BareEndpoint(), "b", 130, 10);
        Place(host, new BareEndpoint(), "c", 260, 10);
        Place(host, new BareEndpoint(), "d", 10, 140);
        Place(host, new BareEndpoint(), "e", 260, 140);
        var links = new ObservableCollection<Link> { new("a", "b"), new("b", "c"), new("d", "e") };
        Links.SetConnections(host, links);
        Links.SetIsMultiSelectionEnabled(host, true);
        Links.SetHighlightChain(host, true);
        decorator.Child = host;
        var overlay = GetAdorner(host);
        var session = Links.Session(host)!;
        var first = overlay.RouteAt(0)!.Value.At(.5);
        var next = overlay.RouteAt(1)!.Value.At(.5);
        Assert.True(session.SelectAt(first));
        DrainDispatcher();
        var unrelated = (DrawingVisual)VisualTreeHelper.GetChild(overlay, 1);
        Assert.Equal(.15, unrelated.Opacity);
        Assert.True(session.SelectAt(next, toggle: true));
        DrainDispatcher();
        Assert.Equal(links.Take(2), Links.GetSelectedLinks(host));
        Assert.Same(links[1], Links.GetSelectedLink(host));
        Assert.Same(links[0], Links.HitTest(host, first));
        Assert.True(session.SelectAt(first, toggle: true));
        Assert.Same(links[1], Assert.Single(Links.GetSelectedLinks(host)));
        Links.SelectLinks(host, [links[2], links[1]]);
        DrainDispatcher();
        Assert.Equal(1, unrelated.Opacity);
        Assert.True(session.SelectAt(next));
        Assert.Same(links[1], Assert.Single(Links.GetSelectedLinks(host)));
        Links.SetSelectedLink(host, null);
        DrainDispatcher();
        Assert.Equal(1, unrelated.Opacity);

        Links.SelectLinks(host, [links[0]]);
        DrainDispatcher();
        Assert.Equal(.15, unrelated.Opacity);
        links.Add(new("c", "d"));
        DrainDispatcher();
        Assert.Equal(1, unrelated.Opacity);
        links.RemoveAt(3);
        DrainDispatcher();
        Assert.Equal(.15, unrelated.Opacity);
    });

    private sealed class GroupCommand : ICommand
    {
        public event EventHandler? CanExecuteChanged { add { } remove { } }
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) => Accept((LinkGroupEdit)parameter!);
        internal required Action<LinkGroupEdit> Accept { get; init; }
    }

    [Fact]
    public Task ValidatesTheWholeGroupBeforeOneCommand() => WithWindow(decorator =>
    {
        var host = new Grid();
        var first = new Link("a", "x").WithId("A");
        var second = new Link("b", "y").WithId("B");
        var links = new ObservableCollection<Link> { first, second };
        Links.SetConnections(host, links);
        Links.SetPortRules(host, (_, _) => new PortRule(capacity: 1));
        decorator.Child = host;
        DrainDispatcher();
        Links.SelectLinks(host, [second, first]);
        Assert.False(Links.DeleteSelected(host));
        int calls = 0;
        Links.SetBatchEditCommand(host, new GroupCommand
        {
            Accept = edit =>
            {
                Assert.True(edit.Matches(Links.GetConnections(host)!));
                Assert.Equal(new[] { 0, 1 }, edit.Edits.Select(x => x.Index));
                Links.SetConnections(host, new ObservableCollection<Link>(edit.After));
                Assert.False(edit.Matches(Links.GetConnections(host)!));
                calls++;
            }
        });
        Assert.Equal("capacity", Links.EditSelected(host, old => old with { Target = "z" }).Code);
        Assert.Equal("changed-id", Links.EditSelected(host, old => old.WithId(null)).Code);
        Links.SetValidator(host, edit => edit.Index == 1
            ? LinkValidation.Reject("locked", "Locked.") : LinkValidation.Allowed);
        Assert.False(Links.DeleteSelected(host));
        Assert.Equal(0, calls);
        Assert.Same(links, Links.GetConnections(host));
        Links.SetValidator(host, null);
        Assert.True(Links.EditSelected(host, old => old with { Target = old.Target == "x" ? "y" : "x" }).IsAllowed);
        Assert.Equal(1, calls);
        Assert.Equal(["y", "x"], Links.GetConnections(host)!.Select(x => x.Target));
        Assert.Equal(["B", "A"], Links.GetSelectedLinks(host).Select(x => x.Id));
        Assert.True(Links.DeleteSelected(host));
        Assert.Equal(2, calls);
        Assert.Empty(Links.GetConnections(host)!);
        Assert.Empty(Links.GetSelectedLinks(host));
    });

    [Fact]
    public Task DetectsCollectionChangesDuringGroupValidation() => WithWindow(_ =>
    {
        var host = new Grid();
        var links = new ObservableCollection<Link> { new("a", "b"), new("c", "d") };
        Links.SetConnections(host, links);
        Links.SelectLinks(host, links);
        Links.SetBatchEditCommand(host, new GroupCommand { Accept = _ => Assert.Fail("Unexpected execution.") });
        Links.SetValidator(host, _ =>
        {
            links.Move(0, 1);
            return LinkValidation.Allowed;
        });
        Assert.Equal("conflict", Links.EditSelected(host, _ => null).Code);
        Assert.Equal(2, links.Count);
    });

    [Fact]
    public Task UpdatesRepeatedRecordsAfterIndexChanges() => WithWindow(_ =>
    {
        var row = new Assignment("a");
        var rows = new ObservableCollection<Assignment> { row, new("b"), row };
        using var source = new LinkSource<Assignment>(rows, Map);
        row.Rename("first");
        rows.Move(0, 1);
        rows.Insert(1, new("c"));
        rows.RemoveAt(0);
        rows[0] = row;
        row.Rename("second");
        Assert.All(source, link => Assert.Equal("second", link.Source));
        bool moved = false;
        source.CollectionChanged += (_, _) =>
        {
            if (moved)
                return;
            moved = true;
            rows.Insert(0, new("new"));
        };
        row.Rename("third");
        Assert.Equal(["new", "third", "third", "third"], source.Select(x => x.Source));
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task DefersNestedChangesToRepeatedRecords(bool multipleListeners) => WithWindow(_ =>
    {
        var row = new Assignment("initial");
        using var source = new LinkSource<Assignment>([row, row], Map);
        bool changed = false;
        source.CollectionChanged += (_, _) =>
        {
            if (changed)
                return;
            changed = true;
            row.Rename("newest");
        };
        if (multipleListeners)
            source.CollectionChanged += (_, _) => { };
        row.Rename("outer");
        Assert.All(source, link => Assert.Equal("newest", link.Source));
        Assert.NotSame(source[0], source[1]);
    });

    [Fact]
    public Task UpdatesOneRecordInALargeProjection() => WithWindow(_ =>
    {
        const int size = 100000;
        var rows = new ObservableCollection<Assignment>(Enumerable.Range(0, size).Select(i => new Assignment(i.ToString())));
        using var source = new LinkSource<Assignment>(rows, Map);
        var last = rows[size - 1];
        last.Rename("warmup");
        var untouched = source[0];
        int changes = 0;
        source.CollectionChanged += (_, _) => changes++;
        var timer = Stopwatch.StartNew();
        for (int i = 0; i < 1000; i++)
            last.Rename(i.ToString());
        timer.Stop();
        Assert.Equal(1000, changes);
        Assert.Same(untouched, source[0]);
        Assert.Equal("999", source[size - 1].Source);
        output.WriteLine($"1000 updates in a projection of {size} records took {timer.Elapsed.TotalMilliseconds:F3} ms.");
    });
}
