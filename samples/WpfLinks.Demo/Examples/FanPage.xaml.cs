// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace WpfLinks.Demo;

public partial class FanPage : UserControl
{
    private readonly double[] times = new double[120];
    private readonly Stopwatch clock = new();
    private int sample;
    private TimeSpan lastFrame;

    public FanPage() => InitializeComponent();

    private void LoadGraph_Click(object sender, RoutedEventArgs e)
    {
        Clear(sender, e);
        int visible = Count.SelectedIndex == 0 ? 200 : 1_000;
        var model = new ObservableCollection<Link>();
        for (int i = 0; i < 100_000; i++)
        {
            model.Add(new(i < visible ? "hub" : $"s{i}", $"d{i}"));
            if (i >= visible)
                continue;
            var target = new Border { Background = i % 2 == 0 ? Brushes.SteelBlue : Brushes.CadetBlue };
            Links.SetId(target, model[i].Target);
            Targets.Children.Add(target);
        }
        Links.SetConnections(Host, model);
        Run.IsEnabled = Change.IsEnabled = true;
        Report.Text = $"100,000 links loaded · {visible:N0} visible · Ready";
    }

    private void Clear(object sender, RoutedEventArgs e)
    {
        Stop(sender, e);
        Links.SetConnections(Host, null);
        Targets.Children.Clear();
        Motion.Y = 0;
        Run.IsEnabled = Change.IsEnabled = false;
        Report.Text = "No graph loaded.";
    }

    private void Recolor(object sender, RoutedEventArgs e)
    {
        var links = Links.GetConnections(Host)!;
        int i = Targets.Children.Count / 3;
        long start = Stopwatch.GetTimestamp();
        links[i] = links[i] with { Color = links[i].Color == null ? Colors.OrangeRed : null, Thickness = links[i].Color == null ? 3 : null };
        Links.Synchronize(Host);
        Report.Text = $"One replacement and refresh · {Stopwatch.GetElapsedTime(start).TotalMilliseconds:F3} ms";
    }

    private void Toggle(object sender, RoutedEventArgs e)
    {
        if (clock.IsRunning)
        {
            Stop(sender, e);
            return;
        }
        sample = 0;
        lastFrame = TimeSpan.MinValue;
        Run.Content = "Pause";
        clock.Restart();
        CompositionTarget.Rendering += Step;
    }

    private void Stop(object sender, RoutedEventArgs e)
    {
        CompositionTarget.Rendering -= Step;
        clock.Stop();
        Run.Content = "Start motion";
    }

    private void Step(object? sender, EventArgs e)
    {
        var frame = ((RenderingEventArgs)e).RenderingTime;
        if (lastFrame == frame)
            return;
        lastFrame = frame;
        double y = Math.Sin(clock.Elapsed.TotalSeconds * 1.8) * Host.ActualHeight * .36;
        long start = Stopwatch.GetTimestamp();
        Motion.Y = y;
        Links.Synchronize(Host);
        times[sample++] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        if (sample < times.Length)
            return;
        sample = 0;
        Array.Sort(times);
        Report.Text = $"{Targets.Children.Count:N0} visible · Last 120 transform and refresh calls · " +
            $"p50 {times[59]:F2} ms · p95 {times[113]:F2} ms · p99 {times[118]:F2} ms · Excludes composition";
    }
}
