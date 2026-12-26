// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Windows;

namespace WpfLinks.Demo;

public partial class MainWindow : Window
{
    public ObservableCollection<Link> Connections { get; } = [];

    public MainWindow()
    {
        InitializeComponent();
        DataContext = this;
        ResetRoutes();
    }

    private void Undo_Click(object sender, RoutedEventArgs e)
    {
        if (Connections.Count > 0)
            Connections.RemoveAt(Connections.Count - 1);
    }

    private void Reset_Click(object sender, RoutedEventArgs e) => ResetRoutes();

    private void ResetRoutes()
    {
        Connections.Clear();
        Connections.Add(new Link("mic", "headphones"));
        Connections.Add(new Link("mic", "recorder"));
        Connections.Add(new Link("player", "monitors"));
        MicOffset.Value = 0;
        LinkMode.IsChecked = false;
        Outputs.ScrollToTop();
    }
}
