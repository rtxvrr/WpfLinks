// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using WpfLinks.Experimental;

namespace WpfLinks.Demo;

public partial class BranchPage : UserControl
{
    internal ObservableCollection<Link> Routes { get; } = [];

    public BranchPage()
    {
        InitializeComponent();
        var ports = new PortCollection();
        for (int i = 0; i < 100; ++i)
        {
            string target = $"Input {i + 1:000}";
            ports.Add(new Port { Id = target, Side = Dock.Left, Offset = (i + .5) / 100, Radius = 2 });
            Routes.Add(new Link("Mix", "Inputs").WithPorts("out", target));
        }
        Links.SetPorts(Rack, ports);
        Links.SetConnections(Host, Routes);
        Links.SetValidator(Host, _ => LinkValidation.Reject("fixture", "The 100 routes are fixed."));
        Links.SetInspectCommand(Host, new Inspector(ShowRecipients));
        Links.SetFocusFilter(Host, route => Dim.IsChecked != true || Recipients.SelectedItem == null ||
            ReferenceEquals(Recipients.SelectedItem, route));
        Dim.Checked += (_, _) => Links.RefreshFocus(Host);
        Dim.Unchecked += (_, _) => Links.RefreshFocus(Host);
        Recipients.ItemsSource = Routes;
        Recipients.SelectedIndex = 26;
        EnabledTrunk.Checked += (_, _) => Resize();
        EnabledTrunk.Unchecked += (_, _) => Resize();
        Length.ValueChanged += (_, _) => Resize();
        Resize();
    }

    private void Resize()
    {
        Branches.SetLength(Host, EnabledTrunk.IsChecked == true ? Length.Value : 0);
        Report.Text = EnabledTrunk.IsChecked == true
            ? "100 links · click the shared line to inspect every destination."
            : "100 separate paths · the model and selected row are unchanged.";
    }

    private void Choose(object sender, SelectionChangedEventArgs e)
    {
        Links.RefreshFocus(Host);
        if (Recipients.SelectedItem is Link link)
        {
            Current.Text = $"Main mix   →   {link.TargetPort}";
            Recipients.ScrollIntoView(link);
        }
        else
            Current.Text = "No recipient selected";
    }

    private void ShowRecipients(IReadOnlyList<LinkCandidate> candidates)
    {
        var current = Recipients.SelectedItem;
        Recipients.ItemsSource = candidates.Select(item => item.Link).ToArray();
        Recipients.SelectedItem = current;
        Report.Text = $"{candidates.Count} destinations at the pointer · select a recipient in the list.";
    }

    private void SelectFirst(object sender, RoutedEventArgs e) => Recipients.SelectedIndex = 0;
    private void SelectLast(object sender, RoutedEventArgs e) => Recipients.SelectedIndex = Recipients.Items.Count - 1;
    private void RemoveSelection(object sender, RoutedEventArgs e)
    {
        Recipients.ItemsSource = Routes;
        Recipients.SelectedIndex = -1;
    }

    private sealed class Inspector(Action<IReadOnlyList<LinkCandidate>> show) : ICommand
    {
        public event EventHandler? CanExecuteChanged { add { } remove { } }
        public bool CanExecute(object? parameter) => parameter is IReadOnlyList<LinkCandidate> { Count: > 0 };
        public void Execute(object? parameter) => show((IReadOnlyList<LinkCandidate>)parameter!);
    }
}
