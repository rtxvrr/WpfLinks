// SPDX-License-Identifier: MPL-2.0
using System.Windows;

namespace WpfLinks;

public static partial class Links
{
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
        focusing = rule != null;
        if (rule != null)
            for (int i = 0; i < links.Count; ++i)
            {
                if (links[i] is { } link && rule(link))
                    focused.Add(projection.Owner(i));
            }
        foreach (var (index, line) in lines)
            SetEmphasis(line, Emphasized(index));
    }

    private bool Emphasized(int index) => !focusing || focused.Contains(index) || index == previewIndex;

    private static void SetEmphasis(Line line, bool emphasize)
    {
        double opacity = emphasize ? 1 : .15;
        if (line.Visual.Opacity != opacity)
            line.Visual.Opacity = opacity;
    }
}
