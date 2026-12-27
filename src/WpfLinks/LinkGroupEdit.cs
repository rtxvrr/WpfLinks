// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Input;

namespace WpfLinks;

/// <summary>A validated set of edits to commit as one application transaction.</summary>
public sealed class LinkGroupEdit
{
    internal LinkGroupEdit(Link[] before, List<Link> after, List<LinkEdit> edits)
    {
        Before = Array.AsReadOnly(before);
        After = after.AsReadOnly();
        Edits = edits.AsReadOnly();
    }

    /// <summary>Gets the original sequence in collection order.</summary>
    public ReadOnlyCollection<Link> Before { get; }

    /// <summary>Gets the proposed sequence with deletions omitted and replacements in place.</summary>
    public ReadOnlyCollection<Link> After { get; }

    /// <summary>Gets the changes in original collection order. Indices refer to Before.</summary>
    public ReadOnlyCollection<LinkEdit> Edits { get; }

    /// <summary>Checks instance identity and order before applying a deferred transaction.</summary>
    public bool Matches(IEnumerable<Link> current) =>
        current != null && Before.SequenceEqual(current, LinkIdentity.Instance);
}

public static partial class Links
{
    /// <summary>Identifies the command that owns a group edit.</summary>
    public static readonly DependencyProperty BatchEditCommandProperty = DependencyProperty.RegisterAttached(
        "BatchEditCommand", typeof(ICommand), typeof(Links), new PropertyMetadata(null));

    /// <summary>Gets the command that receives a validated LinkGroupEdit.</summary>
    public static ICommand? GetBatchEditCommand(FrameworkElement host) =>
        (ICommand?)host.GetValue(BatchEditCommandProperty);

    /// <summary>Sets the application command that commits the entire edit, including any undo history.</summary>
    public static void SetBatchEditCommand(FrameworkElement host, ICommand? value) =>
        host.SetValue(BatchEditCommandProperty, value);

    /// <summary>Submits one group edit. Return a replacement with the same ID, null to delete,
    /// or the original instance to skip it. The batch command owns all writes.</summary>
    public static LinkValidation EditSelected(FrameworkElement host, Func<Link, Link?> transform)
    {
        if (host == null)
            throw new ArgumentNullException(nameof(host));
        if (transform == null)
            throw new ArgumentNullException(nameof(transform));
        if ((bool)host.GetValue(EditingProperty))
            return LinkValidation.Reject("reentrant", "Another edit is already in progress on this host.");

        host.SetValue(EditingProperty, true);
        try
        {
            var result = SubmitGroup(host, transform);
            Report(host, result);
            return result;
        }
        finally
        {
            host.ClearValue(EditingProperty);
        }
    }

    private static LinkValidation SubmitGroup(FrameworkElement host, Func<Link, Link?> transform)
    {
        var links = GetConnections(host);
        if (links == null)
            return LinkRules.MissingCollection();
        var selection = GetSelectedLinks(host);
        if (selection.Count == 0)
            return LinkValidation.Reject("empty-selection", "Select at least one connection.");
        var command = GetBatchEditCommand(host);
        if (command == null)
            return LinkValidation.Reject("missing-command", "Set BatchEditCommand to commit a group edit.");

        var validator = GetValidator(host);
        var filter = GetConnectionFilter(host);
        var rules = GetPortRules(host);
        var uniqueness = GetUniqueness(host);
        bool changed = false;
        void Changed(object? sender, NotifyCollectionChangedEventArgs args) => changed = true;
        bool Conflict() => changed || !ReferenceEquals(links, GetConnections(host)) ||
            !ReferenceEquals(selection, GetSelectedLinks(host)) || !ReferenceEquals(command, GetBatchEditCommand(host)) ||
            !ReferenceEquals(validator, GetValidator(host)) || !ReferenceEquals(filter, GetConnectionFilter(host)) ||
            !ReferenceEquals(rules, GetPortRules(host)) || uniqueness != GetUniqueness(host);

        LinkGroupEdit transaction;
        links.CollectionChanged += Changed;
        try
        {
            var before = links.ToArray();
            var selected = new HashSet<Link>(selection, LinkIdentity.Instance);
            var found = new HashSet<Link>(LinkIdentity.Instance);
            var remaining = new List<Link>(before.Length);
            var after = new List<Link>(before.Length);
            var edits = new List<LinkEdit>(selection.Count);
            for (int i = 0; i < before.Length; i++)
            {
                var original = before[i];
                if (!selected.Contains(original))
                {
                    remaining.Add(original);
                    after.Add(original);
                    continue;
                }

                if (!found.Add(original))
                    return LinkValidation.Reject("ambiguous-original", "A selected instance occurs more than once.");
                var next = transform(original);
                if (Conflict())
                    return EditConflict();
                if (ReferenceEquals(original, next))
                {
                    remaining.Add(original);
                    after.Add(original);
                    continue;
                }
                if (next != null && next.Id != original.Id)
                    return LinkValidation.Reject("changed-id", "Keep each original connection ID in a group edit.");
                var kind = next == null ? LinkEditKind.Delete : LinkEditKind.Reconnect;
                edits.Add(new LinkEdit(kind, original, next, i));
                if (next != null)
                    after.Add(next);
            }
            if (selected.Count != found.Count)
                return LinkValidation.Reject("missing-original", "A selected connection is no longer present.");
            if (edits.Count == 0)
                return LinkValidation.Allowed;

            // Reserve slots only after removing all old versions. A swap can use
            // two occupied ports without evicting an unrelated record.
            var index = edits.Any(e => e.Proposed != null)
                ? new LinkHints(new ObservableCollection<Link>(remaining), null, uniqueness, rules, null)
                : null;
            foreach (var edit in edits)
            {
                if (edit.Proposed is { } proposal)
                {
                    var result = index!.Check(proposal, reserve: true);
                    if (Conflict())
                        return EditConflict();
                    if (!result.IsAllowed)
                        return result;
                    bool allowed = filter == null || filter(proposal);
                    if (Conflict())
                        return EditConflict();
                    if (!allowed)
                        return LinkValidation.Reject("filter", "The application rejected this connection.");
                }
                if (validator != null)
                {
                    var result = validator(edit);
                    if (Conflict())
                        return EditConflict();
                    if (result == null)
                        return LinkValidation.Reject("validator", "The validator returned no result.");
                    if (!result.IsAllowed)
                        return result;
                }
            }

            transaction = new LinkGroupEdit(before, after, edits);
            bool enabled = command.CanExecute(transaction);
            if (Conflict())
                return EditConflict();
            if (!enabled)
                return LinkValidation.Reject("command-disabled", "The command cannot execute this edit.");
        }
        finally
        {
            links.CollectionChanged -= Changed;
        }
        command.Execute(transaction);
        return LinkValidation.Allowed;
    }
}
