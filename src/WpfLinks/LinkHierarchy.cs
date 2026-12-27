// SPDX-License-Identifier: MPL-2.0
namespace WpfLinks;

/// <summary>Maps a child to the endpoint that represents it when its parent is collapsed.</summary>
/// <param name="Child">The child's ID.</param>
/// <param name="Parent">The parent group's ID.</param>
/// <param name="ParentPort">The port on the parent, or null to use the parent itself.</param>
public sealed record LinkParent(string Child, string Parent, string? ParentPort = null);

internal sealed class LinkHierarchy
{
    private Dictionary<string, LinkParent?> byChild = new(StringComparer.Ordinal);
    private readonly HashSet<string> groups = new(StringComparer.Ordinal);

    internal bool IsGroup(string id) => groups.Contains(id);

    internal void Reset(IEnumerable<LinkParent>? parents)
    {
        var next = new Dictionary<string, LinkParent?>(StringComparer.Ordinal);
        if (parents != null)
        {
            foreach (var edge in parents)
            {
                if (edge == null || string.IsNullOrWhiteSpace(edge.Child))
                    continue;

                // Keep invalid entries so a broken chain cannot look like a root.
                if (!next.TryAdd(edge.Child, edge) || string.IsNullOrWhiteSpace(edge.Parent)
                    || (edge.ParentPort != null && string.IsNullOrWhiteSpace(edge.ParentPort)))
                    next[edge.Child] = null;
            }
        }
        byChild = next;
        groups.Clear();
        foreach (var edge in next.Values)
            if (edge != null)
                groups.Add(edge.Parent);
    }

    internal EndpointKey? Resolve(EndpointKey original, Func<string, bool> isCollapsed)
    {
        if (string.IsNullOrWhiteSpace(original.Id)
            || (original.Port != null && string.IsNullOrWhiteSpace(original.Port)))
            return null;

        var parents = byChild;
        var remaining = parents.Count;
        var current = original.Id;
        var result = original;
        while (parents.TryGetValue(current, out var edge))
        {
            // A path longer than the number of children must revisit a child.
            if (edge == null || remaining-- == 0)
                return null;

            current = edge.Parent;
            if (isCollapsed(current))
                result = new EndpointKey(current, edge.ParentPort);
        }
        return result;
    }
}
