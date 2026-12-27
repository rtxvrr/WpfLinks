// SPDX-License-Identifier: MPL-2.0
namespace WpfLinks;

/// <summary>Maps a child to the endpoint that represents it when its parent is collapsed.</summary>
/// <param name="Child">The child's ID.</param>
/// <param name="Parent">The parent group's ID.</param>
/// <param name="ParentPort">The port on the parent, or null to use the parent itself.</param>
public sealed record LinkParent(string Child, string Parent, string? ParentPort = null)
{
#if NET35
    /// <inheritdoc />
    public bool Equals(LinkParent? other) => other is not null && Child == other.Child &&
        Parent == other.Parent && ParentPort == other.ParentPort;

    /// <inheritdoc />
    public override int GetHashCode() => unchecked(
        ((Child?.GetHashCode() ?? 0) * 397 ^ (Parent?.GetHashCode() ?? 0)) * 397 ^
        (ParentPort?.GetHashCode() ?? 0));
#endif
}

internal sealed class LinkHierarchy
{
    private Dictionary<string, LinkParent?> byChild = new(StringComparer.Ordinal);
    private readonly HashSet<string> groups = new(StringComparer.Ordinal);

    internal bool HasParents => byChild.Count != 0;
    internal bool TryGetParent(string id, out string? parent)
    {
        bool declared = byChild.TryGetValue(id, out var edge);
        parent = edge?.Parent;
        return declared;
    }

    internal bool IsGroup(string id) => groups.Contains(id);

    internal void Reset(IEnumerable<LinkParent>? parents)
    {
        var next = new Dictionary<string, LinkParent?>(StringComparer.Ordinal);
        if (parents != null)
        {
            foreach (var edge in parents)
            {
                if (edge == null || Compatibility.IsBlank(edge.Child))
                    continue;

                // Keep invalid entries so a broken chain cannot look like a root.
                if (!next.TryAdd(edge.Child, edge) || Compatibility.IsBlank(edge.Parent)
                    || (edge.ParentPort != null && Compatibility.IsBlank(edge.ParentPort)))
                    next[edge.Child] = null;
            }
        }
        byChild = next;
        groups.Clear();
        foreach (var edge in next.Values)
            if (edge != null)
                groups.Add(edge.Parent);
    }

    internal EndpointKey? Resolve(EndpointKey original, Func<string, bool> isCollapsed) =>
        Resolve(original, isCollapsed, out _);

    internal EndpointKey? Resolve(EndpointKey original, Func<string, bool> isCollapsed, out LinkStatus status)
    {
        status = LinkStatus.InvalidEndpoint;
        if (Compatibility.IsBlank(original.Id)
            || (original.Port != null && Compatibility.IsBlank(original.Port)))
            return null;

        var parents = byChild;
        var remaining = parents.Count;
        var current = original.Id;
        var result = original;
        while (parents.TryGetValue(current, out var edge))
        {
            // A path longer than the number of children must revisit a child.
            if (edge == null || remaining-- == 0)
            {
                status = edge == null ? LinkStatus.InvalidParent : LinkStatus.ParentCycle;
                return null;
            }

            current = edge.Parent;
            if (isCollapsed(current))
                result = new EndpointKey(current, edge.ParentPort);
        }
        status = LinkStatus.Visible;
        return result;
    }
}
