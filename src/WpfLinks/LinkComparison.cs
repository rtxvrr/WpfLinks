// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;

namespace WpfLinks;

/// <summary>A logical difference between two snapshots.</summary>
public enum LinkChange
{
    /// <summary>A new record appeared.</summary>
    Added,
    /// <summary>An old record disappeared.</summary>
    Removed,
    /// <summary>The same ID now joins a different directed pair of ports.</summary>
    Reconnected
}

/// <summary>A pair of original records. An absent side indicates creation or removal.</summary>
public sealed class LinkDifference
{
    internal LinkDifference(Link? before, Link? after)
    {
        Before = before;
        After = after;
    }

    /// <summary>Gets the previous record when present.</summary>
    public Link? Before { get; }
    /// <summary>Gets the current record when present.</summary>
    public Link? After { get; }
    /// <summary>Gets the logical change.</summary>
    public LinkChange Change => Before == null ? LinkChange.Added : After == null ? LinkChange.Removed : LinkChange.Reconnected;
}

/// <summary>Compares logical connections without inspecting controls, styles or layout.</summary>
public static class LinkComparison
{
    private readonly record struct Pair(string From, string? Output, string To, string? Input)
    {
        internal static Pair Of(Link link) => new(link.Source, link.SourcePort, link.Target, link.TargetPort);
    }

    /// <summary>Matches unique nonblank IDs and compares remaining anonymous pairs as a multiset.
    /// Pass false to ignore all IDs. Duplicate stable IDs in one snapshot are ambiguous.</summary>
    public static ReadOnlyCollection<LinkDifference> Compare(IEnumerable<Link> before,
        IEnumerable<Link> after, bool useIds = true)
    {
        if (before == null)
            throw new ArgumentNullException(nameof(before));
        if (after == null)
            throw new ArgumentNullException(nameof(after));
        var saved = before.ToArray();
        var ids = new Dictionary<string, int>(StringComparer.Ordinal);
        var pairs = new Dictionary<Pair, Queue<int>>();
        var used = new bool[saved.Length];
        for (int i = 0; i < saved.Length; ++i)
        {
            var link = saved[i] ?? throw new ArgumentException("A previous link is null.", nameof(before));
            if (useIds && !Compatibility.IsBlank(link.Id))
            {
                if (!ids.TryAdd(link.Id!, i))
                    throw new ArgumentException("A previous connection ID appears twice.", nameof(before));
            }
            else
            {
                var key = Pair.Of(link);
                if (!pairs.TryGetValue(key, out var queue))
                    pairs.Add(key, queue = new Queue<int>());
                queue.Enqueue(i);
            }
        }

        var current = new HashSet<string>(StringComparer.Ordinal);
        var result = new List<LinkDifference>();
        foreach (var link in after)
        {
            if (link == null)
                throw new ArgumentException("A current link is null.", nameof(after));
            int found = -1;
            var key = Pair.Of(link);
            if (useIds && !Compatibility.IsBlank(link.Id))
            {
                if (!current.Add(link.Id!))
                    throw new ArgumentException("A current connection ID appears twice.", nameof(after));
                if (ids.TryGetValue(link.Id!, out int position))
                    found = position;
            }
            else if (pairs.TryGetValue(key, out var queue) && queue.Count > 0)
                found = queue.Dequeue();

            if (found < 0)
                result.Add(new LinkDifference(null, link));
            else
            {
                used[found] = true;
                if (Pair.Of(saved[found]) != key)
                    result.Add(new LinkDifference(saved[found], link));
            }
        }
        for (int i = 0; i < saved.Length; ++i)
            if (!used[i])
                result.Add(new LinkDifference(saved[i], null));
        return result.AsReadOnly();
    }
}
