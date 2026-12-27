// SPDX-License-Identifier: MPL-2.0
using System.ComponentModel;
using System.Windows;
using System.Windows.Input;

namespace WpfLinks.Demo;

public partial class ExplorerWindow
{
    public IReadOnlyList<Gesture> Gestures { get; } =
    [
        new("Drag", ModifierKeys.None),
        new("Shift + drag", ModifierKeys.Shift),
        new("Ctrl + K + drag", ModifierKeys.Control, Key.K),
        new("Custom…", ModifierKeys.None, isCustom: true)
    ];

    private void ConfigureGestures()
    {
        KeyPicker.ItemsSource = Enum.GetValues<Key>().Distinct().Where(k => k == Key.None ||
            k is not (Key.Escape or Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt
            or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin) && KeyInterop.VirtualKeyFromKey(k) > 0).ToArray();
        KeyPicker.SelectedItem = Key.None;
        ButtonPicker.ItemsSource = Enum.GetValues<MouseButton>();
        ButtonPicker.SelectedItem = MouseButton.Left;
        KeyPicker.SelectionChanged += Update;
        ButtonPicker.SelectionChanged += Update;
        foreach (var toggle in new[] { HoldCtrl, HoldAlt, HoldShift, HoldWin })
        {
            toggle.Checked += Update;
            toggle.Unchecked += Update;
        }

        void Update(object sender, RoutedEventArgs args)
        {
            if (KeyPicker.SelectedItem is not Key key || ButtonPicker.SelectedItem is not MouseButton button)
                return;
            var modifiers = ModifierKeys.None;
            if (HoldCtrl.IsChecked == true) modifiers |= ModifierKeys.Control;
            if (HoldAlt.IsChecked == true) modifiers |= ModifierKeys.Alt;
            if (HoldShift.IsChecked == true) modifiers |= ModifierKeys.Shift;
            if (HoldWin.IsChecked == true) modifiers |= ModifierKeys.Windows;
            Gestures[^1].Set(modifiers, key, button);
        }
    }
}

public sealed class Gesture(string name, ModifierKeys modifiers, Key key = Key.None, bool isCustom = false)
    : INotifyPropertyChanged
{
    public string Name { get; } = name;
    public bool IsCustom { get; } = isCustom;
    public string Hint { get; private set; } = isCustom ? "Left drag" : name;
    public ModifierKeys Modifiers { get; private set; } = modifiers;
    public Key ActivationKey { get; private set; } = key;
    public MouseButton Button { get; private set; } = MouseButton.Left;
    public event PropertyChangedEventHandler? PropertyChanged;

    internal void Set(ModifierKeys held, Key extra, MouseButton button)
    {
        Modifiers = held;
        ActivationKey = extra;
        Button = button;
        List<string> parts = [];
        if (held.HasFlag(ModifierKeys.Control)) parts.Add("Ctrl");
        if (held.HasFlag(ModifierKeys.Alt)) parts.Add("Alt");
        if (held.HasFlag(ModifierKeys.Shift)) parts.Add("Shift");
        if (held.HasFlag(ModifierKeys.Windows)) parts.Add("Win");
        if (extra != Key.None) parts.Add(extra.ToString());
        parts.Add(button + " drag");
        Hint = string.Join(" + ", parts);
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null));
    }
}
