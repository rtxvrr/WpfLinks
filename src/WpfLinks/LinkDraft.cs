// SPDX-License-Identifier: MPL-2.0
using System.Windows;

namespace WpfLinks;

public static partial class Links
{
    /// <summary>Identifies the <see cref="GetTwoStep"/> attached property.</summary>
    public static readonly DependencyProperty TwoStepProperty = DependencyProperty.RegisterAttached(
        "TwoStep", typeof(bool), typeof(Links), new PropertyMetadata(false, GestureChanged));

    /// <summary>Gets whether two clicks can connect visible ports.</summary>
    public static bool GetTwoStep(FrameworkElement host) =>
        (bool)host.GetValue(TwoStepProperty);

    /// <summary>Sets whether two clicks can connect visible ports.</summary>
    public static void SetTwoStep(FrameworkElement host, bool value) =>
        host.SetValue(TwoStepProperty, value);

    /// <summary>Identifies the <see cref="GetAllowReconnect"/> attached property.</summary>
    public static readonly DependencyProperty AllowReconnectProperty = DependencyProperty.RegisterAttached(
        "AllowReconnect", typeof(bool), typeof(Links), new PropertyMetadata(false, GestureChanged));

    /// <summary>Gets whether the selected curve has draggable ends.</summary>
    public static bool GetAllowReconnect(FrameworkElement host) =>
        (bool)host.GetValue(AllowReconnectProperty);

    /// <summary>Sets whether the selected curve has draggable ends.</summary>
    public static void SetAllowReconnect(FrameworkElement host, bool value) =>
        host.SetValue(AllowReconnectProperty, value);

    /// <summary>Identifies the <see cref="GetHighlightTargets"/> attached property.</summary>
    public static readonly DependencyProperty HighlightTargetsProperty = DependencyProperty.RegisterAttached(
        "HighlightTargets", typeof(bool), typeof(Links), new PropertyMetadata(false, GestureChanged));

    /// <summary>Gets whether visible ports indicate eligibility during an edit.</summary>
    public static bool GetHighlightTargets(FrameworkElement host) =>
        (bool)host.GetValue(HighlightTargetsProperty);

    /// <summary>Sets whether visible ports indicate eligibility during an edit.</summary>
    public static void SetHighlightTargets(FrameworkElement host, bool value) =>
        host.SetValue(HighlightTargetsProperty, value);

    /// <summary>Identifies the <see cref="GetEndpointExists"/> attached property.</summary>
    public static readonly DependencyProperty EndpointExistsProperty = DependencyProperty.RegisterAttached(
        "EndpointExists", typeof(Func<string, string?, bool>), typeof(Links), new PropertyMetadata(null, GestureChanged));

    /// <summary>Gets the optional model lookup for an endpoint and port, including recycled rows.</summary>
    public static Func<string, string?, bool>? GetEndpointExists(FrameworkElement host) =>
        (Func<string, string?, bool>?)host.GetValue(EndpointExistsProperty);

    /// <summary>Sets the optional model lookup for an endpoint and port, including recycled rows.</summary>
    public static void SetEndpointExists(FrameworkElement host, Func<string, string?, bool>? value) =>
        host.SetValue(EndpointExistsProperty, value);

    private static readonly DependencyPropertyKey PendingSourceKey = DependencyProperty.RegisterAttachedReadOnly(
        "PendingSource", typeof(string), typeof(Links), new PropertyMetadata(null));

    /// <summary>Identifies the read-only <see cref="GetPendingSource"/> attached property.</summary>
    public static readonly DependencyProperty PendingSourceProperty = PendingSourceKey.DependencyProperty;

    /// <summary>Gets the source ID while waiting for the second click.</summary>
    public static string? GetPendingSource(FrameworkElement host) =>
        (string?)host.GetValue(PendingSourceProperty);

    private static readonly DependencyPropertyKey PendingPortKey = DependencyProperty.RegisterAttachedReadOnly(
        "PendingPort", typeof(string), typeof(Links), new PropertyMetadata(null));

    /// <summary>Identifies the read-only <see cref="GetPendingPort"/> attached property.</summary>
    public static readonly DependencyProperty PendingPortProperty = PendingPortKey.DependencyProperty;

    /// <summary>Gets the source port while waiting for the second click.</summary>
    public static string? GetPendingPort(FrameworkElement host) =>
        (string?)host.GetValue(PendingPortProperty);

    private static readonly DependencyPropertyKey TargetHintKey = DependencyProperty.RegisterAttachedReadOnly(
        "TargetHint", typeof(LinkValidation), typeof(Links), new PropertyMetadata(null));

    /// <summary>Identifies the read-only <see cref="GetTargetHint"/> attached property.</summary>
    public static readonly DependencyProperty TargetHintProperty = TargetHintKey.DependencyProperty;

    /// <summary>Gets the provisional result for the port under the pointer.</summary>
    public static LinkValidation? GetTargetHint(FrameworkElement host) =>
        (LinkValidation?)host.GetValue(TargetHintProperty);

    /// <summary>Chooses a visible source or submits a visible destination in two-step mode.</summary>
    /// <returns>True when the source was armed or the edit was accepted.</returns>
    public static bool ChooseEndpoint(FrameworkElement host, string id, string? port = null) =>
        !Compatibility.IsBlank(id) && Session(host)?.Choose(new(id, port)) == true;

    /// <summary>Discards a pending click, drag or reconnection without editing the collection.</summary>
    public static void CancelEdit(FrameworkElement host) => Session(host)?.Cancel();

    internal static void Pending(FrameworkElement host, EndpointKey? key)
    {
        host.SetValue(PendingPortKey, key?.Port);
        host.SetValue(PendingSourceKey, key?.Id);
    }

    internal static void Hint(FrameworkElement host, LinkValidation? result)
    {
        if (!ReferenceEquals(GetTargetHint(host), result))
            host.SetValue(TargetHintKey, result);
    }

    private static void GestureChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) =>
        Session(sender)?.GestureChanged();
}

// A container may represent a different row by the time the pointer is released.
internal sealed class LinkDraft(EndpointKey fixedEnd, Link? original = null, bool movingSource = false)
{
    internal EndpointKey Fixed { get; } = fixedEnd;
    internal Link? Original { get; } = original;
    internal bool MovingSource { get; } = movingSource;

    internal Link Propose(EndpointKey other) => Original == null
        ? new Link(Fixed.Id, other.Id) { SourcePort = Fixed.Port, TargetPort = other.Port }
        : MovingSource ? Original with { Source = other.Id, SourcePort = other.Port }
        : Original with { Target = other.Id, TargetPort = other.Port };
}
