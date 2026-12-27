// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;

namespace WpfLinks.Demo;

public partial class AdaptersPage : UserControl, IDisposable
{
    internal sealed class Row(string id, int folder, int depth, string name, string description, Row? parent)
        : INotifyPropertyChanged
    {
        public string Id => id;
        public string Name => name;
        public string Description => description;
        public bool Group => depth < 3;
        public bool Destination => id[0] == 'D';
        public Thickness Indent => new(depth * 10, 0, 0, 0);
        internal int Folder => folder;
        internal Row? Parent => parent;
        internal List<Row> Children { get; } = [];
        public bool Expanded { get; private set; } = true;
        public event PropertyChangedEventHandler? PropertyChanged;

        internal void SetExpanded(bool expanded)
        {
            if (Expanded == expanded)
                return;
            Expanded = expanded;
            PropertyChanged?.Invoke(this, new(nameof(Expanded)));
        }
    }

    private readonly Dictionary<string, Row> index = new(StringComparer.Ordinal);
    private readonly List<Row> left = [];
    private readonly List<Row> right = [];
    private bool reversed;
    private int sequence;
    internal ItemLinkLayout Layout { get; }
    internal ObservableCollection<Link> Routes { get; } = [];

    public AdaptersPage()
    {
        InitializeComponent();
        Build(left, "R");
        Build(right, "D");
        Rebuild();
        var parents = index.Values.Where(r => r.Parent != null).Select(r =>
            new LinkParent(r.Id, r.Parent!.Id, r.Destination ? "in" : "out"));
        Links.SetParents(Host, new ObservableCollection<LinkParent>(parents));
        Links.SetConnections(Host, Routes);
        Links.SetNewLinkId(Host, NextId);
        Links.SetPortRules(Host, (_, port) => new PortRule(port == "out" ? PortDirection.Output : PortDirection.Input));
        Links.SetEndpointExists(Host, (id, port) => index.TryGetValue(id, out var item) &&
            (item.Destination ? "in" : "out") == port && Included(item));
        Layout = new ItemLinkLayout(Host);
        Layout.Add<Row>(Sources, row => row.Id, Dock.Right, "out", Collapsed, Expand);
        Layout.Add<Row>(Targets, row => row.Id, Dock.Left, "in", Collapsed, Expand);
        var random = new Random(29);
        for (int i = 0; i < 200; i++)
        {
            int folder = i < 5 ? 1 : i == 5 ? 100 : random.Next(1, 101);
            int next = i < 6 ? folder : random.Next(1, 101);
            var from = $"R{folder:000}.1.{(i < 5 ? i + 1 : 120):000}";
            var to = $"D{next:000}.1.{(i < 5 ? 5 - i : 120):000}";
            Routes.Add(new Link(from, to).WithPorts("out", "in").WithId(NextId()));
        }
        Selection.ItemsSource = Routes;
        Selection.SelectionChanged += (_, _) => Describe();
        Routes.CollectionChanged += (_, e) =>
        {
            if (e.NewItems is { Count: 1 })
                Selection.SelectedItem = e.NewItems[0];
            Describe();
        };
        Selection.SelectedIndex = 0;
    }

    private string NextId() => $"Route {++sequence:000}";

    private void Build(List<Row> roots, string prefix)
    {
        for (int n = 1; n <= 100; n++)
        {
            string key = $"{prefix}{n:000}";
            var root = Add(null, n, 0, key, $"Folder {n:000}", "Four collections");
            roots.Add(root);
            for (int part = 1; part <= 4; part++)
            {
                string section = $"{key}.{part}";
                var group = Add(root, n, 1, section, $"Collection {part}", "Session recordings");
                var session = Add(group, n, 2, section + ".group", "Session A", "Individual tracks");
                int count = part == 4 ? 122 : 123;
                for (int number = 1; number <= count; number++)
                {
                    string title = prefix == "R" ? "Take" : "Channel";
                    string note = number % 3 == 0 ? "Stereo · Live room · Keep the original room tone for the final mix"
                        : number % 2 == 0 ? "Mono · Close microphone" : "Stereo";
                    Add(session, n, 3, $"{section}.{number:000}", $"{title} {number:000}", note);
                }
            }
        }

        Row Add(Row? parent, int folder, int depth, string id, string name, string description)
        {
            var row = new Row(id, folder, depth, name, description, parent);
            parent?.Children.Add(row);
            index.Add(id, row);
            return row;
        }
    }

    private bool Collapsed(string id) => !index[id].Expanded;
    private bool Included(Row row) => Filter.IsChecked != true || row.Folder % 2 == 1;

    private void Expand(string id)
    {
        var row = index[id];
        row.SetExpanded(true);
        Rebuild(row.Destination);
    }

    private void Rebuild(bool? destination = null)
    {
        if (destination != true)
            Sources.ItemsSource = Visible(left);
        if (destination != false)
            Targets.ItemsSource = Visible(right);
    }

    private List<Row> Visible(List<Row> roots)
    {
        var output = new List<Row>();
        Visit(roots);
        return output;

        void Visit(List<Row> rows)
        {
            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[reversed ? rows.Count - 1 - i : i];
                if (!Included(row))
                    continue;
                output.Add(row);
                if (row.Expanded && row.Group)
                    Visit(row.Children);
            }
        }
    }

    private void Describe()
    {
        if (Selection.SelectedItem is Link link)
        {
            bool filtered = !Included(index[link.Source]) || !Included(index[link.Target]);
            Report.Text = $"{link.Source} → {link.Target}  ·  {Routes.Count} links" + (filtered ? "  ·  filtered" : "");
        }
        else
            Report.Text = $"{Routes.Count} links";
    }

    private void Toggle_Click(object sender, RoutedEventArgs e)
    {
        var row = (Row)((Button)sender).DataContext;
        row.SetExpanded(!row.Expanded);
        Rebuild(row.Destination);
        Layout.Reveal(row.Id, row.Destination ? "in" : "out");
    }

    private void Collapse_Click(object sender, RoutedEventArgs e)
    {
        foreach (var row in index.Values)
            if (row.Group)
                row.SetExpanded(false);
        Rebuild();
    }

    private void Reverse_Click(object sender, RoutedEventArgs e)
    {
        reversed = !reversed;
        Rebuild();
    }

    private void FilterChanged(object sender, RoutedEventArgs e)
    {
        Rebuild();
        Describe();
    }

    private void Reveal_Click(object sender, RoutedEventArgs e)
    {
        if (Selection.SelectedItem is not Link link)
            return;
        if (!Included(index[link.Source]) || !Included(index[link.Target]))
            Filter.IsChecked = false;
        if (!Layout.Reveal(link))
            Report.Text = "The selected endpoint is unavailable.";
    }

    public void Dispose() => Layout.Dispose();
}
