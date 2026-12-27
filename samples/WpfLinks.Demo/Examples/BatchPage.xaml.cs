// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace WpfLinks.Demo;

public partial class BatchPage : UserControl
{
    internal sealed class Track(int number) : INotifyPropertyChanged
    {
        public string Id { get; } = $"Track {number:000}";
        internal bool Locked => number > 95;
        public string Status { get; private set; } = "";
        public event PropertyChangedEventHandler? PropertyChanged;

        internal void Show(string status)
        {
            if (status == Status)
                return;
            Status = status;
            PropertyChanged?.Invoke(this, new(nameof(Status)));
        }
    }

    private readonly Track[] tracks = Enumerable.Range(1, 100).Select(n => new Track(n)).ToArray();
    private readonly Stack<Link[]> history = new();
    private static readonly LinkAppearance PendingStyle = new() { Stroke = Brushes.DarkGoldenrod, Dashed = true };
    internal Link[] Model { get; private set; } = [];
    internal LinkBatch? Plan { get; private set; }

    public BatchPage()
    {
        InitializeComponent();
        Tracks.ItemsSource = tracks;
        Links.SetConnectionFilter(Host, _ => false);
        Links.SetIsSelectionEnabled(Host, false);
        Tracks.SelectionChanged += (_, _) => Discard("Selection changed. Preview the selected pairs.");
        Destination.SelectionChanged += (_, _) => Discard("Destination changed. Preview again.");
        Reset_Click(this, new RoutedEventArgs());
    }

    private void SelectAll_Click(object sender, RoutedEventArgs e) => Tracks.SelectAll();
    private void Clear_Click(object sender, RoutedEventArgs e) => Tracks.UnselectAll();

    private void Reset_Click(object sender, RoutedEventArgs e)
    {
        history.Clear();
        Model = tracks.Where((_, i) => i % 10 == 0).Select(row => new Link(row.Id, "Main bus").WithPorts("out", "in")).ToArray();
        Destination.SelectedIndex = 0;
        Tracks.SelectAll();
        Preview_Click(this, e);
    }

    private void Preview_Click(object sender, RoutedEventArgs e)
    {
        var selected = Tracks.SelectedItems.Cast<Track>().ToHashSet();
        var blocked = tracks.Where(row => row.Locked).Select(row => row.Id).ToHashSet(StringComparer.Ordinal);
        string bus = Destination.SelectedIndex == 1 ? "Spare bus" : "Main bus";
        var proposals = tracks.Where(selected.Contains).Select(row => new Link(row.Id, bus).WithPorts("out", "in"));
        Plan = new LinkBatch(Model, proposals, validate: link => blocked.Contains(link.Source)
            ? LinkValidation.Reject("locked", "This track is locked.") : LinkValidation.Allowed);
        var byId = Plan.Items.ToDictionary(i => i.Proposal.Source, i => i.Result);
        foreach (var row in tracks)
            row.Show(byId.TryGetValue(row.Id, out var result) ? result.Code switch
            {
                "duplicate" => "Already linked",
                "locked" => "Locked",
                _ => "Ready"
            } : "");
        var staged = Plan.Items.Where(i => i.Result.IsAllowed).Select(i => i.Proposal)
            .ToHashSet(ReferenceEqualityComparer.Instance);
        Links.SetStyleResolver(Host, link => staged.Contains(link) ? PendingStyle : null);
        Links.SetConnections(Host, new ObservableCollection<Link>(Plan.Result(true)));
        Summary.Text = $"{Plan.Valid} ready   ·   {Plan.Duplicates} duplicates   ·   {Plan.Rejected} blocked";
        Notice.Text = $"{Model.Length} saved. Tracks 096–100 are locked. Select multiple rows using Shift or Ctrl.";
        Atomic.IsEnabled = Partial.IsEnabled = Plan.Items.Count != 0;
        Cancel.IsEnabled = true;
        Undo.IsEnabled = history.Count != 0;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => Discard("Cancelled. The saved routes are unchanged.");

    private void Discard(string message)
    {
        Plan = null;
        Links.SetStyleResolver(Host, null);
        Links.SetConnections(Host, new ObservableCollection<Link>(Model));
        foreach (var row in tracks)
            row.Show(row.Locked ? "Locked" : "");
        Notice.Text = message;
        Summary.Text = $"{Model.Length} saved   ·   {Tracks.SelectedItems.Count} selected";
        Atomic.IsEnabled = Partial.IsEnabled = Cancel.IsEnabled = false;
        Undo.IsEnabled = history.Count != 0;
    }

    private void Apply_Click(object sender, RoutedEventArgs e)
    {
        if (Plan == null)
            return;
        if (!Plan.Matches(Model))
        {
            Discard("The saved routes changed. Preview again.");
            return;
        }
        var result = Plan.Result(ReferenceEquals(sender, Partial));
        int added = result.Count - Model.Length;
        if (added == 0)
        {
            Notice.Text = "No routes were added. Review the duplicates and locked tracks.";
            return;
        }
        history.Push(Model);
        Model = result.ToArray();
        Discard($"Added {added} routes. Undo restores the previous order.");
    }

    private void Undo_Click(object sender, RoutedEventArgs e)
    {
        if (history.TryPop(out var previous))
        {
            Model = previous;
            Discard("Restored the original records and their order.");
        }
    }
}
