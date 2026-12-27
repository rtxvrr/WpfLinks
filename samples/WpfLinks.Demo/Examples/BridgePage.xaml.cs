// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Controls;

namespace WpfLinks.Demo;

public partial class BridgePage : UserControl
{
    internal Link First { get; } = new Link("A", "D").WithPorts("p", "p");
    internal Link Second { get; } = new Link("B", "C").WithPorts("p", "p");
    internal Link Shared { get; } = new Link("A", "C").WithPorts("p", "p");

    public BridgePage()
    {
        InitializeComponent();
        Links.SetConnections(Host, [First, Second, Shared]);
        Links.SetValidator(Host, _ => LinkValidation.Reject("fixture", "The three paths are fixed."));
        Links.SetSelectedLink(Host, First);
    }

    private void SelectDown(object sender, RoutedEventArgs e) => Links.SetSelectedLink(Host, First);
    private void SelectUp(object sender, RoutedEventArgs e) => Links.SetSelectedLink(Host, Second);
    private void SelectAlong(object sender, RoutedEventArgs e) => Links.SetSelectedLink(Host, Shared);
}
