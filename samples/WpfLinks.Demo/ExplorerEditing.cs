// SPDX-License-Identifier: MPL-2.0
using System.Windows;

namespace WpfLinks.Demo;

public partial class ExplorerWindow
{
    private int sequence;
    public EditHistory History { get; }

    private void ConfigureEdits()
    {
        Links.SetNewLinkId(Surface, () => $"L{++sequence:D3}");
        Links.SetValidator(Surface, ValidateEdit);
        Links.SetEndpointExists(Surface, EndpointExists);
        Links.SetGroupExpanded(Surface, id => groups.TryGetValue(id, out var group) ? group.IsExpanded : null);
        Links.SetGroupExpansionChanged(Surface, (id, expanded) =>
        {
            if (groups.TryGetValue(id, out var group))
                group.IsExpanded = expanded;
        });
        DelaySlider.ValueChanged += (_, e) => Links.SetHoverDelay(Surface, TimeSpan.FromMilliseconds(e.NewValue));
        Links.SetHintFilter(Surface, CheckTarget);
        PairPicker.SelectionChanged += (_, _) => UpdateRules();
        DirectionPicker.SelectionChanged += (_, _) => UpdateRules();
        CapacityPicker.SelectionChanged += (_, _) => UpdateRules();
        LockToggle.Checked += (_, _) => UpdateRules();
        LockToggle.Unchecked += (_, _) => UpdateRules();
        UpdateRules();
    }

    private bool EndpointExists(string id, string? port)
    {
        // The model still owns a row after WPF recycles its container.
        if (groups.ContainsKey(id))
            return port == "Group";
        if (id == "Studio camera")
            return port is "Video" or "Audio";
        return inputs.Contains(id) && port == "Out" || outputs.Contains(id) && port == "In";
    }

    private LinkValidation CheckTarget(Link proposal)
    {
        if (History.IsLocked)
            return LinkValidation.Reject("locked", "Unlock edits to connect these ports.");
        return ConnectionFilter(proposal)
            ? LinkValidation.Allowed
            : LinkValidation.Reject("column", "Choose a port in the other column.");
    }

    private void CancelEdit_Click(object sender, RoutedEventArgs e) => Links.CancelEdit(Surface);

    private LinkValidation ValidateEdit(LinkEdit edit)
    {
        if (ConflictToggle.IsChecked != true)
            return LinkValidation.Allowed;
        ConflictToggle.IsChecked = false;
        return LinkValidation.Reject("version-conflict", "Version conflict. No change was saved. Try again.");
    }

    private void UpdateRules()
    {
        QueueKeyboard();
        Links.ClearResult(Surface);
        var mode = PairPicker.SelectedIndex switch
        {
            1 => LinkUniqueness.Directed,
            2 => LinkUniqueness.Parallel,
            _ => LinkUniqueness.Undirected
        };
        Links.SetUniqueness(Surface, mode);
        bool match = DirectionPicker.SelectedIndex == 2;
        bool both = DirectionPicker.SelectedIndex == 1;
        var leftRule = both ? PortDirection.Any : PortDirection.Output;
        var rightRule = both ? PortDirection.Any : PortDirection.Input;
        int limit = CapacityPicker.SelectedIndex > 0 ? 1 : 0;
        var overflow = CapacityPicker.SelectedIndex == 2 ? PortOverflow.Replace : PortOverflow.Reject;
        var feed = new PortRule(leftRule);
        var output = new PortRule(rightRule, capacity: limit, overflow: overflow);
        var feeds = new[] { new PortRule(leftRule, "A"), new PortRule(leftRule, "B") };
        var destinations = new[] { new PortRule(rightRule, "A", limit, overflow),
            new PortRule(rightRule, "B", limit, overflow) };
        Links.SetPortRules(Surface, (id, port) =>
        {
            bool source = inputs.Contains(id);
            if (!match || port == "Group")
                return source ? feed : output;
            int type = char.IsDigit(id[^1]) ? (id[^1] - '0') % 2 :
                port == "Video" || id == "Preview" ? 0 : 1;
            return source ? feeds[type] : destinations[type];
        });
        RuleNote.Text = match
            ? left != null ? "Match odd to odd or even to even. Groups accept either type."
                           : "Camera video goes to Preview. Other ports carry audio. Groups accept either type."
            : mode == LinkUniqueness.Parallel ? "Repeat a pair to add a separate line with its own ID."
            : mode == LinkUniqueness.Directed && !both ? "Choose Both directions to add a return path."
            : both ? "Start in either column. End in the other column."
            : "Drag from a source to a destination. Group ports also accept links.";
    }

    private void SelectLink(Link? item)
    {
        int index = -1;
        if (item != null)
            for (int i = 0; i < Connections.Count; i++)
                if (ReferenceEquals(Connections[i], item))
                {
                    index = i;
                    break;
                }
        RoutePicker.SelectedIndex = index;
    }

    private void Undo_Click(object sender, RoutedEventArgs e)
    {
        Links.ClearResult(Surface);
        History.Undo();
    }

    private void Redo_Click(object sender, RoutedEventArgs e)
    {
        Links.ClearResult(Surface);
        History.Redo();
    }
}
