// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace WpfLinks.Demo;

public partial class AuditPage : UserControl
{
    private const int PageSize = 50;
    private readonly string[] sources = Enumerable.Range(1, 5000).Select(i => $"Input {i:0000}").ToArray();
    private readonly Stack<Link[]> history = new();
    private readonly LinkAppearance warning = new() { Stroke = Brushes.Firebrick, Dashed = true };
    private int page;
    private AuditRow[] all = [];
    internal Link[] Model { get; private set; }
    internal (int Missing, int Multiple, int Conflicts) Counts { get; private set; }
    internal AuditRow[] Filtered { get; private set; } = [];

    public AuditPage()
    {
        InitializeComponent();
        var model = new List<Link>();
        for (int i = 0; i < sources.Length; ++i)
        {
            int number = i + 1;
            if (number % 5 == 0)
                continue;
            var target = (number % 10) switch { 2 => "Locked", 3 => "Reserve", _ => "Main" };
            model.Add(Pair(sources[i], target));
            if (number % 10 == 1)
                model.Add(Pair(sources[i], "Mirror"));
        }
        Model = model.ToArray();
        Links.SetValidator(Host, _ => LinkValidation.Reject("review", "Use Send to Main to resolve a row."));
        Links.SetStyleResolver(Host, link => Conflict(link) ? warning : null);
        ExtraRule.Checked += (_, _) => Review();
        ExtraRule.Unchecked += (_, _) => Review();
        Kind.SelectionChanged += (_, _) => Filter();
        Search.TextChanged += (_, _) => Filter();
        Review();
    }

    private static Link Pair(string id, string to) => new Link(id, to).WithPorts("out", "in");
    private bool Conflict(Link link) => link.Target == "Locked" || ExtraRule.IsChecked == true && link.Target == "Reserve";

    private void Review()
    {
        all = RowAudit.Check(sources, Model, Conflict);
        Counts = (all.Count(r => r.Missing), all.Count(r => r.Multiple), all.Count(r => r.Conflict));
        Summary.Text = $"{Counts.Missing} unmatched   ·   {Counts.Multiple} multiple targets   ·   {Counts.Conflicts} conflicts";
        Undo.IsEnabled = history.Count != 0;
        Filter();
    }

    private void Filter()
    {
        Filtered = all.Where(row => row.Id.Contains(Search.Text, StringComparison.OrdinalIgnoreCase) && Kind.SelectedIndex switch
        {
            1 => row.Missing,
            2 => row.Multiple,
            3 => row.Conflict,
            _ => true
        }).ToArray();
        page = 0;
        ShowPage();
    }

    private void Page_Click(object sender, RoutedEventArgs e)
    {
        page += ReferenceEquals(sender, Next) ? 1 : -1;
        ShowPage();
    }

    private void ShowPage()
    {
        var visible = Filtered.Skip(page * PageSize).Take(PageSize).ToArray();
        Rows.ItemsSource = visible;
        Rows.SelectedIndex = visible.Length > 0 ? 0 : -1;
        if (Rows.SelectedItem != null)
            Rows.ScrollIntoView(Rows.SelectedItem);
        Links.SetParents(Host, new ObservableCollection<LinkParent>(visible.Select(row => new LinkParent(row.Id, "Page"))));
        Links.SetConnections(Host, new ObservableCollection<Link>(visible.SelectMany(row => row.Routes)));
        Previous.IsEnabled = page > 0;
        Next.IsEnabled = (page + 1) * PageSize < Filtered.Length;
        PageLabel.Text = visible.Length == 0 ? "No matching input" :
            $"Rows {page * PageSize + 1}–{page * PageSize + visible.Length} of {Filtered.Length} matches";
        Fix.IsEnabled = visible.Length > 0;
    }

    private void SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        var row = Rows.SelectedItem as AuditRow;
        Fix.IsEnabled = row != null;
        Links.SetFocusFilter(Host, row == null ? null : link => link.Source == row.Id);
    }

    private void Fix_Click(object sender, RoutedEventArgs e)
    {
        if (Rows.SelectedItem is not AuditRow row || row.Routes is [{ Target: "Main" }])
            return;
        history.Push(Model);
        Model = Model.Where(link => link.Source != row.Id).Append(Pair(row.Id, "Main")).ToArray();
        Review();
    }

    private void Undo_Click(object sender, RoutedEventArgs e)
    {
        if (history.TryPop(out var previous))
        {
            Model = previous;
            Review();
        }
    }
}
