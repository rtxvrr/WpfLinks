// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace WpfLinks.Demo;

public partial class ExplorerWindow
{
    internal sealed record Match(Link Link, string From, string To, string Detail, string Spoken);

    private sealed class Inspector(Action<IReadOnlyList<LinkCandidate>> show) : ICommand
    {
        public event EventHandler? CanExecuteChanged { add { } remove { } }
        public bool CanExecute(object? parameter) => parameter is IReadOnlyList<LinkCandidate> { Count: > 0 };
        public void Execute(object? parameter) => show((IReadOnlyList<LinkCandidate>)parameter!);
    }

    private IReadOnlyList<LinkCandidate>? candidates;
    private readonly Dictionary<Link, string> remoteByLink = new(ReferenceEqualityComparer.Instance);
    private bool findQueued;
    private void ConfigureSearch()
    {
        FindTab.Checked += (_, _) => Search();
        Links.SetInspectCommand(Surface, new Inspector(Inspect));
        Links.AddEditRejectedHandler(Surface, AnnounceRejection);
        Surface.AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler((_, _) =>
        {
            QueueFocusCount();
            if (remoteByLink.Count > 0)
                QueueSearch();
        }));
        FindTab.Unchecked += (_, _) =>
        {
            ClearInspection();
            ClearFocusFilter();
            Results.ItemsSource = null;
        };
        Results.SelectionChanged += (_, _) =>
        {
            var link = (Results.SelectedItem as Match)?.Link;
            Links.SetPreviewLink(Surface, candidates == null ? null : link);
            RevealResult.Content = link != null && remoteByLink.ContainsKey(link) ? "Show far end" : "Show both ends";
        };
        AllResults.Click += (_, _) => { ClearInspection(); Search(); };
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape && focusId != null)
            {
                ClearFocusFilter();
                e.Handled = true;
            }
            else if (e.Key == Key.Escape && candidates != null)
            {
                ClearInspection();
                Search();
                e.Handled = true;
            }
        };
        SearchBox.TextChanged += (_, _) => Search();
        SearchSide.SelectionChanged += (_, _) => Search();
        Connections.CollectionChanged += (_, _) => QueueSearch();
        foreach (var group in groups.Values)
            group.PropertyChanged += (_, _) => QueueSearch();
    }

    internal int RejectionAnnouncements { get; private set; }

    private void AnnounceRejection(object sender, RoutedEventArgs e)
    {
        if (Links.GetLastResult(Surface) is not { IsAllowed: false } rejection)
            return;
        var peer = UIElementAutomationPeer.CreatePeerForElement(this);
        if (peer == null)
            return;
        peer.RaiseNotificationEvent(AutomationNotificationKind.ActionAborted,
            AutomationNotificationProcessing.All, rejection.Message, "WpfLinks.Edit");
        ++RejectionAnnouncements;
    }

    private void ClearInspection()
    {
        candidates = null;
        remoteByLink.Clear();
        AllResults.Visibility = Visibility.Collapsed;
        Links.SetPreviewLink(Surface, null);
    }

    private void Inspect(IReadOnlyList<LinkCandidate> items)
    {
        candidates = items;
        remoteByLink.Clear();
        foreach (var item in items)
            if (item.RemoteSource is bool source)
                remoteByLink[item.Link] = source ? item.Link.Source : item.Link.Target;
        AllResults.Visibility = Visibility.Visible;
        FindTab.IsChecked = true;
        SearchSide.SelectedIndex = 0;
        SearchBox.Clear();
        Search();
    }

    private string VisibleParent(string id) => Ancestors(id).LastOrDefault(g => !g.IsExpanded)?.Id ?? id;

    private string Distance(string id)
    {
        var visible = VisibleParent(id);
        var column = inputs.Contains(id) ? left : right;
        if (column != null)
        {
            int rows = column.RowsAway(visible);
            return rows == 0 ? "In view" : $"{Math.Abs(rows)} rows {(rows < 0 ? "above" : "below")}";
        }
        var viewer = inputs.Contains(id) ? StudioLeft : StudioRight;
        var element = Descendants(viewer).FirstOrDefault(e => Links.GetId(e) == visible);
        if (element == null)
            return "Outside the view";
        double y = element.TranslatePoint(new Point(0, element.RenderSize.Height / 2), viewer).Y;
        return y < 0 ? $"{-y:0} DIP above" : y > viewer.ViewportHeight
            ? $"{y - viewer.ViewportHeight:0} DIP below" : "In view";
    }

    private void QueueSearch()
    {
        QueueFocusCount();
        if (findQueued || FindTab.IsChecked != true)
            return;
        findQueued = true;
        Dispatcher.InvokeAsync(() =>
        {
            findQueued = false;
            if (FindTab.IsChecked == true)
                Search();
        }, DispatcherPriority.ContextIdle);
    }

    private IEnumerable<Group> Ancestors(string id)
    {
        while (parentById.TryGetValue(id, out var group))
        {
            yield return group;
            id = group.Id;
        }
    }

    private string ContextLabel(string id) =>
        string.Join(" / ", Ancestors(id).Reverse().Select(g => g.Id + (g.IsExpanded ? "" : " (closed)")));

    private string SearchLabel(string id, string? port)
    {
        // Labels and translations belong to the application, not the saved identifiers.
        string display = id switch
        {
            "Studio camera" => "Камера студии",
            "Preview" => "Предпросмотр",
            "Mix bus" => "Микшер",
            _ when id.StartsWith("Feed ", StringComparison.Ordinal) => "Источник " + id[5..],
            _ when id.StartsWith("Output ", StringComparison.Ordinal) => "Приёмник " + id[7..],
            _ => id
        };
        return display + " " + ContextLabel(id);
    }

    private Match DescribeMatch(Link link)
    {
        var from = $"{link.Source} · {link.SourcePort}";
        var to = $"{link.Target} · {link.TargetPort}";
        string detail = string.Join(" → ", new[] { ContextLabel(link.Source), ContextLabel(link.Target) }
            .Where(s => s.Length > 0));
        if (link.Id != null)
            detail = $"{link.Id}  {detail}";
        if (remoteByLink.TryGetValue(link, out string? remote))
            detail = $"{(remote == link.Source ? "Source" : "Target")} · {Distance(remote)}  {detail}";
        string DescribeEnd(string id, string? port)
        {
            var name = port == null ? id : $"{id}, port {port}";
            foreach (var group in Ancestors(id))
                name += group.IsExpanded ? $", in {group.Id}" : $", in closed group {group.Id}";
            return name;
        }

        string spoken = $"From {DescribeEnd(link.Source, link.SourcePort)}. To {DescribeEnd(link.Target, link.TargetPort)}.";
        if (link.Id != null)
            spoken += $" Connection {link.Id}.";
        if (remote != null)
            spoken += $" {remote}, {Distance(remote)}.";
        return new Match(link, from, "→ " + to, detail, spoken);
    }

    private void Search()
    {
        var previous = (Results.SelectedItem as Match)?.Link ?? RoutePicker.SelectedItem as Link;
        var scope = (LinkSearchScope)Math.Max(0, SearchSide.SelectedIndex);
        IEnumerable<Link> records = Connections;
        if (candidates != null)
        {
            var accepted = candidates.Select(c => c.Link).ToHashSet(ReferenceEqualityComparer.Instance);
            records = records.Where(accepted.Contains);
        }
        var matches = new LinkSearch(SearchLabel).Find(records, SearchBox.Text, scope)
            .Select(DescribeMatch).ToList();
        Results.ItemsSource = matches;
        Results.SelectedItem = matches.FirstOrDefault(m => ReferenceEquals(m.Link, previous)) ?? matches.FirstOrDefault();
        Matches.Text = candidates == null ? $"{matches.Count} of {Connections.Count} connections" :
            $"{matches.Count} of {candidates.Count} at this point";
        RevealResult.IsEnabled = matches.Count > 0;
        FocusButton.IsEnabled = matches.Count > 0 || focusId != null;
    }

    private void ResultKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && Results.SelectedItem != null)
        {
            RevealResult_Click(sender, e);
            e.Handled = true;
        }
    }

    private void RevealResult_Click(object sender, RoutedEventArgs e)
    {
        if (Results.SelectedItem is not Match match)
            return;
        if (!Connections.Any(link => ReferenceEquals(link, match.Link)))
            return;
        SelectLink(match.Link);
        if (!remoteByLink.TryGetValue(match.Link, out string? remote))
        {
            Show_Click(sender, e);
            return;
        }
        StopScrolling();
        Reveal(remote);
        Dispatcher.InvokeAsync(() =>
        {
            bool input = inputs.Contains(remote);
            if ((input ? left : right) is { } column)
                column.Show(remote);
            else
                BringIntoView(input ? SourceList : DestinationList, remote);
            QueueSearch();
        }, DispatcherPriority.Loaded);
    }
}
