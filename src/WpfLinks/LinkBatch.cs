// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;

namespace WpfLinks;

/// <summary>One proposal and its decision in a bulk connection preview.</summary>
public sealed class LinkBatchItem
{
    internal LinkBatchItem(Link link, LinkValidation result)
    {
        Proposal = link;
        Result = result;
    }

    /// <summary>Gets the proposed addition.</summary>
    public Link Proposal { get; }
    /// <summary>Gets the decision after reserving capacity for earlier valid additions.</summary>
    public LinkValidation Result { get; }
}

/// <summary>An ordered preview of proposed additions. The application owns the transaction and undo.</summary>
public sealed class LinkBatch
{
    private readonly Link[] before;
    private readonly List<Link> accepted = [];

    /// <summary>Checks an ordered set of proposals against the current links and a side-effect-free application rule.
    /// A bulk addition cannot implicitly replace a record at a full port.</summary>
    public LinkBatch(IEnumerable<Link> current, IEnumerable<Link> proposals,
        LinkUniqueness uniqueness = LinkUniqueness.Undirected, Func<string, string?, PortRule?>? rules = null,
        Func<Link, LinkValidation>? validate = null)
    {
        if (current == null)
            throw new ArgumentNullException(nameof(current));
        if (proposals == null)
            throw new ArgumentNullException(nameof(proposals));
        if (uniqueness is not (LinkUniqueness.Undirected or LinkUniqueness.Directed or LinkUniqueness.Parallel))
            throw new ArgumentOutOfRangeException(nameof(uniqueness));
        before = current.ToArray();
        var index = new LinkHints(new ObservableCollection<Link>(before.ToList()), null, uniqueness, rules, validate);
        var items = new List<LinkBatchItem>();
        foreach (var link in proposals)
        {
            if (link == null)
                throw new ArgumentException("A proposal is null.", nameof(proposals));
            var result = index.Check(link, reserve: true);
            if (result.IsAllowed)
                accepted.Add(link);
            else if (result.Code is "duplicate" or "duplicate-id")
                ++Duplicates;
            else
                ++Rejected;
            items.Add(new LinkBatchItem(link, result));
        }
        Items = items.AsReadOnly();
    }

    /// <summary>Gets the decision for each proposal in input order.</summary>
    public ReadOnlyCollection<LinkBatchItem> Items { get; }

    /// <summary>Gets the number of additions available in partial mode.</summary>
    public int Valid => accepted.Count;
    /// <summary>Gets the number of repeated pairs or connection IDs.</summary>
    public int Duplicates { get; }
    /// <summary>Gets the number of other violations.</summary>
    public int Rejected { get; }

    /// <summary>Checks that the original sequence still contains the same instances in the same order.</summary>
    public bool Matches(IEnumerable<Link> current)
    {
        if (current == null)
            throw new ArgumentNullException(nameof(current));
        int index = 0;
        foreach (var link in current)
            if (index >= before.Length || !ReferenceEquals(before[index++], link))
                return false;
        return index == before.Length;
    }

    /// <summary>Returns a new sequence with valid proposals appended. In atomic mode any problem preserves the original sequence.</summary>
    public ReadOnlyCollection<Link> Result(bool allowPartial)
    {
        var next = new List<Link>(before);
        if (allowPartial || Valid == Items.Count)
            next.AddRange(accepted);
        return next.AsReadOnly();
    }
}
