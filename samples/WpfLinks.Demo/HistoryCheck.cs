// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Windows.Controls;
using System.Windows.Media;

namespace WpfLinks.Demo;

internal static class HistoryCheck
{
    internal static void Run()
    {
        var host = new Grid();
        var links = new ObservableCollection<Link> { Route(0), Route(1) };
        var history = new EditHistory(links, link => Links.SetSelectedLink(host, link));
        Links.SetConnections(host, links);
        Links.SetCreateCommand(host, history);
        Links.SetDeleteCommand(host, history);
        Links.SetReconnectCommand(host, history);

        var states = new List<Link[]> { links.ToArray() };
        var selections = new List<(Link? Before, Link? After)>();
        int changes = 0;
        links.CollectionChanged += (_, _) => changes++;

        for (int i = 0; i < 10; i++)
        {
            int index = links.Count;
            var first = Route(2 * i + 2);
            var second = Route(2 * i + 3);
            Create(first);
            Create(second);
            Reconnect(index);
            var removed = links[index];
            Links.SetSelectedLink(host, removed);
            Require(Links.DeleteSelected(host), "Delete was refused.");
            Record(removed, null);
            Reconnect(index);
        }

        Require(changes == 50 && history.Summary.Contains("Undo 50"), "Expected 50 distinct edits.");
        for (int i = 49; i >= 0; i--)
        {
            Require(history.CanUndo, $"Missing undo at step {i}.");
            history.Undo();
            Verify(states[i], selections[i].Before);
        }
        Require(!history.CanUndo && history.CanRedo && changes == 100, "Undo did not restore the initial state.");

        for (int i = 0; i < 50; i++)
        {
            Require(history.CanRedo, $"Missing redo at step {i}.");
            history.Redo();
            Verify(states[i + 1], selections[i].After);
        }
        Require(history.CanUndo && !history.CanRedo && changes == 150, "Redo did not restore the final state.");

        history.Undo();
        var current = links[^1];
        history.IsLocked = true;
        Require(!Links.Create(host, Route(30)).IsAllowed, "A locked command created a link.");
        Require(!Links.Reconnect(host, current, current with { Target = "Other" }).IsAllowed,
            "A locked command reconnected a link.");
        Require(!Links.DeleteSelected(host), "A locked command deleted a link.");
        history.Undo();
        history.Redo();
        history.IsLocked = false;
        Require(!Links.Create(host, current with { }).IsAllowed, "A duplicate was accepted.");
        Verify(states[49], selections[49].Before);
        Require(history.CanRedo && changes == 151, "A rejected edit changed the history.");

        var branch = Route(30);
        Require(Links.Create(host, branch).IsAllowed, "A new branch was refused.");
        Require(!history.CanRedo && changes == 152, "A new edit retained the old redo branch.");
        history.Redo();
        Require(changes == 152, "Redo replayed a discarded edit.");
        history.Undo();
        Verify(states[49], null);
        Require(history.CanUndo && history.CanRedo, "Expected both stacks before a reorder.");
        links.Move(0, 1);
        Require(!history.CanUndo && !history.CanRedo, "Reordering left stale indices in history.");
        Require(Links.Create(host, branch).IsAllowed && history.CanUndo, "Could not edit after a reorder.");
        links[^1] = branch with { };
        Require(!history.CanUndo && !history.CanRedo, "External replacement retained stale references.");

        void Create(Link link)
        {
            Require(Links.Create(host, link).IsAllowed, "Create was refused.");
            Record(null, link);
        }

        void Reconnect(int index)
        {
            var original = links[index];
            var proposal = original with { Target = original.Target + " revised" };
            Require(Links.Reconnect(host, original, proposal).IsAllowed, "Reconnect was refused.");
            Require(ReferenceEquals(links[index], proposal), "Reconnect changed the order.");
            Record(original, proposal);
        }

        void Record(Link? before, Link? after)
        {
            Require(changes == states.Count, "An edit changed the collection more than once.");
            Require(ReferenceEquals(Links.GetSelectedLink(host), after), "An edit selected the wrong record.");
            states.Add(links.ToArray());
            selections.Add((before, after));
        }

        void Verify(Link[] expected, Link? selection)
        {
            Require(links.Count == expected.Length, "History changed the link count.");
            for (int i = 0; i < expected.Length; i++)
                Require(ReferenceEquals(links[i], expected[i]), $"Wrong record at index {i}.");
            Require(ReferenceEquals(Links.GetSelectedLink(host), selection), "History restored the wrong selection.");
        }
    }

    private static Link Route(int number) => new($"Feed {number}", $"Output {number}")
    {
        Id = $"route-{number}",
        SourcePort = "Out",
        TargetPort = "In",
        Shape = LinkShape.Arc,
        Thickness = 3,
        Color = Colors.Teal
    };

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
