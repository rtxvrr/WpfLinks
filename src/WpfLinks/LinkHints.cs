// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;
using System.Windows;

namespace WpfLinks;

// Build once per preview snapshot. Confirmation queries just the two proposed ports.
internal sealed class LinkHints
{
    private readonly ObservableCollection<Link>? links;
    private readonly Link? original;
    private int nextIndex;
    private readonly int originalIndex = -1;
    private readonly Func<Link, LinkValidation>? filter;
    private readonly LinkUniqueness uniqueness;
    private readonly Func<string, string?, PortRule?>? rules;
    private readonly Dictionary<EndpointKey, Occupancy> slots = new Dictionary<EndpointKey, Occupancy>();
    private readonly Dictionary<Pair, int> pairs = new Dictionary<Pair, int>();
    private readonly Dictionary<string, int> ids = new Dictionary<string, int>(StringComparer.Ordinal);
    private readonly HashSet<Link>? records;

    private readonly record struct Pair(EndpointKey Source, EndpointKey Target);

    private sealed class ReferenceComparer : IEqualityComparer<Link>
    {
        public bool Equals(Link? x, Link? y) => ReferenceEquals(x, y);
        public int GetHashCode(Link value) => RuntimeHelpers.GetHashCode(value);
    }

    internal LinkHints(FrameworkElement host, Link? original)
        : this(Links.GetConnections(host), original, Links.GetUniqueness(host),
            Links.GetPortRules(host), Links.GetHintFilter(host))
    {
    }

    internal LinkHints(ObservableCollection<Link>? links, Link? original, LinkUniqueness uniqueness,
        Func<string, string?, PortRule?>? rules, Func<Link, LinkValidation>? filter)
    {
        this.links = links;
        this.original = original;
        this.filter = filter;
        this.uniqueness = uniqueness;
        this.rules = rules;
        if (uniqueness == LinkUniqueness.Parallel)
            records = new HashSet<Link>(new ReferenceComparer());
        if (links == null)
            return;

        nextIndex = links.Count;
        for (int i = 0; i < links.Count; i++)
        {
            var link = links[i];
            if (link == null)
                continue;
            if (ReferenceEquals(link, original) && originalIndex < 0)
            {
                originalIndex = i;
                continue;
            }
            Index(link, i);
        }
    }

    private void Index(Link link, int i)
    {
        records?.Add(link);
        if (link.Id != null)
            ids[link.Id] = ids.ContainsKey(link.Id) ? -2 : i;
        if (Compatibility.IsBlank(link.Source) || Compatibility.IsBlank(link.Target))
            return;
        var source = new EndpointKey(link.Source, link.SourcePort);
        var target = new EndpointKey(link.Target, link.TargetPort);
        if (rules != null)
        {
            Register(source, i);
            if (!source.Equals(target))
                Register(target, i);
        }
        if (uniqueness != LinkUniqueness.Parallel || rules != null)
            pairs.TryAdd(new Pair(source, target), i);
    }

    private void Register(EndpointKey key, int index)
    {
        slots.TryGetValue(key, out var slot);
        slot.Add(index);
        slots[key] = slot;
    }

    private int PairIndex(EndpointKey source, EndpointKey target) =>
        pairs.TryGetValue(new Pair(source, target), out int index) ? index : -1;

    internal LinkValidation Check(Link proposal, bool reserve = false)
    {
        if (links == null)
            return LinkRules.MissingCollection();
        var source = new EndpointKey(proposal.Source, proposal.SourcePort);
        var target = new EndpointKey(proposal.Target, proposal.TargetPort);
        var facts = new LinkFacts
        {
            OriginalIndex = originalIndex,
            DuplicateReference = records?.Contains(proposal) == true,
            IdIndex = proposal.Id != null && ids.TryGetValue(proposal.Id, out int owner) ? owner : -1,
            Forward = PairIndex(source, target),
            Reverse = PairIndex(target, source)
        };
        slots.TryGetValue(source, out facts.Source);
        slots.TryGetValue(target, out facts.Target);
        var result = LinkRules.Check(proposal, original, uniqueness, rules, facts, out int victim);
        if (!result.IsAllowed)
            return result;
        if (reserve && victim >= 0)
            return LinkValidation.Reject("would-replace", "A batch cannot evict an existing link.");
        if (filter != null)
            result = filter(proposal) ?? LinkValidation.Reject("hint", "The preview filter returned no result.");
        if (reserve && result.IsAllowed)
            Index(proposal, nextIndex++);
        return result;
    }
}

internal struct Occupancy
{
    internal int Count;
    internal int First;

    internal void Add(int index)
    {
        if (Count == 0)
            First = index;
        Count++;
    }
}

internal struct LinkFacts
{
    internal int OriginalIndex;
    internal int Forward;
    internal int Reverse;
    internal int IdIndex;
    internal bool DuplicateReference;
    internal Occupancy Source;
    internal Occupancy Target;
}

internal static class LinkRules
{
    internal static LinkValidation MissingCollection() =>
        LinkValidation.Reject("missing-collection", "The host has no connection collection.");

    internal static LinkValidation Plan(ObservableCollection<Link> links, Link? original, Link proposal,
        LinkUniqueness uniqueness, Func<string, string?, PortRule?>? rules, out LinkEdit? edit)
    {
        edit = null;
        var facts = new LinkFacts { OriginalIndex = -1, Forward = -1, Reverse = -1, IdIndex = -1 };
        var source = new EndpointKey(proposal.Source, proposal.SourcePort);
        var target = new EndpointKey(proposal.Target, proposal.TargetPort);
        for (int i = 0; i < links.Count; i++)
        {
            var link = links[i];
            if (link == null)
                continue;
            if (ReferenceEquals(link, original) && facts.OriginalIndex < 0)
            {
                facts.OriginalIndex = i;
                continue;
            }
            if (ReferenceEquals(link, proposal))
                facts.DuplicateReference = true;
            if (proposal.Id != null && proposal.Id == link.Id)
                facts.IdIndex = facts.IdIndex == -1 ? i : -2;

            var a = new EndpointKey(link.Source, link.SourcePort);
            var b = new EndpointKey(link.Target, link.TargetPort);
            bool startsHere = source.Equals(a);
            bool endsHere = target.Equals(b);
            bool startsThere = target.Equals(a);
            bool endsThere = source.Equals(b);
            if (startsHere || endsThere)
                facts.Source.Add(i);
            if (startsThere || endsHere)
                facts.Target.Add(i);
            if (startsHere && endsHere && facts.Forward < 0)
                facts.Forward = i;
            if (startsThere && endsThere && facts.Reverse < 0)
                facts.Reverse = i;
        }
        var result = Check(proposal, original, uniqueness, rules, facts, out int victim);
        if (!result.IsAllowed)
            return result;
        if (original != null)
            edit = new LinkEdit(LinkEditKind.Reconnect, original, proposal, facts.OriginalIndex);
        else if (victim < 0)
            edit = new LinkEdit(LinkEditKind.Create, null, proposal, links.Count);
        else if (victim < links.Count)
            edit = new LinkEdit(LinkEditKind.Create, links[victim], proposal, victim);
        else
            return LinkValidation.Reject("conflict", "The port occupant changed during validation.");
        return result;
    }

    internal static LinkValidation Check(Link proposal, Link? original, LinkUniqueness uniqueness,
        Func<string, string?, PortRule?>? rules, LinkFacts facts, out int victim)
    {
        victim = -1;
        if (original != null && facts.OriginalIndex < 0)
            return LinkValidation.Reject("missing-original", "The original connection is no longer present.");
        if (Compatibility.IsBlank(proposal.Source) || Compatibility.IsBlank(proposal.Target) ||
            proposal.Source == proposal.Target ||
            (proposal.SourcePort != null && Compatibility.IsBlank(proposal.SourcePort)) ||
            (proposal.TargetPort != null && Compatibility.IsBlank(proposal.TargetPort)))
            return LinkValidation.Reject("invalid-endpoint", "Choose two distinct endpoints with valid port names.");
        if (facts.DuplicateReference || (uniqueness != LinkUniqueness.Parallel &&
            (facts.Forward >= 0 || (uniqueness == LinkUniqueness.Undirected && facts.Reverse >= 0))))
            return LinkValidation.Reject("duplicate", "The endpoints are already connected.");

        var from = rules?.Invoke(proposal.Source, proposal.SourcePort);
        var to = rules?.Invoke(proposal.Target, proposal.TargetPort);
        if (from?.Direction == PortDirection.Input || to?.Direction == PortDirection.Output)
            return LinkValidation.Reject("direction", "Connect an output to an input.");
        if (from?.Type != null && to?.Type != null && from.Type != to.Type)
            return LinkValidation.Reject("type", "The port types are incompatible.");

        int first = Victim(facts.Source, from, original);
        int second = Victim(facts.Target, to, original);
        if (first == Blocked || second == Blocked)
            return LinkValidation.Reject("capacity", "A port has reached its connection limit.");

        victim = Math.Max(first, second);
        if (first >= 0 && second >= 0)
        {
            // Both ports need a slot. Only a shared record can free both in one Replace.
            victim = facts.Forward < 0 ? facts.Reverse : facts.Reverse < 0 ? facts.Forward :
                Math.Min(facts.Forward, facts.Reverse);
            if (victim < 0)
                return LinkValidation.Reject("capacity", "The two ports require separate replacements.");
        }
        if (facts.IdIndex != -1 && (facts.IdIndex < 0 || facts.IdIndex != victim))
            return LinkValidation.Reject("duplicate-id", "The connection ID is already in use.");
        return LinkValidation.Allowed;
    }

    private const int Blocked = -2;

    private static int Victim(Occupancy slot, PortRule? rule, Link? original)
    {
        if (rule == null || rule.Capacity == 0 || slot.Count < rule.Capacity)
            return -1;
        if (original != null || rule.Overflow == PortOverflow.Reject || slot.Count > rule.Capacity)
            return Blocked;
        return slot.First;
    }
}
