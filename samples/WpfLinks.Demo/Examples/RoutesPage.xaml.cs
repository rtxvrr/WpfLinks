// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using WpfLinks.Experimental;

namespace WpfLinks.Demo;

public partial class RoutesPage : UserControl
{
    internal Link Item { get; } = new Link("Source", "Target").WithPorts("out", "in");
    internal bool Picked { get; private set; }
    private bool scheduled;

    public RoutesPage()
    {
        InitializeComponent();
        Links.SetConnections(Host, [Item]);
        Links.SetValidator(Host, _ => LinkValidation.Reject("fixture", "This example compares one fixed record."));
        Links.SetStyleResolver(Host, _ => new LinkAppearance { EndMarker = LinkMarker.Arrow, Label = "Route" });
        Routing.SetBuilder(Host, Build);
        Routing.SetClearance(Host, Gap.Value);
        Algorithm.SelectionChanged += (_, _) => { Routing.Invalidate(Host); ScheduleRead(); };
        Gap.ValueChanged += (_, _) => { Routing.SetClearance(Host, Gap.Value); ScheduleRead(); };
        Offset.ValueChanged += (_, _) => ScheduleRead();
        Host.SizeChanged += (_, _) => ScheduleRead();
        Loaded += (_, _) => ScheduleRead();
    }

    private IEnumerable<Point>? Build(Link _, RouteRequest request) => Algorithm.SelectedIndex switch
    {
        0 => Channel(request),
        1 => Bypass(request),
        2 => null,
        _ => [new Point(double.NaN, 0)]
    };

    internal static Point[] Channel(RouteRequest request)
    {
        var a = request.Start + request.StartOutward * request.Clearance;
        var b = request.End + request.EndOutward * request.Clearance;
        double x = (a.X + b.X) / 2 + request.Lane;
        return [a, new Point(x, a.Y), new Point(x, b.Y), b];
    }

    internal static Point[] Bypass(RouteRequest request)
    {
        var a = request.Start + request.StartOutward * request.Clearance;
        var b = request.End + request.EndOutward * request.Clearance;
        double top = Math.Max(request.Bounds.Top + 8, Math.Min(a.Y, b.Y) - request.Clearance * 2 - 20);
        return [a, new Point(a.X, top), new Point(b.X, top), b];
    }

    private void Check_Click(object sender, RoutedEventArgs e) => Inspect();

    private void ScheduleRead()
    {
        if (scheduled)
            return;
        scheduled = true;
        Dispatcher.InvokeAsync(() => { scheduled = false; Inspect(); }, DispatcherPriority.ContextIdle);
    }

    private void Inspect()
    {
        if (!IsLoaded || Routing.GetRequest(Host, Item) is not { } request)
            return;
        var result = Routing.GetResult(Host, Item);
        var middle = Links.GetLabel(Host, Item)!.Value.Bounds;
        var center = middle.TopLeft + (middle.BottomRight - middle.TopLeft) * .5;
        Picked = ReferenceEquals(Links.HitTest(Host, center), Item);
        Result.Text = result switch
        {
            RouteResult.Custom => $"{Algorithm.Text} · custom path",
            RouteResult.Rejected => "Invalid coordinates · using the built-in curve",
            _ => "Built-in curve"
        };
        Coordinates.Text = $"({request.Start.X:0}, {request.Start.Y:0}) to ({request.End.X:0}, {request.End.Y:0})" +
            $"   ·   clearance {request.Clearance:0} DIP   ·   {request.PixelsPerDip:P0} scale" +
            $"   ·   midpoint hit {(Picked ? "passed" : "missed")}";
    }
}
