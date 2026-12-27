// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace WpfLinks.Demo;

public partial class ExplorerWindow
{
    internal sealed record Match(Link Link, string From, string To, string Detail, string Spoken);

    private bool findQueued;
    private void ConfigureSearch()
    {
        FindTab.Checked += (_, _) => Search();
        FindTab.Unchecked += (_, _) => Results.ItemsSource = null;
        SearchBox.TextChanged += (_, _) => Search();
        SearchSide.SelectionChanged += (_, _) => Search();
        Connections.CollectionChanged += (_, _) => QueueSearch();
        foreach (var group in groups.Values)
            group.PropertyChanged += (_, _) => QueueSearch();
    }

    private void QueueSearch()
    {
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
        return new Match(link, from, "→ " + to, detail, $"From {from} to {to}. {detail}");
    }

    private void Search()
    {
        var previous = (Results.SelectedItem as Match)?.Link ?? RoutePicker.SelectedItem as Link;
        var scope = (LinkSearchScope)Math.Max(0, SearchSide.SelectedIndex);
        var matches = new LinkSearch(SearchLabel).Find(Connections, SearchBox.Text, scope)
            .Select(DescribeMatch).ToList();
        Results.ItemsSource = matches;
        Results.SelectedItem = matches.FirstOrDefault(m => ReferenceEquals(m.Link, previous)) ?? matches.FirstOrDefault();
        Matches.Text = $"{matches.Count} of {Connections.Count} connections";
        RevealResult.IsEnabled = matches.Count > 0;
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
        SelectLink(match.Link);
        Show_Click(sender, e);
    }
}
