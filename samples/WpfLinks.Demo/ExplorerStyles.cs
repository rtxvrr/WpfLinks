// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Media;

namespace WpfLinks.Demo;

public partial class ExplorerWindow
{
    private static readonly string[] StatusKeys = ["Default", "Pending", "Confirmed", "Conflict"];
    private readonly Dictionary<Link, int> states = new(ReferenceEqualityComparer.Instance);
    private bool reflecting;

    private void ConfigureStyles()
    {
        SymbolPicker.SelectionChanged += (_, _) =>
        {
            if (SymbolPicker.SelectedIndex == 0)
                Resources.Remove("PortIcon");
            else
                Resources["PortIcon"] = Geometry.Parse(SymbolPicker.SelectedIndex switch
                {
                    1 => "M0,6 L6,0 12,6 6,12 Z",
                    2 => "M0,0 H12 V12 H0 Z M4,4 H8 V8 H4 Z",
                    _ => "M3,0 H9 L12,6 9,12 H3 L0,6 Z"
                });
        };
        DataStyleToggle.Checked += (_, _) => ApplyStyle();
        DataStyleToggle.Unchecked += (_, _) => ApplyStyle();
        StatePicker.SelectionChanged += (_, _) =>
        {
            if (reflecting || RoutePicker.SelectedItem is not Link current)
                return;
            states[current] = StatePicker.SelectedIndex;
            DataStyleToggle.IsChecked = true;
            Links.InvalidateStyle(Surface, current);
            UpdateStatus();
        };
        Unselect.Click += (_, _) => RoutePicker.SelectedIndex = -1;
        RoutePicker.SelectionChanged += (_, _) => UpdateStatus();
        Connections.CollectionChanged += (_, e) =>
        {
            if (e.Action == System.Collections.Specialized.NotifyCollectionChangedAction.Reset)
                states.Clear();
            if (e.OldItems == null || e.Action == System.Collections.Specialized.NotifyCollectionChangedAction.Move)
                return;
            foreach (Link old in e.OldItems)
                if (states.Remove(old, out int state) && e.NewItems is { Count: 1 } && e.NewItems[0] is Link next)
                    states[next] = state;
        };
        UpdateStatus();
    }

    private int State(Link link)
    {
        if (states.TryGetValue(link, out int value))
            return value;
        int sum = 0;
        foreach (char c in link.Source)
            sum += c;
        return sum % 3 + 1;
    }

    private LinkAppearance? StatusStyle(int index) =>
        index > 0 ? TryFindResource(StatusKeys[index]) as LinkAppearance : null;

    private LinkAppearance? ResolveStyle(Link link) => DataStyleToggle.IsChecked == true ? StatusStyle(State(link)) : null;

    private void ApplyStyle()
    {
        Links.SetStyleResolver(Surface, DataStyleToggle.IsChecked == true ? ResolveStyle : null);
        Links.InvalidateStyle(Surface);
    }

    private void UpdateStatus()
    {
        reflecting = true;
        var link = RoutePicker.SelectedItem as Link;
        StatePicker.IsEnabled = Unselect.IsEnabled = link != null;
        StatePicker.SelectedIndex = link == null ? 0 : State(link);
        StatusPatch.Background = StatusStyle(StatePicker.SelectedIndex)?.Stroke ?? Links.GetStroke(Surface);
        reflecting = false;
    }
}
