// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;

namespace WpfLinks.Demo;

public sealed class ArrangeProbe : Grid
{
    internal int Passes { get; private set; }

    protected override Size ArrangeOverride(Size size)
    {
        ++Passes;
        return base.ArrangeOverride(size);
    }
}

public partial class TracePage : UserControl
{
    private readonly ObservableCollection<Link> links =
    [
        new Link("Camera", "Mixer").WithPorts("Video", "Receive").WithId("video"),
        new Link("Camera", "Aux").WithPorts("Audio", null).WithId("audio"),
        new Link("Mic", "Mixer").WithPorts(null, "Receive").WithId("mic"),
        new Link("Mixer", "Stream").WithPorts("Send", "Input").WithId("stream"),
        new Link("Mixer", "Archive").WithPorts("Send", null).WithId("archive"),
        new Link("Stream", "Camera").WithPorts("Return", "Return").WithId("loop"),
        new Link("Aux", "Archive").WithId("backup")
    ];
    private readonly LinkTrace index;
    internal IReadOnlyList<Link> Trace { get; private set; } = [];

    public TracePage()
    {
        InitializeComponent();
        index = new LinkTrace(links);
        Links.SetConnections(Host, links);
        Links.SetParents(Host, [new LinkParent("Mixer", "Processing")]);
        Links.SetValidator(Host, _ => LinkValidation.Reject("fixture", "This example has a fixed graph."));
        Links.SetStyleResolver(Host, link => new LinkAppearance
        {
            EndMarker = LinkMarker.Arrow, MarkerSize = 10, Label = link.Id == "loop" ? "Return" : null
        });
        Origin.SelectionChanged += (_, _) => Follow();
        Depth.SelectionChanged += (_, _) => Follow();
        Fold.Checked += (_, _) => Middle.IsExpanded = false;
        Fold.Unchecked += (_, _) => Middle.IsExpanded = true;
        Middle.Expanded += (_, _) => Fold.IsChecked = false;
        Middle.Collapsed += (_, _) => Fold.IsChecked = true;
        Follow();
    }

    private void Follow()
    {
        var address = Origin.SelectedIndex switch
        {
            1 => new LinkAddress("Camera", "Audio"),
            2 => new LinkAddress("Mixer", "Send"),
            3 => new LinkAddress("Stream", "Return"),
            _ => new LinkAddress("Camera", "Video")
        };
        var route = index.Follow(address, Depth.SelectedIndex + 1);
        var visited = route.ToHashSet(ReferenceEqualityComparer.Instance);
        Links.SetFocusFilter(Host, visited.Contains);
        Show(route, $"{route.Count} reached from {address.Id} · {address.Port}");
    }

    private void Show(IReadOnlyList<Link> items, string title)
    {
        Links.SetSelectedLink(Host, null);
        Trace = items;
        Summary.Text = title;
        Walk.ItemsSource = Trace.Select(link => $"{link.Source} {link.SourcePort}   →   {link.Target} {link.TargetPort}").ToList();
    }

    private void Clear_Click(object sender, RoutedEventArgs e)
    {
        Links.SetFocusFilter(Host, null);
        Show(links, "All records. Change the depth or origin to trace again.");
    }

    private void Selected(object sender, SelectionChangedEventArgs e)
    {
        if (Walk.SelectedIndex >= 0)
            Links.SetSelectedLink(Host, Trace[Walk.SelectedIndex]);
    }
}
