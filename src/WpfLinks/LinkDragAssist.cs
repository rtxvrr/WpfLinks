// SPDX-License-Identifier: MPL-2.0
using System.Windows;

namespace WpfLinks;

public static partial class Links
{
    /// <summary>Identifies the option to scroll a viewport during a drag.</summary>
    public static readonly DependencyProperty AutoScrollProperty = DependencyProperty.RegisterAttached(
        "AutoScroll", typeof(bool), typeof(Links), new PropertyMetadata(false));

    /// <summary>Gets whether dragging near a viewport edge scrolls its contents.</summary>
    public static bool GetAutoScroll(FrameworkElement host) => (bool)host.GetValue(AutoScrollProperty);

    /// <summary>Enables edge scrolling during link gestures on this host.</summary>
    public static void SetAutoScroll(FrameworkElement host, bool value) => host.SetValue(AutoScrollProperty, value);

    /// <summary>Identifies the option to expand a group under the pointer.</summary>
    public static readonly DependencyProperty ExpandOnHoverProperty = DependencyProperty.RegisterAttached(
        "ExpandOnHover", typeof(bool), typeof(Links), new PropertyMetadata(false));

    /// <summary>Gets whether a drag can expand collapsed groups.</summary>
    public static bool GetExpandOnHover(FrameworkElement host) => (bool)host.GetValue(ExpandOnHoverProperty);

    /// <summary>Enables delayed expansion during a drag. Cancellation restores groups opened by the gesture.</summary>
    public static void SetExpandOnHover(FrameworkElement host, bool value) => host.SetValue(ExpandOnHoverProperty, value);

    /// <summary>Identifies the time a pointer must stay on the same collapsed group.</summary>
    public static readonly DependencyProperty HoverDelayProperty = DependencyProperty.RegisterAttached(
        "HoverDelay", typeof(TimeSpan), typeof(Links), new PropertyMetadata(TimeSpan.FromMilliseconds(550)),
        value => value is TimeSpan delay && delay >= TimeSpan.Zero);

    /// <summary>Gets the hover delay. The default is 550 milliseconds.</summary>
    public static TimeSpan GetHoverDelay(FrameworkElement host) => (TimeSpan)host.GetValue(HoverDelayProperty);

    /// <summary>Sets the nonnegative delay before a hovered group opens.</summary>
    public static void SetHoverDelay(FrameworkElement host, TimeSpan value) => host.SetValue(HoverDelayProperty, value);

    /// <summary>Identifies the optional group state lookup for recycled headers.</summary>
    public static readonly DependencyProperty GroupExpandedProperty = DependencyProperty.RegisterAttached(
        "GroupExpanded", typeof(Func<string, bool?>), typeof(Links));

    /// <summary>Gets the lookup that returns the expansion state by ID, or null for a non-group.</summary>
    public static Func<string, bool?>? GetGroupExpanded(FrameworkElement host) =>
        (Func<string, bool?>?)host.GetValue(GroupExpandedProperty);

    /// <summary>Sets the model lookup. Supply both group callbacks for recycled headers.</summary>
    public static void SetGroupExpanded(FrameworkElement host, Func<string, bool?>? value) =>
        host.SetValue(GroupExpandedProperty, value);

    /// <summary>Identifies the callback that applies expansion and rollback by group ID.</summary>
    public static readonly DependencyProperty GroupExpansionChangedProperty = DependencyProperty.RegisterAttached(
        "GroupExpansionChanged", typeof(Action<string, bool>), typeof(Links));

    /// <summary>Gets the callback that applies a new expansion state to a group.</summary>
    public static Action<string, bool>? GetGroupExpansionChanged(FrameworkElement host) =>
        (Action<string, bool>?)host.GetValue(GroupExpansionChangedProperty);

    /// <summary>Sets the synchronous group update callback. The lookup must reflect the change on return.</summary>
    public static void SetGroupExpansionChanged(FrameworkElement host, Action<string, bool>? value) =>
        host.SetValue(GroupExpansionChangedProperty, value);

    private static readonly DependencyPropertyKey HoverGroupKey = DependencyProperty.RegisterAttachedReadOnly(
        "HoverGroup", typeof(string), typeof(Links), new PropertyMetadata(null));

    /// <summary>Identifies the read-only ID of the collapsed header awaiting expansion.</summary>
    public static readonly DependencyProperty HoverGroupProperty = HoverGroupKey.DependencyProperty;

    /// <summary>Gets the pending group ID, or null when no expansion is pending.</summary>
    public static string? GetHoverGroup(FrameworkElement host) => (string?)host.GetValue(HoverGroupProperty);

    internal static void SetHoverGroup(FrameworkElement host, string? id) => host.SetValue(HoverGroupKey, id);
}
