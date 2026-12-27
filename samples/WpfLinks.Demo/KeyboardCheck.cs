// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;

namespace WpfLinks.Demo;

internal static partial class DemoCheck
{
    private static async Task CheckKeyboard(bool input)
    {
        var demo = new ExplorerWindow();
        ShowOffScreen(demo);
        await Idle();
        var host = demo.Surface;
        var original = demo.Connections.ToArray();
        demo.KeysTab.IsChecked = true;
        await Idle();
        void Choose(string id, string port)
        {
            demo.KeyPorts.SelectedItem = demo.KeyPorts.Items.Cast<ExplorerWindow.PortChoice>()
                .Single(c => c.Address == new LinkAddress(id, port));
        }
        void Press(Key key, ModifierKeys modifiers = ModifierKeys.None) =>
            Require(demo.HandlePortKey(key, modifiers), $"The port list rejected {key}.");
        Choose("Studio camera", "Video");
        Press(Key.Enter);
        Require(Links.IsKeyboardEditing(host) && !Links.GetTwoStep(host) && !host.IsMouseCaptured &&
            !Links.GetKeyboardChoices(host).Contains(new("Preview", "In")), "Invalid keyboard targets.");
        demo.CancelKey.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Require(!Links.IsKeyboardEditing(host) && demo.Connections.SequenceEqual(original), "Cancel wrote a link.");
        Choose("Studio camera", "Audio");
        Press(Key.Enter);
        Choose("Preview", "In");
        Press(Key.Enter);
        await Idle();
        var added = demo.Connections[^1];
        Require(added.SourcePort == "Audio" && added.Target == "Preview" && added.Id != null &&
            ReferenceEquals(Links.GetSelectedLink(host), added), "Keyboard creation changed the port.");
        Press(Key.R);
        Choose("Archive", "In");
        Press(Key.Enter);
        await Idle();
        Press(Key.R, ModifierKeys.Shift);
        Choose("Desk mic", "Out");
        Press(Key.Enter);
        await Idle();
        var moved = demo.Connections[^1];
        Require(moved.Id == added.Id && moved.Source == "Desk mic" && moved.Target == "Archive",
            "Keyboard reconnection changed a different record.");
        Press(Key.F);
        Require(demo.Results.SelectedItem is ExplorerWindow.Match item && ReferenceEquals(item.Link, moved),
            "Inspect did not preserve the record.");
        demo.KeysTab.IsChecked = true;
        Press(Key.Delete);
        await Idle();
        Require(original.SequenceEqual(demo.Connections, ReferenceEqualityComparer.Instance),
            "Keyboard deletion removed another link.");
        if (input)
        {
            demo.Activate();
            await Idle();
            Choose("Studio camera", "Audio");
            demo.BeginKey.Focus();
            demo.BeginKey.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Require(demo.KeyPorts.IsKeyboardFocusWithin, "Focus did not reach the eligible targets.");
            demo.CancelKey.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Require(demo.BeginKey.IsKeyboardFocused, "Cancel lost the initiating control.");
            demo.BeginKey.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            demo.BeginKey.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Require(demo.BeginKey.IsKeyboardFocused, "Confirmation lost the initiating control.");
            demo.FindTab.IsChecked = true;
            demo.SearchBox.Focus();
            demo.SearchBox.Text = "abc";
            demo.SearchBox.CaretIndex = 0;
            int count = demo.Connections.Count;
            EditingCommands.MoveRightByCharacter.Execute(null, demo.SearchBox);
            EditingCommands.Delete.Execute(null, demo.SearchBox);
            Require(demo.SearchBox.Text == "ac" && demo.Connections.Count == count, "Editor keys changed the diagram.");
        }
        demo.Close();
    }
}
