// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace WpfLinks;

public static partial class Links
{
    internal static readonly BundleLinks NoMembers = new List<Link>().AsReadOnly();

    internal static void UpdateSelection(FrameworkElement host, Link? link)
    {
#if NET35
        if (BindingOperations.IsDataBound(host, SelectedLinkProperty))
        {
            var expression = BindingOperations.GetBindingExpression(host, SelectedLinkProperty);
            var binding = expression?.ParentBinding;
            if (expression == null || binding == null || binding.Mode is BindingMode.OneTime or BindingMode.OneWay)
                return;
            if (link == null)
            {
                // CLR 2 WPF can throw inside DetermineWhetherDBNullIsValid on a null write.
                // Only handle a simple property here. Leave custom conversion and validation to the owner.
                if (expression.DataItem is not { } item || binding.Path?.Path is not { } path ||
                    binding.Mode == BindingMode.OneWayToSource || binding.Converter != null ||
                    binding.UpdateSourceTrigger is UpdateSourceTrigger.Explicit or UpdateSourceTrigger.LostFocus ||
                    binding.ValidationRules.Count != 0 || binding.ValidatesOnDataErrors || binding.ValidatesOnExceptions)
                    return;
                var property = System.ComponentModel.TypeDescriptor.GetProperties(item)[path];
                if (property == null || property.IsReadOnly || property.PropertyType != typeof(Link))
                    return;
                property.SetValue(item, null);
                expression.UpdateTarget();
                return;
            }
        }
        host.SetValue(SelectedLinkProperty, link);
#else
        host.SetCurrentValue(SelectedLinkProperty, link);
#endif
    }

    /// <summary>Identifies the option to combine routes between two group ports.</summary>
    public static readonly DependencyProperty BundleGroupLinksProperty = DependencyProperty.RegisterAttached(
        "BundleGroupLinks", typeof(bool), typeof(Links),
        new PropertyMetadata(false, (sender, _) => Session(sender)?.ModelChanged()));

    /// <summary>Gets whether links projected onto the same two group ports share a path.</summary>
    public static bool GetBundleGroupLinks(FrameworkElement host) => (bool)host.GetValue(BundleGroupLinksProperty);

    /// <summary>Combines group routes visually while keeping each original link selectable.</summary>
    public static void SetBundleGroupLinks(FrameworkElement host, bool value) =>
        host.SetValue(BundleGroupLinksProperty, value);

    /// <summary>Returns the original records represented by a route, in collection order.</summary>
    public static BundleLinks GetBundleMembers(FrameworkElement host, Link link) =>
        Session(host)?.Members(link) ?? NoMembers;

    /// <summary>Identifies the <see cref="GetSelectedLink"/> attached property.</summary>
    public static readonly DependencyProperty SelectedLinkProperty = DependencyProperty.RegisterAttached(
        "SelectedLink", typeof(Link), typeof(Links),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
            (sender, _) => Session(sender)?.SelectionChanged()));

    /// <summary>Gets the selected model instance, even when its endpoints are collapsed.</summary>
    public static Link? GetSelectedLink(FrameworkElement element) => (Link?)element.GetValue(SelectedLinkProperty);

    /// <summary>Sets the selected model instance, even when its endpoints are collapsed.</summary>
    public static void SetSelectedLink(FrameworkElement element, Link? value) => element.SetValue(SelectedLinkProperty, value);

    /// <summary>Identifies the <see cref="GetSelectionStroke"/> attached property.</summary>
    public static readonly DependencyProperty SelectionStrokeProperty = DependencyProperty.RegisterAttached(
        "SelectionStroke", typeof(Brush), typeof(Links),
        new PropertyMetadata(Brushes.DarkOrange, StyleChanged),
        value => value is Brush);

    /// <summary>Gets the stroke used to highlight the selected link.</summary>
    public static Brush GetSelectionStroke(FrameworkElement element) => (Brush)element.GetValue(SelectionStrokeProperty);

    /// <summary>Sets the stroke used to highlight the selected link.</summary>
    public static void SetSelectionStroke(FrameworkElement element, Brush value) => element.SetValue(SelectionStrokeProperty, value);

    /// <summary>Identifies the <see cref="GetIsSelectionEnabled"/> attached property.</summary>
    public static readonly DependencyProperty IsSelectionEnabledProperty = DependencyProperty.RegisterAttached(
        "IsSelectionEnabled", typeof(bool), typeof(Links),
        new PropertyMetadata(true));

    /// <summary>Gets whether a click in the gap between controls can select a link.</summary>
    public static bool GetIsSelectionEnabled(FrameworkElement element) => (bool)element.GetValue(IsSelectionEnabledProperty);

    /// <summary>Sets whether a click in the gap between controls can select a link.</summary>
    public static void SetIsSelectionEnabled(FrameworkElement element, bool value) => element.SetValue(IsSelectionEnabledProperty, value);

    /// <summary>Returns the nearest selectable path in host coordinates. The topmost path wins ties.</summary>
    public static Link? HitTest(FrameworkElement host, Point point) =>
        Session(host)?.HitLink(point);

    /// <summary>Removes the selected instance from the bound collection. Returns false if it is absent.</summary>
    public static bool DeleteSelected(FrameworkElement host)
    {
        if (GetSelectedLink(host) is not { } selected || GetConnections(host) is not { } links)
            return false;
        for (int i = 0; i < links.Count; i++)
        {
            if (!ReferenceEquals(links[i], selected))
                continue;
            links.RemoveAt(i);
            if (ReferenceEquals(GetSelectedLink(host), selected))
                Links.UpdateSelection(host, null);
            return true;
        }
        return false;
    }
}
