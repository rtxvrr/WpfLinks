// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;

namespace WpfLinks;

// Cache the logical-to-visible mapping separately from geometry. A moving control
// changes positions, but does not change ancestry or parallel link ordering.
internal sealed class Projection
{
    internal readonly record struct Edge(EndpointKey Start, EndpointKey End, double Lane);
    private readonly LinkHierarchy hierarchy = new();
    internal LinkHierarchy Hierarchy => hierarchy;
    private readonly Dictionary<PortPair, int> counts = [];
    private readonly Dictionary<EndpointKey, EndpointKey?> cache = [];
    private readonly Dictionary<string, List<int>> incident = new(StringComparer.Ordinal);
    private readonly Dictionary<string, bool> collapsedGroups = new(StringComparer.Ordinal);
    private readonly Dictionary<Link, int> indices = new(new ByReference());
    private bool repeatedInstance;
    private Edge?[] edges = [];
    private int[] owners = [];
    private readonly Dictionary<PortPair, int> bundles = [];

    internal Edge? this[int index] => edges[index];
    internal int Owner(int index) => owners[index];
    internal EndpointKey Project(EndpointKey key) => cache.GetValueOrDefault(key) ?? key;
    internal int OwnerOf(Link? link) =>
        link != null && indices.TryGetValue(link, out var index) ? owners[index] : -1;

    // Equal records can occupy different lanes. Selection refers to the actual instance.
    private sealed class ByReference : IEqualityComparer<Link>
    {
        public bool Equals(Link? x, Link? y) => ReferenceEquals(x, y);
        public int GetHashCode(Link link) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(link);
    }

    internal bool TracksGroup(string id) => collapsedGroups.ContainsKey(id);
    internal bool HasLinks(string id) => incident.ContainsKey(id);

    internal LinkStatus ExplainUnresolved(Link link)
    {
        bool IsCollapsed(string id) => collapsedGroups.GetValueOrDefault(id);
        if (hierarchy.Resolve(new(link.Source, link.SourcePort), IsCollapsed, out var status) == null ||
            hierarchy.Resolve(new(link.Target, link.TargetPort), IsCollapsed, out status) == null)
            return status;
        return LinkStatus.SameEndpoint;
    }

    internal bool GroupChanged(string id, Func<string, bool> collapsed) =>
        collapsedGroups.TryGetValue(id, out var state) && state != collapsed(id);

    internal bool AnyGroupChanged(Func<string, bool> collapsed)
    {
        foreach (var group in collapsedGroups)
            if (group.Value != collapsed(group.Key))
                return true;
        return false;
    }

    internal void Collect(string id, HashSet<int> indices)
    {
        if (incident.TryGetValue(id, out var list))
            indices.UnionWith(list);
    }

    private void Register(string id, int index)
    {
        if (!incident.TryGetValue(id, out var list))
            incident[id] = list = [];
        list.Add(index);
    }

    internal void SetParents(IEnumerable<LinkParent>? parents) => hierarchy.Reset(parents);

    // A replacement keeps all collection positions. Only isolated pairs can change
    // endpoints without assigning lanes to their former or new neighbours.
    internal bool Replace(int index, Link before, Link after)
    {
        if (repeatedInstance || !indices.TryGetValue(before, out var position) || position != index ||
            indices.ContainsKey(after))
            return false;

        if (before.Source != after.Source || before.Target != after.Target ||
            before.SourcePort != after.SourcePort || before.TargetPort != after.TargetPort)
        {
            if (hierarchy.HasParents || edges[index] is not { } edge ||
                Compatibility.IsBlank(after.Source) || Compatibility.IsBlank(after.Target) ||
                after.Source == after.Target ||
                after.SourcePort != null && Compatibility.IsBlank(after.SourcePort) ||
                after.TargetPort != null && Compatibility.IsBlank(after.TargetPort))
                return false;
            var oldPair = Pair(edge.Start, edge.End);
            var start = new EndpointKey(after.Source, after.SourcePort);
            var end = new EndpointKey(after.Target, after.TargetPort);
            var pair = Pair(start, end);
            if (counts[oldPair] != 1 || pair != oldPair && counts.ContainsKey(pair))
                return false;
            counts.Remove(oldPair);
            counts[pair] = 1;
            RemoveIfUnused(edge.Start.Id);
            RemoveIfUnused(edge.End.Id);
            if (start.Id != edge.Start.Id && start.Id != edge.End.Id)
                Register(start.Id, index);
            if (end.Id != edge.Start.Id && end.Id != edge.End.Id)
                Register(end.Id, index);
            edges[index] = new Edge(start, end, 0);

            void RemoveIfUnused(string id)
            {
                if (id == start.Id || id == end.Id)
                    return;
                var list = incident[id];
                list.Remove(index);
                if (list.Count == 0)
                    incident.Remove(id);
            }
        }
        indices.Remove(before);
        indices.Add(after, index);
        return true;
    }

    internal void Update(ObservableCollection<Link> links, Func<string, bool> collapsed, bool bundle)
    {
        if (edges.Length != links.Count)
        {
            edges = new Edge?[links.Count];
            owners = new int[links.Count];
        }
        bundles.Clear();
        counts.Clear();
        cache.Clear();
        incident.Clear();
        indices.Clear();
        repeatedInstance = false;
        collapsedGroups.Clear();
        Func<string, bool> state = GroupState;
        for (int i = 0; i < links.Count; i++)
        {
            edges[i] = null;
            owners[i] = i;
            var link = links[i];
            if (link == null)
                continue;
            repeatedInstance |= !indices.TryAdd(link, i);
            if (Resolve(new(link.Source, link.SourcePort)) is not { } a
                || Resolve(new(link.Target, link.TargetPort)) is not { } b || a.Id == b.Id)
                continue;
            var key = Pair(a, b);
            if (bundle && hierarchy.IsGroup(a.Id) && hierarchy.IsGroup(b.Id)
                && !bundles.TryAdd(key, i))
            {
                owners[i] = bundles[key];
                continue;
            }
            Register(a.Id, i);
            Register(b.Id, i);
            var ordinal = counts.GetValueOrDefault(key);
            counts[key] = ordinal + 1;
            edges[i] = new Edge(a, b, ordinal);
        }

        for (int i = 0; i < edges.Length; i++)
        {
            if (edges[i] is not { } edge)
                continue;
            var key = Pair(edge.Start, edge.End);
            int total = counts[key];
            if (total == 1)
                continue;
            var spacing = Math.Min(18, 140.0 / (total - 1));
            var lane = (edge.Lane - (total - 1) / 2.0) * spacing;
            edges[i] = edge with { Lane = key.First == edge.Start ? lane : -lane };
        }

        EndpointKey? Resolve(EndpointKey key)
        {
            if (!hierarchy.HasParents)
                return hierarchy.Resolve(key, state);
            if (!cache.TryGetValue(key, out var value))
                cache[key] = value = hierarchy.Resolve(key, state);
            return value;
        }

        bool GroupState(string id)
        {
            if (!collapsedGroups.TryGetValue(id, out var value))
                collapsedGroups[id] = value = collapsed(id);
            return value;
        }
    }

    private readonly record struct PortPair(EndpointKey First, EndpointKey Second);

    private static PortPair Pair(EndpointKey a, EndpointKey b) =>
        string.CompareOrdinal(a.Id, b.Id) < 0 ? new(a, b) : new(b, a);
}
