// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Input;

namespace WpfLinks;

public static partial class Links
{
    private static readonly DependencyProperty EditingProperty = DependencyProperty.RegisterAttached(
        "Editing", typeof(bool), typeof(Links), new PropertyMetadata(false));

    /// <summary>Validates and submits a new connection. A configured command owns the collection edit.</summary>
    public static LinkValidation Create(FrameworkElement host, Link proposal)
    {
        if (proposal == null)
            throw new ArgumentNullException(nameof(proposal));
        return Submit(host, LinkEditKind.Create, null, proposal);
    }

    /// <summary>Submits a replacement for the exact original record. Supply the desired ID and style on the proposal.</summary>
    public static LinkValidation Reconnect(FrameworkElement host, Link original, Link proposal)
    {
        if (original == null)
            throw new ArgumentNullException(nameof(original));
        if (proposal == null)
            throw new ArgumentNullException(nameof(proposal));
        return Submit(host, LinkEditKind.Reconnect, original, proposal);
    }

    internal static LinkValidation Remove(FrameworkElement host, Link original)
    {
        if (original == null)
            throw new ArgumentNullException(nameof(original));
        return Submit(host, LinkEditKind.Delete, original, null);
    }

    private static LinkValidation Submit(FrameworkElement host, LinkEditKind kind, Link? original, Link? proposal)
    {
        if (host == null)
            throw new ArgumentNullException(nameof(host));
        if ((bool)host.GetValue(EditingProperty))
            return LinkValidation.Reject("reentrant", "Another edit is already in progress on this host.");

        host.SetValue(EditingProperty, true);
        try
        {
            var result = Apply(host, kind, original, proposal);
            Report(host, result);
            return result;
        }
        finally
        {
            host.ClearValue(EditingProperty);
        }
    }

    private static LinkValidation Apply(FrameworkElement host, LinkEditKind kind, Link? original, Link? proposal)
    {
        var links = GetConnections(host);
        if (links == null)
            return LinkValidation.Reject("missing-collection", "The host has no connection collection.");

        ICommand? Command() => kind switch
        {
            LinkEditKind.Create => GetCreateCommand(host),
            LinkEditKind.Delete => GetDeleteCommand(host),
            _ => GetReconnectCommand(host)
        };
        var command = Command();
        if (command == null && links is ILinkSource { CanWrite: false })
            return LinkValidation.Reject("read-only", "This collection needs an edit command or a record writer.");
        var session = Session(host);
        var validator = GetValidator(host);
        var filter = GetConnectionFilter(host);
        var rules = GetPortRules(host);
        var uniqueness = GetUniqueness(host);
        bool changed = false;
        void Changed(object? sender, NotifyCollectionChangedEventArgs args) => changed = true;
        bool Conflict() => changed || !ReferenceEquals(links, GetConnections(host)) ||
            !ReferenceEquals(session, Session(host)) || !ReferenceEquals(command, Command()) ||
            !ReferenceEquals(validator, GetValidator(host)) || !ReferenceEquals(filter, GetConnectionFilter(host)) ||
            !ReferenceEquals(rules, GetPortRules(host)) || uniqueness != GetUniqueness(host);

        LinkEdit edit;
        links.CollectionChanged += Changed;
        try
        {
            if (proposal != null)
            {
                var result = LinkRules.Plan(links, original, proposal, uniqueness, rules, out var planned);
                if (Conflict())
                    return EditConflict();
                if (!result.IsAllowed)
                    return result;
                edit = planned!;
                var passesFilter = filter == null || filter(proposal);
                if (Conflict())
                    return EditConflict();
                if (!passesFilter)
                    return LinkValidation.Reject("filter", "The application rejected this connection.");
            }
            else
            {
                int index = FindInstance(links, original!);
                if (index < 0)
                    return LinkValidation.Reject("missing-original", "The original connection is no longer present.");
                edit = new LinkEdit(kind, original, null, index);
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
            if (command != null)
            {
                bool enabled = command.CanExecute(edit);
                if (Conflict())
                    return EditConflict();
                if (!enabled)
                    return LinkValidation.Reject("command-disabled", "The command cannot execute this edit.");
            }
        }
        finally
        {
            links.CollectionChanged -= Changed;
        }

        // A command owns the mutation. Do not retry or apply a second change after Execute.
        if (command != null)
            command.Execute(edit);
        else if (!edit.ApplyTo(links))
            return EditConflict();

        if (ReferenceEquals(GetConnections(host), links))
        {
            if (kind == LinkEditKind.Reconnect && edit.Index < links.Count &&
                ReferenceEquals(links[edit.Index], proposal))
                UpdateSelection(host, proposal);
            else if (edit.Original != null && ReferenceEquals(GetSelectedLink(host), edit.Original) &&
                     FindInstance(links, edit.Original) < 0)
                UpdateSelection(host, null);
        }
        return LinkValidation.Allowed;
    }

    private static int FindInstance(ObservableCollection<Link> links, Link original)
    {
        for (int i = 0; i < links.Count; i++)
            if (ReferenceEquals(links[i], original))
                return i;
        return -1;
    }

    private static LinkValidation EditConflict() =>
        LinkValidation.Reject("conflict", "The connections or editing rules changed during validation.");
}
