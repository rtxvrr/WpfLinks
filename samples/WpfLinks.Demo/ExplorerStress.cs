// SPDX-License-Identifier: MPL-2.0
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace WpfLinks.Demo;

public partial class ExplorerWindow
{
    private readonly Dictionary<string, Group> groups = new(StringComparer.Ordinal);
    private StressColumn? left;
    private StressColumn? right;
    private int seed = 42;
    private bool batch;
    private bool updateQueued;
    private readonly Stopwatch timer = new();
    private readonly List<double> frames = new(2048);
    private string runConditions = "";
    private double previousFrame;
    private double startLeft;
    private double startRight;
    private double scrollRange;
    private TimeSpan lastRender;

    private void EnableStressMode()
    {
        Title = "WpfLinks · Load test";
        Heading.Text = "5,000 rows";
        LeftCaption.Text = "SOURCES    /    2,500";
        RightCaption.Text = "DESTINATIONS    /    2,500";
        StressActions.Visibility = ScrollTools.Visibility = JumpTools.Visibility = Visibility.Visible;
        StudioLeft.Visibility = StudioRight.Visibility = Visibility.Collapsed;
        StudioLeft.Content = StudioRight.Content = null;
        left = new StressColumn(StressLeft, Sources);
        right = new StressColumn(StressRight, Destinations);
        BundleToggle.IsChecked = true;
        Links.SetVirtualLayout(Surface, this);
    }

    bool IVirtualLinkLayout.IsCollapsed(string groupId) =>
        groups.TryGetValue(groupId, out var group) && !group.IsExpanded;

    OffscreenEndpoint? IVirtualLinkLayout.Locate(string id, string? port) =>
        (inputs.Contains(id) ? left : right)?.Locate(Surface, id, port);

    private void GroupChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (batch || sender is not Group group)
            return;
        (group.IsDestination ? right : left)?.Rebuild(keepOffset: true);
        Links.Refresh(Surface);
        QueueBundleUpdate();
    }

    private void ExpandAll(bool expand)
    {
        StopScrolling();
        batch = true;
        try
        {
            foreach (var group in groups.Values)
                group.IsExpanded = expand;
        }
        finally { batch = false; }
        left?.Rebuild();
        right?.Rebuild();
        Links.Refresh(Surface);
        QueueBundleUpdate();
    }

    private void Generate(bool dense)
    {
        Links.CancelEdit(Surface);
        Links.ClearResult(Surface);
        var links = StressData.Generate(Sources, Destinations, ++seed, dense);
        Connections.Clear();
        foreach (var link in links)
            Connections.Add(link);
        RoutePicker.SelectedIndex = 0;
        ExpandAll(!dense);
    }

    private void Shuffle_Click(object sender, RoutedEventArgs e) => Generate(false);
    private void Dense_Click(object sender, RoutedEventArgs e) => Generate(true);
    private void Collapse_Click(object sender, RoutedEventArgs e) => ExpandAll(false);
    private void Expand_Click(object sender, RoutedEventArgs e) => ExpandAll(true);

    private void JumpEnd_Click(object sender, RoutedEventArgs e)
    {
        StopScrolling();
        Reveal("Feed 2500");
        Reveal("Output 2500");
        left?.Show("Feed 2500");
        right?.Show("Output 2500");
    }

    private void JumpTop_Click(object sender, RoutedEventArgs e)
    {
        StopScrolling();
        left?.Viewer.ScrollToTop();
        right?.Viewer.ScrollToTop();
    }

    private void QueueBundleUpdate()
    {
        if (updateQueued)
            return;
        updateQueued = true;
        Dispatcher.InvokeAsync(() =>
        {
            updateQueued = false;
            var count = RoutePicker.SelectedItem is Link link ? Links.GetBundleMembers(Surface, link).Count : 0;
            NextButton.Visibility = count > 1 ? Visibility.Visible : Visibility.Collapsed;
            NextButton.Content = $"Next in bundle ({count})";
        }, DispatcherPriority.ContextIdle);
    }

    private void Next_Click(object sender, RoutedEventArgs e)
    {
        if (RoutePicker.SelectedItem is not Link current)
            return;
        var bundle = Links.GetBundleMembers(Surface, current);
        for (int i = 0; i < bundle.Count; i++)
            if (ReferenceEquals(bundle[i], current))
            {
                SelectLink(bundle[(i + 1) % bundle.Count]);
                return;
            }
    }

    private void Scroll_Click(object sender, RoutedEventArgs e)
    {
        if (timer.IsRunning)
        {
            StopScrolling();
            return;
        }
        if (left == null || right == null)
            return;
        if (ReduceMotion.IsChecked == true || !SystemParameters.ClientAreaAnimation)
        {
            Timing.Text = "Motion off";
            return;
        }
        startLeft = left.Viewer.VerticalOffset;
        startRight = right.Viewer.VerticalOffset;
        scrollRange = groups.Values.All(g => !g.IsExpanded) ? 160 : 3000;
        lastRender = TimeSpan.MinValue;
        frames.Clear();
        previousFrame = 0;
        runConditions = DescribeRun();
        Snapshot.IsEnabled = PinRun.IsEnabled = false;
        CurrentRun.Text = "Sampling for ten seconds…";
        Timing.Text = "Sampling 10 s…";
        ScrollButton.Content = "Stop";
        timer.Restart();
        CompositionTarget.Rendering += SampleFrame;
    }

    private void SampleFrame(object? sender, EventArgs e)
    {
        if (e is not RenderingEventArgs frame || frame.RenderingTime == lastRender)
            return;
        lastRender = frame.RenderingTime;
        double now = timer.Elapsed.TotalMilliseconds;
        if (previousFrame > 0)
            frames.Add(now - previousFrame);
        previousFrame = now;
        if (now >= 10_000 || ReduceMotion.IsChecked == true || !SystemParameters.ClientAreaAnimation)
        {
            StopScrolling();
            return;
        }
        if (left == null || right == null)
            return;
        // Move smoothly around the current position. Keep the two columns out of phase.
        left.Viewer.ScrollToVerticalOffset(Offset(startLeft, left.Viewer.ScrollableHeight, 1));
        right.Viewer.ScrollToVerticalOffset(Offset(startRight, right.Viewer.ScrollableHeight, 2));

        double Offset(double start, double max, int cycles) =>
            start + (start > max / 2 ? -1 : 1) * Math.Min(scrollRange, max / 2) *
                (1 - Math.Cos(now * cycles * Math.PI / 5000)) / 2;
    }

    private void StopScrolling()
    {
        if (!timer.IsRunning)
            return;
        timer.Stop();
        CompositionTarget.Rendering -= SampleFrame;
        left?.Viewer.ScrollToVerticalOffset(startLeft);
        right?.Viewer.ScrollToVerticalOffset(startRight);
        ScrollButton.Content = "Test scroll";
        Snapshot.IsEnabled = true;
        if (frames.Count == 0)
        {
            CurrentRun.Text = "No intervals recorded.";
            Timing.Text = "";
            return;
        }
        var result = Intervals.Measure(frames);
        PinRun.IsEnabled = true;
        Timing.Text = $"Mean {result.Mean:F1} ms   ·   p95 {result.P95:F1} ms";
        CurrentRun.Text = $"{runConditions}\n{timer.Elapsed.TotalSeconds:F1} s  ·  {frames.Count:N0} intervals\n" +
            $"p50    {result.P50:F1} ms\np95    {result.P95:F1} ms\np99    {result.P99:F1} ms\n" +
            $"Peak   {result.Peak:F1} ms\nOver 33 ms    {result.Slow:N0}";
    }
}
