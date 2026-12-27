// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace WpfLinks.Demo;

public partial class ComparePage : UserControl
{
    private readonly ObservableCollection<Link> saved =
    [
        new Link("Camera", "Monitor").WithId("L1"),
        new Link("Mic", "Archive").WithId("L2"),
        new Link("Desk", "Stream").WithId("L3")
    ];
    private readonly ObservableCollection<Link> working = [];
    private readonly LinkAppearance removed = new() { Stroke = Brushes.Firebrick, Dashed = true, Label = "Removed" };
    private readonly LinkAppearance added = new() { Stroke = Brushes.Teal, Label = "Added" };
    private readonly LinkAppearance moved = new() { Stroke = Brushes.Indigo, Label = "Reconnected" };
    private readonly Dictionary<Link, LinkAppearance> markers = new(ReferenceEqualityComparer.Instance);
    private int sequence = 4;
    private bool batching;
    internal IReadOnlyList<LinkDifference> Changes { get; private set; } = [];

    public ComparePage()
    {
        InitializeComponent();
        Links.SetParents(Host, [new("Camera", "Capture"), new("Mic", "Capture"),
            new("Player", "Playback"), new("Desk", "Playback")]);
        Links.SetNewLinkId(Host, () => $"L{++sequence}");
        Links.SetConnectionFilter(Host, link => Group(link) != null && link.Target is "Monitor" or "Archive" or "Stream");
        Links.SetValidator(Host, _ => Original.IsChecked == true
            ? LinkValidation.Reject("saved", "The saved snapshot is read-only.") : LinkValidation.Allowed);
        Links.SetStyleResolver(Host, link => markers.GetValueOrDefault(link));
        Original.Checked += (_, _) => ShowSnapshot();
        Original.Unchecked += (_, _) => ShowSnapshot();
        WithIds.Checked += (_, _) => Compare();
        WithIds.Unchecked += (_, _) => Compare();
        working.CollectionChanged += (_, _) => { if (!batching) Compare(); };
        Example_Click(this, new RoutedEventArgs());
    }

    private static string? Group(Link link) => link.Source switch
    {
        "Camera" or "Mic" => "Capture",
        "Desk" or "Player" => "Playback",
        _ => null
    };

    private static string Describe(Link link) => $"{link.Source} → {link.Target}";

    private void Compare()
    {
        Changes = LinkComparison.Compare(saved, working, WithIds.IsChecked == true)
            .OrderBy(change => Group(change.After ?? change.Before!)).ToList();
        markers.Clear();
        Report.Items.Clear();
        foreach (var change in Changes)
        {
            if (change.Before != null)
                markers[change.Before] = change.After == null ? removed : moved;
            if (change.After != null)
                markers[change.After] = change.Before == null ? added : moved;
            var link = change.After ?? change.Before!;
            var pair = change.Before != null && change.After != null
                ? $"{Describe(change.Before)}   ↦   {Describe(change.After)}" : Describe(link);
            Report.Items.Add($"{Group(link)}   ·   {change.Change}   ·   {pair}");
        }
        int Count(LinkChange kind) => Changes.Count(change => change.Change == kind);
        Summary.Text = $"{Count(LinkChange.Added)} added    {Count(LinkChange.Removed)} removed    " +
            $"{Count(LinkChange.Reconnected)} reconnected";
        Links.InvalidateStyle(Host);
    }

    private void ShowSnapshot()
    {
        Links.SetConnections(Host, Original.IsChecked == true ? saved : working);
        Links.SetAllowReconnect(Host, Original.IsChecked != true);
    }

    private void ExampleSelected(object sender, SelectionChangedEventArgs e)
    {
        if (Report.SelectedIndex < 0)
            return;
        var change = Changes[Report.SelectedIndex];
        if (change.After == null || change.Before == null)
            Original.IsChecked = change.After == null;
        Links.SetSelectedLink(Host, Original.IsChecked == true ? change.Before : change.After);
    }

    private void Load(IEnumerable<Link> snapshot)
    {
        batching = true;
        working.Clear();
        foreach (var link in snapshot)
            working.Add(link);
        batching = false;
        Original.IsChecked = false;
        ShowSnapshot();
        Compare();
    }

    private void Example_Click(object sender, RoutedEventArgs e) =>
        Load([saved[0] with { Target = "Archive" }, saved[2], new Link("Player", "Monitor").WithId("L4")]);

    private void Revert_Click(object sender, RoutedEventArgs e) => Load(saved);

    private void Reverse_Click(object sender, RoutedEventArgs e)
    {
        foreach (Panel panel in new Panel[] { Live, Playback, Sinks })
        {
            var child = panel.Children[0];
            panel.Children.RemoveAt(0);
            panel.Children.Add(child);
        }
        Load(working.Reverse().ToArray());
    }

    private void Style_Click(object sender, RoutedEventArgs e) =>
        Load(working.Select(link => link with { Shape = link.Shape == LinkShape.Wave ? LinkShape.Arc : LinkShape.Wave,
            Color = Colors.DarkOrchid, Thickness = 3.5 }).ToArray());
}
