// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Controls;

namespace WpfLinks.Demo;

public partial class GalleryWindow : Window
{
    private sealed record Example(string Key, string Title, string Instructions, Func<UserControl> Create);
    private static readonly Example[] Pages =
    [
        new("data", "Data and files",
            "Shift-drag between ports. Each line edits an application record. Save and reopen the versioned JSON file.",
            () => new RecordsPage()),
    ];

    private readonly Dictionary<string, UserControl> pages = [];

    public GalleryWindow(string key = "data")
    {
        InitializeComponent();
        Menu.ItemsSource = Pages;
        Open(key);
        Closed += (_, _) =>
        {
            foreach (var owner in pages.Values.OfType<IDisposable>())
                owner.Dispose();
            pages.Clear();
        };
    }

    internal void Open(string key) =>
        Menu.SelectedItem = Pages.FirstOrDefault(e => e.Key == key) ?? Pages[0];

    private void ExampleChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Menu.SelectedItem is not Example example)
            return;
        if (!pages.TryGetValue(example.Key, out var view))
            pages.Add(example.Key, view = example.Create());
        Heading.Text = example.Title;
        Instructions.Text = example.Instructions;
        Body.Content = view;
    }
}
