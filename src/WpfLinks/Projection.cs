// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;

namespace WpfLinks;

// Cache the logical-to-visible mapping separately from geometry. A moving control
// changes positions, but does not change ancestry or parallel link ordering.
internal sealed class Projection
{
    internal readonly record struct Edge(EndpointKey Start, EndpointKey End, double Lane);
    private readonly LinkHierarchy hierarchy = new();
    private readonly Dictionary<PortPair, int> counts = [];
    private readonly Dictionary<EndpointKey, EndpointKey?> cache = [];
    private readonly Dictionary<string, List<int>> incident = new(StringComparer.Ordinal);
    private Edge?[] edges = [];
    private int[] owners = [];
    private readonly Dictionary<PortPair, int> bundles = [];

    internal Edge? this[int index] => edges[index];
    internal int Owner(int index) => owners[index];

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
        for (int i = 0; i < links.Count; i++)
        {
            edges[i] = null;
            owners[i] = i;
            var link = links[i];
            if (link == null || Resolve(new(link.Source, link.SourcePort)) is not { } a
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
            if (!cache.TryGetValue(key, out var value))
                cache[key] = value = hierarchy.Resolve(key, collapsed);
            return value;
        }
    }

    private readonly record struct PortPair(EndpointKey First, EndpointKey Second);

    private static PortPair Pair(EndpointKey a, EndpointKey b) =>
        string.CompareOrdinal(a.Id, b.Id) < 0 ? new(a, b) : new(b, a);
}
