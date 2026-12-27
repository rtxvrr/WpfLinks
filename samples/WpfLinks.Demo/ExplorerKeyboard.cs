// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace WpfLinks.Demo;

public partial class ExplorerWindow
{
    internal sealed record PortChoice(LinkAddress Address, string Description);
    private bool keyUpdate;
    private Control? returnFocus;

    private void ConfigureKeys()
    {
        KeysTab.Checked += (_, _) => RefreshKeys();
        KeysTab.Unchecked += (_, _) =>
        {
            if (Links.IsKeyboardEditing(Surface))
                Links.CancelEdit(Surface);
            returnFocus = null;
            KeyPorts.ItemsSource = null;
        };
        Surface.AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler((_, _) => QueueKeyboard()));
        Surface.SizeChanged += (_, _) => QueueKeyboard();
        foreach (var group in groups.Values)
            group.PropertyChanged += (_, _) => QueueKeyboard();
        ReconnectToggle.Checked += (_, _) => QueueKeyboard();
        ReconnectToggle.Unchecked += (_, _) => QueueKeyboard();
        RoutePicker.SelectionChanged += (_, _) => QueueKeyboard();
        Connections.CollectionChanged += (_, _) => QueueKeyboard();
        Deactivated += (_, _) => QueueKeyboard();
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape && Links.IsKeyboardEditing(Surface))
            {
                CancelKey_Click(this, e);
                e.Handled = true;
            }
        };
    }

    private void QueueKeyboard()
    {
        if (keyUpdate || KeysTab.IsChecked != true)
            return;
        keyUpdate = true;
        Dispatcher.InvokeAsync(() =>
        {
            keyUpdate = false;
            if (KeysTab.IsChecked == true)
                RefreshKeys();
        }, DispatcherPriority.ContextIdle);
    }

    private void RefreshKeys()
    {
        var previous = KeyPorts.SelectedItem as PortChoice;
        var choices = Links.GetKeyboardChoices(Surface)
            .Select(address => new PortChoice(address, address.Port == null ? address.Id : $"{address.Id} · {address.Port}"))
            .ToList();
        bool editing = Links.IsKeyboardEditing(Surface);
        if (!KeyPorts.Items.Cast<PortChoice>().SequenceEqual(choices))
        {
            KeyPorts.ItemsSource = choices;
            KeyPorts.SelectedItem = choices.FirstOrDefault(c => c == previous) ?? choices.FirstOrDefault();
        }
        KeyHeading.Text = editing
            ? $"Fixed end {Links.GetPendingSource(Surface)} · {Links.GetPendingPort(Surface)}. {choices.Count} choices"
            : $"{choices.Count} visible sources";
        BeginKey.Content = editing ? "Confirm" : "Start";
        BeginKey.IsEnabled = choices.Count > 0;
        CancelKey.IsEnabled = editing;
        var selected = Links.GetSelectedLink(Surface);
        KeySelected.Text = selected == null ? "Choose a connection below the diagram." : DescribeMatch(selected).Spoken;
        RemoveKey.IsEnabled = InspectKey.IsEnabled = !editing && selected != null;
        MoveFromKey.IsEnabled = MoveToKey.IsEnabled = !editing && selected != null && Links.GetAllowReconnect(Surface);
        if (!editing)
            returnFocus = null;
    }

    private void KeyPortChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Links.IsKeyboardEditing(Surface))
            Links.PreviewKeyboardTarget(Surface, (KeyPorts.SelectedItem as PortChoice)?.Address);
    }

    private void KeyPressed(object sender, KeyEventArgs e)
    {
        if (e.IsRepeat && e.Key is Key.Enter or Key.R or Key.Delete)
        {
            e.Handled = true;
            return;
        }
        e.Handled = HandlePortKey(e.Key, Keyboard.Modifiers);
    }

    internal bool HandlePortKey(Key key, ModifierKeys modifiers)
    {
        if (modifiers == ModifierKeys.None && key == Key.Enter && BeginKey.IsEnabled)
            ChooseKey_Click(KeyPorts, new RoutedEventArgs());
        else if (key == Key.R && modifiers is ModifierKeys.None or ModifierKeys.Shift && MoveToKey.IsEnabled)
            MoveKey_Click(modifiers == ModifierKeys.Shift ? MoveFromKey : MoveToKey, new RoutedEventArgs());
        else if (key == Key.F && modifiers == ModifierKeys.None && InspectKey.IsEnabled)
            InspectKey_Click(KeyPorts, new RoutedEventArgs());
        else if (key == Key.Delete && modifiers == ModifierKeys.None && RemoveKey.IsEnabled)
            Links.DeleteSelected(Surface);
        else
            return false;
        return true;
    }

    private void ChooseKey_Click(object sender, RoutedEventArgs e)
    {
        if (KeyPorts.SelectedItem is not PortChoice choice)
            return;
        if (Links.IsKeyboardEditing(Surface))
        {
            var initiator = returnFocus;
            Links.ConfirmKeyboardEdit(Surface, choice.Address);
            CompleteKey(initiator);
        }
        else if (Links.BeginKeyboardEdit(Surface, choice.Address))
            SelectFirstPort((Control)sender);
        else
            RefreshKeys();
    }

    private void MoveKey_Click(object sender, RoutedEventArgs e)
    {
        if (Links.BeginKeyboardReconnect(Surface, ReferenceEquals(sender, MoveFromKey)))
            SelectFirstPort(KeyPorts.IsKeyboardFocusWithin ? KeyPorts : (Control)sender);
    }

    private void SelectFirstPort(Control initiator)
    {
        returnFocus = initiator.IsKeyboardFocusWithin ? initiator : null;
        RefreshKeys();
        if (KeyPorts.Items.Count != 0)
        {
            KeyPorts.SelectedIndex = 0;
            Links.PreviewKeyboardTarget(Surface, ((PortChoice)KeyPorts.SelectedItem).Address);
            if (returnFocus != null)
                FocusPort();
        }
        else if (returnFocus != null)
            CancelKey.Focus();
    }

    private void FocusPort()
    {
        if (KeyPorts.SelectedItem == null)
            return;
        KeyPorts.ScrollIntoView(KeyPorts.SelectedItem);
        KeyPorts.UpdateLayout();
        (KeyPorts.ItemContainerGenerator.ContainerFromItem(KeyPorts.SelectedItem) as ListBoxItem)?.Focus();
    }

    private void CancelKey_Click(object sender, RoutedEventArgs e)
    {
        var initiator = returnFocus;
        Links.CancelEdit(Surface);
        CompleteKey(initiator);
    }

    private void CompleteKey(Control? initiator)
    {
        RefreshKeys();
        if (initiator == KeyPorts)
            FocusPort();
        else if (initiator?.IsEnabled == true)
            initiator.Focus();
    }

    private void InspectKey_Click(object sender, RoutedEventArgs e)
    {
        var focused = IsKeyboardFocusWithin;
        var selected = Links.GetSelectedLink(Surface);
        FindTab.IsChecked = true;
        SearchSide.SelectedIndex = 0;
        SearchBox.Clear();
        if (Results.Items.Cast<Match>().FirstOrDefault(m => ReferenceEquals(m.Link, selected)) is { } entry)
        {
            Results.SelectedItem = entry;
            Results.ScrollIntoView(entry);
            if (focused)
            {
                Results.UpdateLayout();
                (Results.ItemContainerGenerator.ContainerFromItem(entry) as ListBoxItem)?.Focus();
            }
        }
    }
}
