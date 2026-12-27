// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;

namespace WpfLinks;

/// <summary>A directed index over a snapshot of logical links. Build it again when the model changes.</summary>
public sealed class LinkTrace
{
    private readonly Dictionary<string, List<Link>> next = new(StringComparer.Ordinal);

    /// <summary>Indexes outgoing records in collection order. The index has no references to WPF elements.</summary>
    public LinkTrace(IEnumerable<Link> links)
    {
        if (links == null)
            throw new ArgumentNullException(nameof(links));
        var seen = new HashSet<Link>(new Identity());
        foreach (var link in links)
        {
            if (link == null || Compatibility.IsBlank(link.Source) || Compatibility.IsBlank(link.Target) || !seen.Add(link))
                continue;
            if (!next.TryGetValue(link.Source, out var outgoing))
                next.Add(link.Source, outgoing = []);
            outgoing.Add(link);
        }
    }

    /// <summary>Walks outgoing links breadth first. A named port restricts the first hop.
    /// Each later element forwards to all its outputs at most once. A depth of zero yields no links.</summary>
    public ReadOnlyCollection<Link> Follow(LinkAddress start, int depth)
    {
        if (Compatibility.IsBlank(start.Id))
            throw new ArgumentException("Supply a start ID.", nameof(start));
        if (depth < 0)
            throw new ArgumentOutOfRangeException(nameof(depth));
        var queue = new Queue<string>();
        var visited = new HashSet<string>(StringComparer.Ordinal) { start.Id };
        var result = new List<Link>();
        queue.Enqueue(start.Id);
        for (int step = 0; step < depth && queue.Count > 0; ++step)
        {
            int count = queue.Count;
            for (int i = 0; i < count; ++i)
            {
                if (!next.TryGetValue(queue.Dequeue(), out var outgoing))
                    continue;
                foreach (var link in outgoing)
                {
                    if (step == 0 && start.Port != null && link.SourcePort != start.Port)
                        continue;
                    result.Add(link);
                    if (visited.Add(link.Target))
                        queue.Enqueue(link.Target);
                }
            }
        }
        return result.AsReadOnly();
    }

    private sealed class Identity : IEqualityComparer<Link>
    {
        public bool Equals(Link? a, Link? b) => ReferenceEquals(a, b);
        public int GetHashCode(Link item) => RuntimeHelpers.GetHashCode(item);
    }
}
