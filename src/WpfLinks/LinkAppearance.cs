// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Media;

namespace WpfLinks;

/// <summary>Visual overrides supplied by the application, independent of the stored connection.</summary>
/// <remarks>Styles can be shared as resources. Call InvalidateStyle after changing a shared instance.</remarks>
public sealed partial class LinkAppearance
{
    /// <summary>Gets or sets the stroke. Null preserves the link color or host brush.</summary>
    public Brush? Stroke { get; set; }

    /// <summary>Gets or sets a positive width in device-independent units. Zero inherits the current width.</summary>
    public double Thickness { get; set; }

    /// <summary>Gets or sets a path shape. Null inherits the current shape.</summary>
    public LinkShape? Shape { get; set; }
}

public static partial class Links
{
    /// <summary>Identifies the optional rule for resolving an individual connection's appearance.</summary>
    public static readonly DependencyProperty StyleResolverProperty = DependencyProperty.RegisterAttached(
        "StyleResolver", typeof(Func<Link, LinkAppearance>), typeof(Links),
        new PropertyMetadata(null, (host, _) => Session(host)?.InvalidateStyle(null)));

    /// <summary>Gets the application rule evaluated on the UI thread for visible connections.</summary>
    public static Func<Link, LinkAppearance?>? GetStyleResolver(FrameworkElement host) =>
        (Func<Link, LinkAppearance?>?)host.GetValue(StyleResolverProperty);

    /// <summary>Sets a rule. Return null from the rule to keep the link and host defaults.</summary>
    public static void SetStyleResolver(FrameworkElement host, Func<Link, LinkAppearance?>? value) =>
        host.SetValue(StyleResolverProperty, value);

    /// <summary>Resolves a visible record's style again. Omit the record to refresh all visible styles.</summary>
    public static void InvalidateStyle(FrameworkElement host, Link? link = null) =>
        Session(host)?.InvalidateStyle(link);
}

internal sealed partial class LinkAdorner
{
    private readonly HashSet<int> styleChanges = [];

    internal void InvalidateStyle(Link? link)
    {
        if (link == null)
        {
            foreach (var drawing in lines.Values)
                drawing.InvalidateStyle();
            RequestRefresh();
            return;
        }

        if (projectionDirty || indexDirty)
            EnsureFresh();
        int owner = projection.OwnerOf(link);
        if (!lines.TryGetValue(owner, out var line))
            return;
        line.InvalidateStyle();
        styleChanges.Add(owner);
        Schedule();
    }

    private sealed partial class Line
    {
        private Link? record;
        private LinkAppearance? resolved;

        internal void InvalidateStyle()
        {
            ResetRouting();
            record = null;
            resolved = null;
        }

        internal void Remember(Link link, LinkAppearance? value)
        {
            record = link;
            resolved = value;
        }

        internal LinkAppearance? Style(Link link, Func<Link, LinkAppearance?>? resolve)
        {
            if (!ReferenceEquals(record, link))
                Remember(link, resolve?.Invoke(link));
            return resolved;
        }
    }
}
