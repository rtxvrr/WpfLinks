// SPDX-License-Identifier: MPL-2.0
using System.Globalization;

namespace WpfLinks;

/// <summary>Limits a lookup to one logical end of a connection.</summary>
public enum LinkSearchScope
{
    /// <summary>Match words at either end.</summary>
    Either,
    /// <summary>Search only the origin.</summary>
    Source,
    /// <summary>Search only the destination.</summary>
    Target
}

/// <summary>Searches logical links without realizing any endpoint controls.</summary>
public sealed class LinkSearch
{
    private readonly Func<string, string?, string> label;

    /// <summary>Supplies application display text, including optional group names, for an endpoint.</summary>
    public LinkSearch(Func<string, string?, string> label) =>
        this.label = label ?? throw new ArgumentNullException(nameof(label));

    /// <summary>Returns original instances in collection order. All words must match IDs, ports or display text.</summary>
    public IEnumerable<Link> Find(IEnumerable<Link> links, string text, LinkSearchScope scope = LinkSearchScope.Either)
    {
        if (links == null)
            throw new ArgumentNullException(nameof(links));
        if (scope is not (LinkSearchScope.Either or LinkSearchScope.Source or LinkSearchScope.Target))
            throw new ArgumentOutOfRangeException(nameof(scope));
        var words = (text ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var culture = CultureInfo.CurrentCulture.CompareInfo;
        return links.Where(Matches);

        bool Matches(Link link)
        {
            if (link == null)
                return false;
            if (words.Length == 0)
                return true;
            var from = scope == LinkSearchScope.Target ? null : Describe(link.Source, link.SourcePort);
            var to = scope == LinkSearchScope.Source ? null : Describe(link.Target, link.TargetPort);
            foreach (var word in words)
                if (!Contains(link.Id, word) && !Contains(from, word) && !Contains(to, word))
                    return false;
            return true;
        }

        string Describe(string id, string? port) => id + " " + port + " " + label(id, port);
        bool Contains(string? value, string word) => value != null && culture.IndexOf(value, word,
            CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
    }
}
