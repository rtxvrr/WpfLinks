// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace WpfLinks.Demo;

public partial class InputPage : UserControl
{
    private static readonly string[] Cases = ["DataGrid", "TreeView", "ListBox", "TextBox", "ComboBox", "Nested scrolling"];
    private static readonly double[] Scales = [1, 1.25, 1.5, 2];
    private readonly ObservableCollection<Link> links = [];
    private FrameworkElement? endpoint;
    private bool pending;
    private int captures;
    private int releases;

    public InputPage()
    {
        InitializeComponent();
        Kind.ItemsSource = Cases;
        Scenario.ItemsSource = Observations;
        Scenario.SelectedIndex = 0;
        Scale.ItemsSource = Scales.Select(n => $"Layout {n:P0}").ToArray();
        Links.SetConnections(Host, links);
        Links.SetPortRules(Host, (_, port) => new PortRule(port == "out" ? PortDirection.Output : PortDirection.Input));
        Host.GotMouseCapture += CaptureChanged;
        Host.LostMouseCapture += CaptureChanged;
        links.CollectionChanged += (_, _) => QueueMeasure();
        Kind.SelectionChanged += (_, _) => Build();
        Scale.SelectionChanged += (_, _) =>
        {
            Zoom.ScaleX = Zoom.ScaleY = Scales[Scale.SelectedIndex];
            QueueMeasure();
        };
        Host.SizeChanged += (_, _) => QueueMeasure();
        Host.AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler((_, _) => QueueMeasure()), true);
        Loaded += (_, _) => QueueMeasure();
        Scale.SelectedIndex = 0;
        Kind.SelectedIndex = 0;
    }

    private void CaptureChanged(object sender, MouseEventArgs e)
    {
        if (e.OriginalSource != Host)
            return;
        if (e.RoutedEvent == Mouse.GotMouseCaptureEvent)
            captures++;
        else
            releases++;
        QueueMeasure();
    }

    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);
        QueueMeasure();
    }

    private void Build()
    {
        Links.CancelEdit(Host);
        var names = Enumerable.Range(1, 45).Select(i => $"Channel {i}").ToList();
        FrameworkElement content = Kind.SelectedIndex switch
        {
            0 => new DataGrid
            {
                CanUserAddRows = false, CanUserDeleteRows = false, Height = 145, FrozenColumnCount = 1,
                ItemsSource = Enumerable.Range(1, 12).Select(i => new GridPage.Row(i, true)).ToList()
            },
            1 => new TreeView
            {
                Height = 140,
                Items = { new TreeViewItem { Header = "Group", IsExpanded = true, ItemsSource = names } }
            },
            2 => new ListBox { Height = 145, ItemsSource = names },
            3 => new TextBox { Padding = new Thickness(8), Text = "Edit or select this text" },
            4 => new ComboBox { IsEditable = true, ItemsSource = names, SelectedIndex = 0 },
            _ => new ListBox { Height = 80, ItemsSource = names, SelectedIndex = 1 }
        };
        endpoint = content;
        Links.SetId(endpoint, "sample");
        Links.SetPorts(endpoint, [new Port { Id = "out", Side = Dock.Right, Offset = .6 }]);
        TestControl.Content = Kind.SelectedIndex != 5 ? content : new ScrollViewer
        {
            Height = 148, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = new StackPanel
            {
                Margin = new Thickness(0, 0, 12, 0),
                Children =
                {
                    new TextBlock { Text = "Outer viewer", Margin = new Thickness(0, 3, 0, 8) }, content,
                    new TextBlock { Text = "Scroll back to restore the path", TextWrapping = TextWrapping.Wrap, Height = 190 }
                }
            }
        };
        ResetLink();
    }

    private void ResetLink()
    {
        links.Clear();
        links.Add(new Link("sample", "reference").WithPorts("out", "in"));
        QueueMeasure();
    }

    private void QueueMeasure()
    {
        if (pending || !IsLoaded)
            return;
        pending = true;
        Dispatcher.InvokeAsync(() =>
        {
            pending = false;
            if (IsLoaded)
                MeasurePorts();
        }, DispatcherPriority.Loaded);
    }

    internal double MeasurePorts()
    {
        var route = links.FirstOrDefault(l => l.Target == "reference");
        var geometry = route != null ? Links.GetPath(Host, route) : null;
        var dpi = VisualTreeHelper.GetDpi(Host);
        double error = double.PositiveInfinity;
        if (geometry != null && endpoint != null && Host.IsAncestorOf(endpoint))
        {
            var curve = PathGeometry.CreateFromGeometry(geometry);
            curve.GetPointAtFractionLength(0, out var a, out _);
            curve.GetPointAtFractionLength(1, out var b, out _);
            var expectedA = endpoint.TranslatePoint(new Point(endpoint.ActualWidth, endpoint.ActualHeight * .6), Host);
            var expectedB = Target.TranslatePoint(new Point(0, Target.ActualHeight * .5), Host);
            error = Math.Max((a - expectedA).Length, (b - expectedB).Length);
        }
        var result = double.IsFinite(error) ? $"max port error {error:F3} DIP" : "reference path is hidden or missing";
        Metrics.Text = $"Monitor {dpi.DpiScaleX:P0}  ·  Layout {Zoom.ScaleX:P0}  ·  {result}";
        InputStatus.Text = $"Links {links.Count}  ·  Host capture {(Host.IsMouseCaptured ? "active" : "released")}" +
            $"  ·  Starts {captures}  ·  Releases {releases}";
        return error;
    }

    private void Reset_Click(object sender, RoutedEventArgs e) => ResetLink();
    private void Measure_Click(object sender, RoutedEventArgs e) => MeasurePorts();
}
