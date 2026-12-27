// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace WpfLinks.Demo;

public partial class GridPage : UserControl
{
    internal sealed class Row(int number, bool source)
    {
        public int Number { get; } = number;
        public string Id { get; } = source ? $"take-{number}/send" : $"bus-{number}/input";
        public string Description { get; set; } = source ? $"Recording {number}" : $"Bus {number}";
    }

    private readonly Dictionary<string, Row> rows;
    private readonly ICollectionView view;
    private bool descending;
    private int sequence;
    internal ObservableCollection<Link> Routes { get; } = [];

    public GridPage()
    {
        InitializeComponent();
        var left = Enumerable.Range(1, 2000).Select(n => new Row(n, true)).ToArray();
        var right = Enumerable.Range(1, 2000).Select(n => new Row(n, false)).ToArray();
        rows = left.Concat(right).ToDictionary(row => row.Id);
        view = new ListCollectionView(left);
        Sources.ItemsSource = view;
        Targets.ItemsSource = right;
        foreach (var (a, b) in new[] { (1, 3), (2, 1), (4, 4), (6, 2) })
            Routes.Add(new Link(left[a - 1].Id, right[b - 1].Id).WithPorts("out", "in").WithId(NextId()));
        Selection.ItemsSource = Routes;
        Links.SetConnections(Host, Routes);
        Links.SetPortRules(Host, (_, port) => new PortRule(port == "out" ? PortDirection.Output : PortDirection.Input));
        Links.SetNewLinkId(Host, NextId);
        Links.SetEndpointExists(Host, (id, port) => rows.TryGetValue(id, out var item) &&
            (port == "out" ? id == $"take-{item.Number}/send" && Included(item)
                            : port == "in" && id == $"bus-{item.Number}/input"));
        Freeze.Checked += FreezeChanged;
        Freeze.Unchecked += FreezeChanged;
        Selection.SelectionChanged += (_, _) => Describe();
        Routes.CollectionChanged += (_, e) =>
        {
            if (e.NewItems is { Count: 1 })
                Selection.SelectedItem = e.NewItems[0];
            Describe();
        };
        Selection.SelectedIndex = 0;
        Describe();
    }

    private string NextId() => $"Route {++sequence}";
    private bool Included(Row row) => Filter.IsChecked != true || row.Number % 2 == 0;

    private void Describe()
    {
        Report.Text = Selection.SelectedItem is Link link
            ? $"{link.Source} → {link.Target}" + (Included(rows[link.Source]) ? "" : "  ·  filtered")
            : $"{Routes.Count} links";
    }

    private static void EndEdit(DataGrid grid)
    {
        grid.CommitEdit(DataGridEditingUnit.Cell, true);
        grid.CommitEdit(DataGridEditingUnit.Row, true);
    }

    private void FreezeChanged(object sender, RoutedEventArgs e)
    {
        Sources.FrozenColumnCount = Targets.FrozenColumnCount = Freeze.IsChecked == true ? 1 : 0;
        Links.Refresh(Host);
    }

    private void FilterChanged(object sender, RoutedEventArgs e)
    {
        EndEdit(Sources);
        view.Filter = Filter.IsChecked == true ? item => Included((Row)item) : null;
        Links.Refresh(Host);
        Describe();
    }

    private void Sort_Click(object sender, RoutedEventArgs e) => SortRows();

    internal void SortRows()
    {
        EndEdit(Sources);
        descending = !descending;
        using (view.DeferRefresh())
        {
            view.SortDescriptions.Clear();
            view.SortDescriptions.Add(new SortDescription(nameof(Row.Number),
                descending ? ListSortDirection.Descending : ListSortDirection.Ascending));
        }
        Links.Refresh(Host);
    }

    private void Show_Click(object sender, RoutedEventArgs e) => Reveal();

    internal void Reveal()
    {
        if (Selection.SelectedItem is not Link link)
            return;
        if (!Included(rows[link.Source]))
            Filter.IsChecked = false;
        Sources.ScrollIntoView(rows[link.Source], Sources.Columns[2]);
        Targets.ScrollIntoView(rows[link.Target], Targets.Columns[0]);
    }

    private void Remove_Click(object sender, RoutedEventArgs e)
    {
        if (Links.DeleteSelected(Host) && Routes.Count != 0)
            Selection.SelectedIndex = 0;
    }
}
