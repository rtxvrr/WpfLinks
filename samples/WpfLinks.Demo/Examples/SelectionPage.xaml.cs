// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace WpfLinks.Demo;

public partial class SelectionPage : UserControl, ICommand
{
    private readonly Stack<(Link[] Links, Link[] Selection)> history = new();
    private bool syncing;
    private int number = 5;
    internal ObservableCollection<Link> Model => Links.GetConnections(Host)!;

    public SelectionPage()
    {
        InitializeComponent();
        Links.SetNewLinkId(Host, () => $"L-{++number:00}");
        Links.SetBatchEditCommand(Host, this);
        Links.SetDeleteCommand(Host, this);
        Links.SetCreateCommand(Host, this);
        Links.SetStyleResolver(Host, link => new LinkAppearance { Label = link.Id, EndMarker = LinkMarker.Arrow });
        Links.AddSelectionChangedHandler(Host, (_, _) => SyncRows());
        Load([
            new Link("Camera", "Mixer").WithId("L-01"),
            new Link("Camera", "Mixer").WithId("L-02"),
            new Link("Mic", "Mixer").WithId("L-03"),
            new Link("Mixer", "Stream").WithId("L-04"),
            new Link("Monitor", "Archive").WithId("L-05")
        ]);
        Links.SelectLinks(Host, [Model[1], Model[2]]);
    }

    private void Load(IEnumerable<Link> links)
    {
        Links.SetConnections(Host, new ObservableCollection<Link>(links));
        SyncRows();
    }

    private void SyncRows()
    {
        syncing = true;
        try
        {
            var selected = Links.GetSelectedLinks(Host);
            Rows.ItemsSource = Model;
            Rows.SelectedItems.Clear();
            foreach (var link in selected)
                Rows.SelectedItems.Add(link);
            Redirect.IsEnabled = Remove.IsEnabled = selected.Count != 0;
            Undo.IsEnabled = history.Count != 0;
            Summary.Text = $"{selected.Count} selected  ·  {Model.Count} routes";
        }
        finally { syncing = false; }
    }

    private void RowsChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!syncing)
            Links.SelectLinks(Host, Rows.SelectedItems.Cast<Link>());
    }

    private void Reload_Click(object sender, RoutedEventArgs e) =>
        Load(Model.Reverse().Select(x => x with { }));

    private void Redirect_Click(object sender, RoutedEventArgs e) =>
        Submit(link => link.Target == "Reserve" ? link : link with { Target = "Reserve" });

    private void Remove_Click(object sender, RoutedEventArgs e) => Submit(_ => null);

    private void Submit(Func<Link, Link?> transform)
    {
        var result = Links.EditSelected(Host, transform);
        if (!result.IsAllowed)
            Summary.Text = result.Message;
    }

    private void Undo_Click(object sender, RoutedEventArgs e)
    {
        if (history.TryPop(out var previous))
        {
            Load(previous.Links);
            Links.SelectLinks(Host, previous.Selection);
        }
    }

    event EventHandler? ICommand.CanExecuteChanged { add { } remove { } }

    bool ICommand.CanExecute(object? parameter) => parameter is LinkEdit ||
        parameter is LinkGroupEdit group && group.Matches(Model);

    void ICommand.Execute(object? parameter)
    {
        var next = new ObservableCollection<Link>(Model);
        if (parameter is LinkGroupEdit group && group.Matches(Model))
            next = new ObservableCollection<Link>(group.After);
        else if (parameter is not LinkEdit change || !change.ApplyTo(next))
            return;

        history.Push((Model.ToArray(), Links.GetSelectedLinks(Host).ToArray()));
        Load(next);
    }
}
