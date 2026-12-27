// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using WpfLinks.Experimental;

namespace WpfLinks.Demo;

public partial class PointsPage : UserControl
{
    internal Link Item { get; } = new Link("A", "B").WithPorts("out", "in");
    internal List<Waypoint> Points { get; } = [];
    private readonly Stack<Waypoint[]> undo = [];
    private Waypoint[]? dragStart;
    private bool initialized, queued, updating;
    private int selected;

    public PointsPage()
    {
        InitializeComponent();
        Links.SetConnections(Host, [Item]);
        Links.SetValidator(Host, _ => LinkValidation.Reject("fixture", "Only the intermediate points can move."));
        Routing.SetBuilder(Host, (_, request) => Points.Count == 0 ? null : Points.Select(p => p.Resolve(request)));
        Host.SizeChanged += (_, _) => QueueLayout();
        Viewer.ScrollChanged += (_, _) => QueueLayout();
        Loaded += (_, _) => QueueLayout();
        Origin.SelectionChanged += (_, _) => ChangeOrigin();
        Narrow.Checked += (_, _) => Area.Margin = new Thickness(0, 0, 72, 0);
        Narrow.Unchecked += (_, _) => Area.Margin = default;
    }

    private void QueueLayout()
    {
        if (queued)
            return;
        queued = true;
        Dispatcher.InvokeAsync(() =>
        {
            queued = false;
            if (IsLoaded)
                PlaceGrips();
        }, DispatcherPriority.Loaded);
    }

    private void PlaceGrips()
    {
        var request = Routing.GetRequest(Host, Item);
        Add.IsEnabled = request.HasValue;
        Remove.IsEnabled = Auto.IsEnabled = Origin.IsEnabled = request.HasValue && Points.Count > 0;
        Undo.IsEnabled = undo.Count > 0;
        Tools.Visibility = request.HasValue ? Visibility.Visible : Visibility.Collapsed;
        if (request is not { } r)
        {
            Readout.Text = "Source outside the viewport";
            Detail.Text = "Choose Scroll to return to the source. Your points are preserved.";
            return;
        }
        if (!initialized)
        {
            initialized = true;
            var span = r.End - r.Start;
            Points.Add(Waypoint.At(r, r.Start + .25 * span + new Vector(0, -55), WaypointOrigin.Source));
            Points.Add(Waypoint.At(r, r.Start + .5 * span + new Vector(0, 62), WaypointOrigin.Host));
            Points.Add(Waypoint.At(r, r.Start + .75 * span + new Vector(0, -26), WaypointOrigin.Target));
            Changed();
            return;
        }
        while (Tools.Children.Count < Points.Count)
            AddGrip(Tools.Children.Count);
        while (Tools.Children.Count > Points.Count)
            Tools.Children.RemoveAt(Tools.Children.Count - 1);
        selected = Math.Max(0, Math.Min(selected, Points.Count - 1));
        for (int i = 0; i < Points.Count; i++)
        {
            var point = Inside(r, Points[i].Resolve(r));
            var grip = (Thumb)Tools.Children[i];
            Canvas.SetLeft(grip, point.X - 13);
            Canvas.SetTop(grip, point.Y - 13);
            Panel.SetZIndex(grip, i == selected ? 1 : 0);
            grip.SetResourceReference(BackgroundProperty, i == selected ? "Accent" : "Paper");
            grip.SetResourceReference(ForegroundProperty, i == selected ? "Paper" : "Accent");
        }
        if (Points.Count == 0)
        {
            Readout.Text = "Automatic curve";
            Detail.Text = "Add a point to override the automatic path. Undo restores the previous points.";
            return;
        }
        updating = true;
        Origin.SelectedIndex = (int)Points[selected].Origin;
        updating = false;
        var current = Points[selected].Resolve(r);
        Readout.Text = $"Point {selected + 1} of {Points.Count}   ·   {Points[selected].Origin}   ·   ({current.X:0}, {current.Y:0}) DIP";
        Detail.Text = Routing.GetResult(Host, Item) == RouteResult.Rejected
            ? "A point is outside the host. Drag its grip back inside to restore the custom path."
            : "Source and target offsets follow their ports. A host point stays fixed. Esc cancels an active drag.";
    }

    private void AddGrip(int index)
    {
        var grip = new Thumb { Tag = (index + 1).ToString(), Style = (Style)FindResource("Grip") };
        AutomationProperties.SetName(grip, $"Route point {index + 1}");
        grip.GotKeyboardFocus += (_, _) => Select(index);
        grip.DragStarted += (_, _) =>
        {
            Select(index);
            dragStart = Points.ToArray();
        };
        grip.DragDelta += (_, e) =>
        {
            var center = grip.TranslatePoint(new Point(13, 13), Tools);
            MovePoint(index, center + new Vector(e.HorizontalChange, e.VerticalChange));
        };
        grip.DragCompleted += (_, e) =>
        {
            if (dragStart is not { } before)
                return;
            dragStart = null;
            if (e.Canceled)
                Replace(before);
            else if (!before.SequenceEqual(Points))
                undo.Push(before);
            Undo.IsEnabled = undo.Count > 0;
        };
        grip.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape && grip.IsDragging)
                grip.CancelDrag();
            else if (e.Key == Key.Delete && !grip.IsDragging)
                Erase(grip, e);
            else if (!grip.IsDragging && Routing.GetRequest(Host, Item) is { } r)
            {
                var shift = e.Key switch
                {
                    Key.Left => new Vector(-2, 0), Key.Right => new Vector(2, 0),
                    Key.Up => new Vector(0, -2), Key.Down => new Vector(0, 2), _ => default
                };
                if (shift == default)
                    return;
                undo.Push(Points.ToArray());
                MovePoint(index, Points[index].Resolve(r) + shift);
            }
            else
                return;
            e.Handled = true;
        };
        Tools.Children.Add(grip);
    }

    private static Point Inside(RouteRequest r, Point point) =>
        new(Math.Clamp(point.X, 13, Math.Max(13, r.Bounds.Width - 13)),
            Math.Clamp(point.Y, 13, Math.Max(13, r.Bounds.Height - 13)));

    private void MovePoint(int index, Point position)
    {
        if (Routing.GetRequest(Host, Item) is not { } r)
            return;
        Points[index] = Waypoint.At(r, Inside(r, position), Points[index].Origin);
        Changed();
    }

    private void Select(int index)
    {
        selected = index;
        PlaceGrips();
    }

    private void ChangeOrigin()
    {
        if (updating || Points.Count == 0 || Routing.GetRequest(Host, Item) is not { } r)
            return;
        undo.Push(Points.ToArray());
        var position = Points[selected].Resolve(r);
        Points[selected] = Origin.SelectedIndex == 3 ? Waypoint.Nearest(r, position)
            : Waypoint.At(r, position, (WaypointOrigin)Origin.SelectedIndex);
        Changed();
    }

    private void Insert(object sender, RoutedEventArgs e)
    {
        if (Routing.GetRequest(Host, Item) is not { } r)
            return;
        undo.Push(Points.ToArray());
        int index = Points.Count == 0 ? 0 : selected + 1;
        Point from = index == 0 ? r.Start : Points[selected].Resolve(r);
        Point to = index == Points.Count ? r.End : Points[index].Resolve(r);
        var position = Inside(r, from + (to - from) * .5 + new Vector(0, -36));
        Points.Insert(index, Waypoint.Nearest(r, position));
        selected = index;
        Changed();
    }

    private void Erase(object sender, RoutedEventArgs e)
    {
        if (Points.Count == 0)
            return;
        undo.Push(Points.ToArray());
        Points.RemoveAt(selected);
        Changed();
    }

    private void Automatic(object sender, RoutedEventArgs e)
    {
        undo.Push(Points.ToArray());
        Replace([]);
    }

    private void Restore(object sender, RoutedEventArgs e)
    {
        if (undo.TryPop(out var previous))
            Replace(previous);
    }

    private void Replace(Waypoint[] values)
    {
        Points.Clear();
        Points.AddRange(values);
        Changed();
    }

    private void Changed()
    {
        Routing.Invalidate(Host, Item);
        PlaceGrips();
    }

    private void ToggleScroll(object sender, RoutedEventArgs e) =>
        Viewer.ScrollToVerticalOffset(Viewer.VerticalOffset == 0 ? 74 : 0);
}
