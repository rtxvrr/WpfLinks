// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;

namespace WpfLinks.QuickStart;

public sealed class RoutingViewModel
{
    public string[] Inputs { get; } = Enumerable.Range(1, 1000).Select(i => $"Input {i}").ToArray();
    public string[] Outputs { get; } = Enumerable.Range(1, 1000).Select(i => $"Output {i}").ToArray();
    public ObservableCollection<Link> Routes { get; } =
    [
        new Link("Input 1", "Output 3").WithPorts("out", "in").WithId("a"),
        new Link("Input 3", "Output 1").WithPorts("out", "in").WithId("b"),
        new Link("Input 2", "Output 1000").WithPorts("out", "in").WithId("c")
    ];
}

public partial class MainWindow : Window
{
    private readonly ItemLinkLayout layout;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = new RoutingViewModel();
        Links.SetNewLinkId(Host, () => Guid.NewGuid().ToString("N"));
        Links.SetPortRules(Host, (_, port) => new PortRule(port == "out" ? PortDirection.Output : PortDirection.Input));
        layout = new ItemLinkLayout(Host);
        layout.Add<string>(Inputs, id => id, Dock.Right, "out");
        layout.Add<string>(Outputs, id => id, Dock.Left, "in");
        Closed += (_, _) => layout.Dispose();
    }

    internal void ShowBoth(object sender, RoutedEventArgs e)
    {
        if (Picker.SelectedItem is Link link)
            layout.Reveal(link);
    }
}
