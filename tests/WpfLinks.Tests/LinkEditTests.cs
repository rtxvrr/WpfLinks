// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Xunit;

namespace WpfLinks.Tests;

public partial class WindowTests
{
    [Theory]
    [InlineData(LinkEditKind.Create)]
    [InlineData(LinkEditKind.Delete)]
    [InlineData(LinkEditKind.Reconnect)]
    public Task CommandsOwnExactlyOneEdit(LinkEditKind kind) => WithEditHost((host, links) =>
    {
        var old = new Link("a", "b");
        var proposal = old with { Target = "c" };
        links.Add(old);
        Links.SetSelectedLink(host, old);
        var changes = new List<NotifyCollectionChangedAction>();
        links.CollectionChanged += (_, e) => changes.Add(e.Action);
        var command = new EditCommand { Apply = edit => Assert.True(edit.ApplyTo(links)) };
        Links.SetCreateCommand(host, command);
        Links.SetReconnectCommand(host, command);
        Links.SetDeleteCommand(host, command);

        LinkValidation Submit() => kind switch
        {
            LinkEditKind.Create => Links.Create(host, proposal),
            LinkEditKind.Delete => Links.Remove(host, old),
            _ => Links.Reconnect(host, old, proposal)
        };

        Assert.Equal("command-disabled", Submit().Code);
        Assert.Empty(changes);
        Assert.Equal(1, command.Queries);
        Assert.Equal(0, command.Executions);
        Assert.Same(old, Links.GetSelectedLink(host));
        command.Enabled = true;
        Assert.Same(LinkValidation.Allowed, Submit());
        Assert.Same(LinkValidation.Allowed, Links.GetLastResult(host));
        Assert.Equal(2, command.Queries);
        Assert.Equal(1, command.Executions);
        Assert.Equal(kind, command.Edit!.Kind);
        Assert.Equal(kind == LinkEditKind.Create ? 1 : 0, command.Edit.Index);
        Assert.Equal(kind switch
        {
            LinkEditKind.Create => NotifyCollectionChangedAction.Add,
            LinkEditKind.Delete => NotifyCollectionChangedAction.Remove,
            _ => NotifyCollectionChangedAction.Replace
        }, Assert.Single(changes));
        Assert.False(command.Edit.ApplyTo(links));
        Assert.Same(kind == LinkEditKind.Create ? old : kind == LinkEditKind.Delete ? null : proposal,
            Links.GetSelectedLink(host));
    });

    [Fact]
    public Task NeverFallsBackToDirectWritesWhenACommandDefersItsEdit() => WithEditHost((host, links) =>
    {
        var command = new EditCommand { Enabled = true };
        Links.SetCreateCommand(host, command);
        var proposal = new Link("a", "b");
        Assert.True(Links.Create(host, proposal).IsAllowed);
        Assert.Empty(links);
        Assert.Equal(1, command.Executions);
        Assert.Same(proposal, command.Edit!.Proposed);
        Assert.True(command.Edit.ApplyTo(links));
        Assert.Same(proposal, Assert.Single(links));
    });

    [Fact]
    public Task UsesReferenceIdentityAndChecksIdsSeparatelyFromPairs() => WithEditHost((host, links) =>
    {
        var forward = new Link("a", "b");
        var reverse = new Link("b", "a");
        Assert.True(Links.Create(host, forward).IsAllowed);
        Assert.Equal("duplicate", Links.Create(host, reverse).Code);
        Links.SetUniqueness(host, LinkUniqueness.Directed);
        Assert.True(Links.Create(host, reverse).IsAllowed);
        Assert.Equal("duplicate", Links.Create(host, forward with { }).Code);
        Links.SetUniqueness(host, LinkUniqueness.Parallel);
        var equal = forward with { };
        Assert.True(Links.Create(host, equal).IsAllowed);
        Assert.Equal("duplicate", Links.Create(host, equal).Code);
        Links.SetSelectedLink(host, forward);
        Assert.True(Links.Remove(host, equal).IsAllowed);
        Assert.Same(forward, Links.GetSelectedLink(host));
        Assert.Same(forward, links[0]);
        Assert.Same(reverse, links[1]);
        var named = new Link("a", "c") { Id = "wire" };
        Assert.True(Links.Create(host, named).IsAllowed);
        Assert.Equal("duplicate-id", Links.Create(host, new Link("b", "d") { Id = "wire" }).Code);
        var moved = named with { Target = "d" };
        Assert.True(Links.Reconnect(host, named, moved).IsAllowed);
        Assert.Same(moved, links[2]);
        Assert.Same(moved, Links.GetSelectedLink(host));
        Assert.Equal("missing-original", Links.Reconnect(host, named, moved).Code);
        Assert.Equal("missing-original", Links.Remove(host, moved with { }).Code);
    });

    [Fact]
    public Task ReplacesOneOccupantAndRejectsTwoIndependentChanges() => WithEditHost((host, links) =>
    {
        var old = new Link("a", "sink") { TargetPort = "in", Id = "wire" };
        var other = new Link("source", "b") { SourcePort = "out" };
        links.Add(old);
        links.Add(other);
        var replacement = old with { Source = "new" };
        var both = replacement with { Source = "source", SourcePort = "out" };
        Links.SetPortRules(host, (id, port) => port == "in" ? new PortRule(capacity: 1) : null);
        Assert.Equal("capacity", Links.Create(host, replacement).Code);
        var replace = new PortRule(capacity: 1, overflow: PortOverflow.Replace);
        Links.SetPortRules(host, (_, port) => port == null ? null : replace);
        Assert.Equal("capacity", Links.Create(host, both).Code);
        Assert.Same(old, links[0]);
        Assert.Same(other, links[1]);
        LinkEdit? proposed = null;
        Links.SetValidator(host, edit => { proposed = edit; return LinkValidation.Allowed; });
        var changes = new List<NotifyCollectionChangedAction>();
        links.CollectionChanged += (_, e) => changes.Add(e.Action);
        Assert.True(Links.Create(host, replacement).IsAllowed);
        Assert.Equal(LinkEditKind.Create, proposed!.Kind);
        Assert.Same(old, proposed.Original);
        Assert.Equal(0, proposed.Index);
        Assert.Same(replacement, links[0]);
        Assert.Same(other, links[1]);
        Assert.Equal(NotifyCollectionChangedAction.Replace, Assert.Single(changes));
        Assert.Equal("capacity", Links.Reconnect(host, replacement, both).Code);
        Assert.Single(changes);
        Links.SetPortRules(host, null);
        Assert.Equal(2, links.Count);
    });

    [Fact]
    public Task SharesPortRulesBetweenHintsAndFinalValidation() => WithEditHost((host, links) =>
    {
        var input = new PortRule(PortDirection.Input, "audio", 1);
        var output = new PortRule(PortDirection.Output, "audio");
        Links.SetPortRules(host, (id, _) => id switch
        {
            "out" => output,
            "in" => input,
            "other" => new PortRule(PortDirection.Output, "video"),
            _ => null
        });
        int hints = 0, validations = 0, predicates = 0;
        Links.SetHintFilter(host, _ => { hints++; return LinkValidation.Allowed; });
        Links.SetConnectionFilter(host, _ => { predicates++; return true; });
        Links.SetValidator(host, _ => { validations++; return LinkValidation.Allowed; });
        var snapshot = new LinkHints(host, null);
        var candidate = new Link("out", "in");
        Assert.Equal("direction", snapshot.Check(new Link("in", "out")).Code);
        Assert.Equal("type", Links.Create(host, new Link("other", "in")).Code);
        for (int i = 0; i < 300; i++)
            Assert.True(snapshot.Check(candidate).IsAllowed);
        Assert.Equal(300, hints);
        Assert.Equal(0, validations);
        Assert.Equal(0, predicates);
        Assert.True(Links.Create(host, candidate).IsAllowed);
        Assert.Equal(300, hints);
        Assert.Equal(1, validations);
        Assert.Equal(1, predicates);
        Assert.Equal("capacity", Links.Create(host, new Link("another", "in")).Code);
        Assert.Same(candidate, Assert.Single(links));
        Assert.True(new LinkHints(host, candidate).Check(candidate with { Source = "new" }).IsAllowed);
    });

    [Fact]
    public Task ChecksIndexedHintsAgainstTheSinglePassPlan() => WithEditHost((host, links) =>
    {
        var first = new Link("a", "b") { SourcePort = "out", TargetPort = "in", Id = "wire" };
        var second = new Link("b", "c") { SourcePort = "other", Id = "spare" };
        links.Add(first);
        links.Add(second);
        var rule = new PortRule(capacity: 1, overflow: PortOverflow.Replace);
        Links.SetPortRules(host, (_, port) => port == null ? null : rule);
        var candidates = new[]
        {
            first, first with { }, new Link("b", "a") { SourcePort = "in", TargetPort = "out" },
            first with { Source = "new" }, first with { Target = "d", Id = "spare" },
            first with { Target = "b", TargetPort = "other" }, new Link("a", "a"), new Link("x", "y")
        };
        foreach (var mode in Enum.GetValues<LinkUniqueness>())
        {
            Links.SetUniqueness(host, mode);
            foreach (var original in new Link?[] { null, first, first with { } })
            {
                var hints = new LinkHints(host, original);
                foreach (var proposal in candidates)
                {
                    var result = LinkRules.Plan(links, original, proposal, mode, Links.GetPortRules(host), out _);
                    Assert.Equal(result.Code, hints.Check(proposal).Code);
                }
            }
        }
    });

    [Fact]
    public Task PreservesApplicationRejectionsAndStopsReentrantEdits() => WithEditHost((host, links) =>
    {
        var proposal = new Link("a", "b");
        var reason = LinkValidation.Reject("revision", "Версия изменилась");
        Links.SetValidator(host, _ => reason);
        Assert.Same(reason, Links.Create(host, proposal));
        Assert.Same(reason, Links.GetLastResult(host));
        Links.SetConnectionFilter(host, _ => false);
        Assert.Equal("filter", Links.Create(host, proposal).Code);
        Assert.Empty(links);
        Links.SetConnectionFilter(host, null);
        Links.SetValidator(host, _ =>
        {
            Assert.Equal("reentrant", Links.Create(host, new Link("b", "c")).Code);
            return LinkValidation.Allowed;
        });
        Assert.True(Links.Create(host, proposal).IsAllowed);
        Assert.Same(proposal, Assert.Single(links));
        Assert.Same(LinkValidation.Allowed, Links.GetLastResult(host));
        Links.SetValidator(host, _ => throw new InvalidOperationException());
        Assert.Throws<InvalidOperationException>(() => Links.Remove(host, proposal));
        Links.SetValidator(host, null);
        Assert.True(Links.Remove(host, proposal).IsAllowed);
    });

    [Fact]
    public Task RejectsStalePlansAfterCallbacksChangeTheCollectionOrCommand() => WithEditHost((host, links) =>
    {
        var proposal = new Link("a", "b");
        var command = new EditCommand { Enabled = true };
        Links.SetCreateCommand(host, command);
        Links.SetValidator(host, _ =>
        {
            links.Add(new Link("other", "target"));
            return LinkValidation.Allowed;
        });
        Assert.Equal("conflict", Links.Create(host, proposal).Code);
        Assert.Single(links);
        Assert.Equal(0, command.Queries);
        Links.SetValidator(host, null);
        command.Query = () => Links.SetCreateCommand(host, null);
        Assert.Equal("conflict", Links.Create(host, proposal).Code);
        Assert.Equal(1, command.Queries);
        Assert.Equal(0, command.Executions);
        Links.SetValidator(host, _ =>
        {
            Links.SetConnections(host, []);
            return LinkValidation.Allowed;
        });
        Assert.Equal("conflict", Links.Create(host, proposal).Code);
        Assert.Empty(Links.GetConnections(host)!);
    });

    private static Task WithEditHost(Action<FrameworkElement, ObservableCollection<Link>> test)
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                var host = new Grid();
                var links = new ObservableCollection<Link>();
                Links.SetConnections(host, links);
                test(host, links);
                completion.SetResult();
            }
            catch (Exception error)
            {
                completion.SetException(error);
            }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return completion.Task;
    }

    private sealed class EditCommand : ICommand
    {
        internal bool Enabled { get; set; }
        internal int Queries { get; private set; }
        internal int Executions { get; private set; }
        internal LinkEdit? Edit { get; private set; }
        internal Action? Query { get; set; }
        internal Action<LinkEdit>? Apply { get; set; }
        public event EventHandler? CanExecuteChanged { add { } remove { } }

        public bool CanExecute(object? parameter)
        {
            Queries++;
            Edit = Assert.IsType<LinkEdit>(parameter);
            Query?.Invoke();
            return Enabled;
        }

        public void Execute(object? parameter)
        {
            Executions++;
            Assert.Same(Edit, parameter);
            Apply?.Invoke(Edit!);
        }
    }
}
