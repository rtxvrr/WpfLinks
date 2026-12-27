// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;

namespace WpfLinks.Demo;

public partial class VariableRowsPage : UserControl
{
    internal sealed class Row(int n)
    {
        private static readonly string[] Names =
        [
            "Opening music",
            "Live rehearsal with the studio band and guest musicians",
            "Second microphone",
            "Location recording with comments for the production and mixing teams",
            "Piano, take three"
        ];
        internal int Index => n - 1;
        public string Id { get; } = $"Take {n}";
        public string Name => Names[n % Names.Length];
        public string Description => "Stereo · 48 kHz · Retain the room tone before the cue for the final mix.";
        public bool Expanded { get; set; } = n % 6 == 2;
    }

    private readonly Row[] records = Enumerable.Range(1, 50000).Select(n => new Row(n)).ToArray();
    private readonly ObservableCollection<Link> routes = [];
    private readonly Random random = new(841);
    internal VariableLayout Layout { get; }
    private Link? probe;

    public VariableRowsPage()
    {
        InitializeComponent();
        Rows.ItemsSource = records;
        Layout = new VariableLayout(Host, Rows, records);
        Links.SetVirtualLayout(Host, Layout);
        Links.SetConnections(Host, routes);
        Links.SetEndpointExists(Host, Layout.Exists);
        Links.SetPortRules(Host, (_, port) => new PortRule(port == "out" ? PortDirection.Output : PortDirection.Input));
        routes.Add(new Link(records[0].Id, "Live").WithPorts("out", "in"));
        routes.Add(new Link(records[4].Id, "Archive").WithPorts("out", "in"));
        probe = new Link(records[1].Id, "Preview").WithPorts("out", "in");
        routes.Add(probe);
        Stats.Text = "Choose Details to resize a row. The line follows the port as the text wraps.";
    }

    private void Jump_Click(object sender, RoutedEventArgs e)
    {
        if (int.TryParse(Number.Text, out int number) && number > 0 && number <= records.Length)
            Jump(number - 1);
        else
            Stats.Text = "Enter a number from 1 to 50,000.";
    }

    private void Random_Click(object sender, RoutedEventArgs e) => Jump(random.Next(records.Length));

    internal Link Jump(int index)
    {
        var row = records[index];
        Number.Text = (index + 1).ToString();
        if (probe != null)
            for (int i = routes.Count - 1; i >= 0; i--)
                if (ReferenceEquals(probe, routes[i]))
                {
                    routes.RemoveAt(i);
                    break;
                }
        probe = null;
        var link = routes.FirstOrDefault(l => l.Source == row.Id && l.Target == "Preview");
        if (link == null)
        {
            link = probe = new Link(row.Id, "Preview").WithPorts("out", "in");
            routes.Add(link);
        }
        Links.SetSelectedLink(Host, link);
        Rows.SelectedItem = row;
        Rows.ScrollIntoView(row);
        Stats.Text = $"{row.Id}  ·  {Layout.Measured:N0} rows measured  ·  Estimated top {Layout.Heights.Offset(index):N0} DIP";
        return link;
    }

    private void Template_Click(object sender, RoutedEventArgs e) => SwapTemplate();

    internal void SwapTemplate()
    {
        if (Rows.ReadLocalValue(TemplateProperty) == DependencyProperty.UnsetValue)
            Rows.Template = (ControlTemplate)Resources["Alternate"];
        else
            Rows.ClearValue(TemplateProperty);
        if (Rows.SelectedItem is Row row)
            Rows.ScrollIntoView(row);
    }

    private void Resize(object sender, RoutedEventArgs e) =>
        ListWidth.Width = new GridLength(Narrow.IsChecked == true ? 26 : 47, GridUnitType.Star);
}
