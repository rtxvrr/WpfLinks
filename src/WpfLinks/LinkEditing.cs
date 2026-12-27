// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Input;

namespace WpfLinks;

public static partial class Links
{
    /// <summary>Identifies the <see cref="GetCreateCommand"/> attached property.</summary>
    public static readonly DependencyProperty CreateCommandProperty = DependencyProperty.RegisterAttached(
        "CreateCommand", typeof(ICommand), typeof(Links), new PropertyMetadata(null));

    /// <summary>Gets the command that owns creation, including replacement at a full port.</summary>
    public static ICommand? GetCreateCommand(FrameworkElement host) => (ICommand?)host.GetValue(CreateCommandProperty);

    /// <summary>Sets the command that owns creation, including replacement at a full port.</summary>
    public static void SetCreateCommand(FrameworkElement host, ICommand? value) =>
        host.SetValue(CreateCommandProperty, value);

    /// <summary>Identifies the <see cref="GetDeleteCommand"/> attached property.</summary>
    public static readonly DependencyProperty DeleteCommandProperty = DependencyProperty.RegisterAttached(
        "DeleteCommand", typeof(ICommand), typeof(Links), new PropertyMetadata(null));

    /// <summary>Gets the command that owns deletion.</summary>
    public static ICommand? GetDeleteCommand(FrameworkElement host) => (ICommand?)host.GetValue(DeleteCommandProperty);

    /// <summary>Sets the command that owns deletion.</summary>
    public static void SetDeleteCommand(FrameworkElement host, ICommand? value) =>
        host.SetValue(DeleteCommandProperty, value);

    /// <summary>Identifies the <see cref="GetReconnectCommand"/> attached property.</summary>
    public static readonly DependencyProperty ReconnectCommandProperty = DependencyProperty.RegisterAttached(
        "ReconnectCommand", typeof(ICommand), typeof(Links), new PropertyMetadata(null));

    /// <summary>Gets the command that owns reconnection.</summary>
    public static ICommand? GetReconnectCommand(FrameworkElement host) => (ICommand?)host.GetValue(ReconnectCommandProperty);

    /// <summary>Sets the command that owns reconnection.</summary>
    public static void SetReconnectCommand(FrameworkElement host, ICommand? value) =>
        host.SetValue(ReconnectCommandProperty, value);

    /// <summary>Identifies the <see cref="GetValidator"/> attached property.</summary>
    public static readonly DependencyProperty ValidatorProperty = DependencyProperty.RegisterAttached(
        "Validator", typeof(Func<LinkEdit, LinkValidation>), typeof(Links), new PropertyMetadata(null));

    /// <summary>Gets the final validator for a proposed edit.</summary>
    public static Func<LinkEdit, LinkValidation>? GetValidator(FrameworkElement host) => (Func<LinkEdit, LinkValidation>?)host.GetValue(ValidatorProperty);

    /// <summary>Sets the final validator for a proposed edit.</summary>
    public static void SetValidator(FrameworkElement host, Func<LinkEdit, LinkValidation>? value) =>
        host.SetValue(ValidatorProperty, value);

    /// <summary>Identifies the <see cref="GetHintFilter"/> attached property.</summary>
    public static readonly DependencyProperty HintFilterProperty = DependencyProperty.RegisterAttached(
        "HintFilter", typeof(Func<Link, LinkValidation>), typeof(Links), new PropertyMetadata(null, GestureChanged));

    /// <summary>Gets the lightweight preview filter, which never runs during commit.</summary>
    public static Func<Link, LinkValidation>? GetHintFilter(FrameworkElement host) => (Func<Link, LinkValidation>?)host.GetValue(HintFilterProperty);

    /// <summary>Sets the lightweight preview filter, which never runs during commit.</summary>
    public static void SetHintFilter(FrameworkElement host, Func<Link, LinkValidation>? value) =>
        host.SetValue(HintFilterProperty, value);

    /// <summary>Identifies the <see cref="GetUniqueness"/> attached property.</summary>
    public static readonly DependencyProperty UniquenessProperty = DependencyProperty.RegisterAttached(
        "Uniqueness", typeof(LinkUniqueness), typeof(Links), new PropertyMetadata(LinkUniqueness.Undirected, GestureChanged),
        value => value is LinkUniqueness mode && Enum.IsDefined(typeof(LinkUniqueness), mode));

    /// <summary>Gets the policy for repeated endpoint pairs.</summary>
    public static LinkUniqueness GetUniqueness(FrameworkElement host) => (LinkUniqueness)host.GetValue(UniquenessProperty);

    /// <summary>Sets the policy for repeated endpoint pairs.</summary>
    public static void SetUniqueness(FrameworkElement host, LinkUniqueness value) =>
        host.SetValue(UniquenessProperty, value);

    /// <summary>Identifies the <see cref="GetPortRules"/> attached property.</summary>
    public static readonly DependencyProperty PortRulesProperty = DependencyProperty.RegisterAttached(
        "PortRules", typeof(Func<string, string?, PortRule?>), typeof(Links), new PropertyMetadata(null, GestureChanged));

    /// <summary>Gets the rule provider by element and port ID, including virtualized rows.</summary>
    public static Func<string, string?, PortRule?>? GetPortRules(FrameworkElement host) => (Func<string, string?, PortRule?>?)host.GetValue(PortRulesProperty);

    /// <summary>Sets the rule provider by element and port ID, including virtualized rows.</summary>
    public static void SetPortRules(FrameworkElement host, Func<string, string?, PortRule?>? value) =>
        host.SetValue(PortRulesProperty, value);

    private static readonly DependencyPropertyKey LastResultKey = DependencyProperty.RegisterAttachedReadOnly(
        "LastResult", typeof(LinkValidation), typeof(Links), new PropertyMetadata(null));

    /// <summary>Identifies the read-only result of the last completed edit.</summary>
    public static readonly DependencyProperty LastResultProperty = LastResultKey.DependencyProperty;

    /// <summary>Gets the last result, or null until the first operation completes.</summary>
    public static LinkValidation? GetLastResult(FrameworkElement host) =>
        (LinkValidation?)host.GetValue(LastResultProperty);

    /// <summary>Occurs once on the host for each rejected submission, including repeated messages.</summary>
    public static readonly RoutedEvent EditRejectedEvent = EventManager.RegisterRoutedEvent(
        "EditRejected", RoutingStrategy.Direct, typeof(RoutedEventHandler), typeof(Links));

    /// <summary>Registers a handler for rejected edits. Read GetLastResult on the host for the reason.</summary>
    public static void AddEditRejectedHandler(FrameworkElement host, RoutedEventHandler handler) =>
        host.AddHandler(EditRejectedEvent, handler);

    /// <summary>Removes a rejected-edit handler from this host.</summary>
    public static void RemoveEditRejectedHandler(FrameworkElement host, RoutedEventHandler handler) =>
        host.RemoveHandler(EditRejectedEvent, handler);

    internal static void Report(FrameworkElement host, LinkValidation result)
    {
        host.SetValue(LastResultKey, result);
        if (!result.IsAllowed)
            host.RaiseEvent(new RoutedEventArgs(EditRejectedEvent, host));
    }

    /// <summary>Dismisses feedback from the previous request without submitting another edit.</summary>
    public static void ClearResult(FrameworkElement host) => host.ClearValue(LastResultKey);
}
