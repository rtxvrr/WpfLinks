// SPDX-License-Identifier: MPL-2.0
using System.Windows;

namespace WpfLinks;

public static partial class Links
{
    /// <summary>Identifies the option to emphasize connected paths around a selection.</summary>
    public static readonly DependencyProperty HighlightChainProperty = DependencyProperty.RegisterAttached(
        "HighlightChain", typeof(bool), typeof(Links), new PropertyMetadata(false, (host, _) => Session(host)?.FocusChanged()));

    /// <summary>Gets whether selection highlights all links connected through shared endpoint IDs.</summary>
    public static bool GetHighlightChain(FrameworkElement host) => (bool)host.GetValue(HighlightChainProperty);

    /// <summary>Dims paths outside the connected components of the current selection.
    /// This mode takes precedence over FocusFilter while a selection exists.</summary>
    public static void SetHighlightChain(FrameworkElement host, bool value) => host.SetValue(HighlightChainProperty, value);

    /// <summary>Identifies the optional rule for temporarily dimming unrelated connections.</summary>
    public static readonly DependencyProperty FocusFilterProperty = DependencyProperty.RegisterAttached(
        "FocusFilter", typeof(Predicate<Link>), typeof(Links),
        new PropertyMetadata(null, (host, _) => Session(host)?.FocusChanged()));

    /// <summary>Gets the rule for keeping matching paths at full opacity.</summary>
    public static Predicate<Link>? GetFocusFilter(FrameworkElement host) =>
        (Predicate<Link>?)host.GetValue(FocusFilterProperty);

    /// <summary>Dims nonmatching paths without changing selection, styles or hit testing.
    /// A bundle matches when any one member does. Assign null to clear the filter.</summary>
    public static void SetFocusFilter(FrameworkElement host, Predicate<Link>? value) =>
        host.SetValue(FocusFilterProperty, value);

    /// <summary>Re-evaluates the current filter after a change to external state.</summary>
    public static void RefreshFocus(FrameworkElement host) => Session(host)?.FocusChanged();

    /// <summary>Checks an original endpoint's center without creating a container or substituting a group.</summary>
    public static bool IsEndpointVisible(FrameworkElement host, string id) =>
        !Compatibility.IsBlank(id) && Session(host)?.IsEndpointVisible(id) == true;
}

internal sealed partial class LinkAdorner
{
    private bool focusDirty;
    private readonly HashSet<int> focused = [];
    private bool focusing;
    private Dictionary<string, List<int>>? logicalIncident;

    internal bool IsEndpointVisible(string id)
    {
        EnsureFresh();
        return Resolve(id) != null;
    }

    internal void FocusChanged()
    {
        focusDirty = true;
        Schedule();
    }

    private void ApplyFocus()
    {
        focusDirty = false;
        focused.Clear();
        var rule = Links.GetFocusFilter(host);
        var selection = Links.GetSelectedLinks(host);
        bool trace = Links.GetHighlightChain(host) && selection.Count > 0;
        focusing = trace || rule != null;
        if (trace)
            HighlightConnected(selection);
        else
        {
            logicalIncident = null;
            if (rule != null)
                for (int i = 0; i < links.Count; ++i)
                {
                    if (links[i] is { } link && rule(link))
                        focused.Add(projection.Owner(i));
                }
        }
        foreach (var (index, line) in lines)
            SetEmphasis(line, Emphasized(index));
    }

    private void HighlightConnected(IEnumerable<Link> selection)
    {
        // Use the logical graph. Collapsing two unrelated endpoints into a shared
        // header must not make their chains appear connected.
        var incident = logicalIncident ??= IndexLogicalEndpoints();
        var visited = new HashSet<string>(StringComparer.Ordinal);
        var pending = new Queue<string>();
        foreach (var link in selection)
        {
            pending.Enqueue(link.Source);
            pending.Enqueue(link.Target);
        }
        while (pending.Count > 0)
        {
            var id = pending.Dequeue();
            if (id == null || !visited.Add(id) || !incident.TryGetValue(id, out var edges))
                continue;
            foreach (var index in edges)
            {
                var link = links[index];
                focused.Add(projection.Owner(index));
                pending.Enqueue(link.Source == id ? link.Target : link.Source);
            }
        }
    }

    private Dictionary<string, List<int>> IndexLogicalEndpoints()
    {
        var incident = new Dictionary<string, List<int>>(StringComparer.Ordinal);
        for (int i = 0; i < links.Count; i++)
        {
            if (links[i] is not { } link || Compatibility.IsBlank(link.Source) || Compatibility.IsBlank(link.Target))
                continue;
            Register(link.Source, i);
            Register(link.Target, i);
        }
        return incident;

        void Register(string id, int index)
        {
            if (!incident.TryGetValue(id, out var edges))
                incident.Add(id, edges = []);
            edges.Add(index);
        }
    }

    private bool Emphasized(int index) => !focusing || focused.Contains(index) || index == previewIndex;

    private static void SetEmphasis(Line line, bool emphasize)
    {
        double opacity = emphasize ? 1 : .15;
        if (line.Visual.Opacity != opacity)
            line.Visual.Opacity = opacity;
    }
}
