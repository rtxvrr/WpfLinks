// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Media;

namespace WpfLinks.Demo;

public partial class ExplorerWindow
{
    private static readonly string[] StatusKeys = ["Default", "Pending", "Confirmed", "Conflict"];
    private readonly Dictionary<Link, int> states = new(ReferenceEqualityComparer.Instance);
    private bool reflecting;

    internal byte[] VisibleSvg() => SceneSvg.Render(Experimental.LinkScene.Capture(Surface));

    private void ExportSvg_Click(object sender, RoutedEventArgs e) =>
        ExportStatus.Text = SceneSvg.Save(this, VisibleSvg());

    private void ConfigureStyles()
    {
        StartPicker.ItemsSource = EndPicker.ItemsSource = Enum.GetValues<LinkMarker>();
        StartPicker.SelectedIndex = EndPicker.SelectedIndex = 0;
        StartPicker.SelectionChanged += (_, _) => ApplyStyle();
        EndPicker.SelectionChanged += (_, _) => ApplyStyle();
        MarkerSize.ValueChanged += (_, _) => ApplyStyle();
        Dashes.Checked += (_, _) => ApplyStyle();
        Dashes.Unchecked += (_, _) => ApplyStyle();
        CaptionPicker.SelectionChanged += (_, _) => ApplyStyle();
        OnlySelection.Checked += (_, _) => ApplyStyle();
        OnlySelection.Unchecked += (_, _) => ApplyStyle();
        CaptionPosition.ValueChanged += (_, _) => ApplyStyle();
        CaptionOffset.ValueChanged += (_, _) => ApplyStyle();
        CaptionWidth.ValueChanged += (_, _) => ApplyStyle();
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

    private bool Decorated => StartPicker.SelectedIndex > 0 || EndPicker.SelectedIndex > 0 ||
        Dashes.IsChecked == true || CaptionPicker.SelectedIndex > 0;

    private LinkAppearance? ResolveStyle(Link link)
    {
        var style = DataStyleToggle.IsChecked == true ? StatusStyle(State(link)) : null;
        if (!Decorated)
            return style;
        return new LinkAppearance
        {
            Stroke = style?.Stroke,
            Thickness = style?.Thickness ?? 0,
            StartMarker = (LinkMarker)StartPicker.SelectedItem,
            EndMarker = (LinkMarker)EndPicker.SelectedItem,
            MarkerSize = MarkerSize.Value,
            Dashed = Dashes.IsChecked == true,
            Label = CaptionPicker.SelectedIndex switch
            {
                1 => StatusKeys[State(link)],
                2 => $"{link.Source} → {link.Target}",
                3 => $"{link.SourcePort} → {link.TargetPort}",
                _ => null
            },
            LabelPosition = CaptionPosition.Value,
            LabelOffset = new Vector(0, CaptionOffset.Value),
            LabelMaxWidth = CaptionWidth.Value,
            LabelOnlyWhenSelected = OnlySelection.IsChecked == true
        };
    }

    private void ApplyStyle()
    {
        Links.SetStyleResolver(Surface, DataStyleToggle.IsChecked == true || Decorated ? ResolveStyle : null);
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
