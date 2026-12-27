// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;

namespace WpfLinks.Demo;

public partial class MotionPage : UserControl
{
    private readonly ObservableCollection<Link> routes = [];
    private readonly Link[] examples =
    [
        new Link("Studio", "Archive").WithPorts("A", "2"),
        new Link("Field", "Monitor").WithPorts("B", "1")
    ];

    public MotionPage()
    {
        InitializeComponent();
        Shape.ItemsSource = new[] { LinkShape.Bezier, LinkShape.Arc, LinkShape.Wave, LinkShape.Straight };
        Shape.SelectedIndex = 0;
        routes.Add(examples[0]);
        Links.SetConnections(Host, routes);
        Links.SetStyleResolver(Host, link => new LinkAppearance
        {
            Stroke = link.Source == "Studio" ? Links.GetPorts(Studio)![0].Fill : Links.GetPorts(Field)![0].Fill,
            EndMarker = LinkMarker.Arrow
        });
        Links.SetSelectedLink(Host, examples[0]);
        Duration.ValueChanged += (_, _) => UpdateSettings();
        foreach (var toggle in new[] { Templates, Contrast, Animate })
        {
            toggle.Checked += (_, _) => UpdateSettings();
            toggle.Unchecked += (_, _) => UpdateSettings();
        }
        Loaded += (_, _) => UpdateSettings();
        UpdateSettings();
    }

    private void UpdateSettings()
    {
        bool templates = Templates.IsChecked == true;
        Links.SetPortTemplate(Host, templates ? (DataTemplate)Resources["Badge"] : null);
        Links.GetPorts(Field)![0].Template = templates ? (DataTemplate)Resources["Square"] : null;
        Links.SetHighContrast(Host, Contrast.IsChecked == true ? true : null);
        Links.SetTransitionDuration(Host, Animate.IsChecked == true
            ? TimeSpan.FromMilliseconds(Duration.Value) : TimeSpan.Zero);
        Status.Text = Animate.IsChecked != true || !SystemParameters.ClientAreaAnimation ||
            Contrast.IsChecked == true || SystemParameters.HighContrast
            ? "Changes are immediate." : "Changing the shape animates the curve between the ports.";
    }

    private void Add_Click(object sender, RoutedEventArgs e)
    {
        var next = examples.FirstOrDefault(link => !routes.Contains(link));
        if (next != null && Links.Create(Host, next).IsAllowed)
            Links.SetSelectedLink(Host, next);
        else
            Status.Text = "Both example links are present. Select a line and remove it to replay the fade.";
    }

    private void Remove_Click(object sender, RoutedEventArgs e)
    {
        if (!Links.DeleteSelected(Host))
            Status.Text = "Select a line first.";
    }
}
