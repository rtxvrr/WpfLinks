// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Media;

namespace WpfLinks.Demo;

public partial class ExplorerWindow
{
    internal readonly record struct Intervals(double Mean, double P50, double P95, double P99, double Peak, int Slow)
    {
        internal static Intervals Measure(List<double> values)
        {
            values.Sort();
            double At(double fraction) => values[(int)Math.Ceiling(values.Count * fraction) - 1];
            return new(values.Average(), At(.50), At(.95), At(.99), values[^1], values.Count(n => n > 33));
        }
    }

    private string DescribeRun()
    {
        string mode = BundleToggle.IsChecked == true ? "bundle on" : "bundle off";
        double scale = VisualTreeHelper.GetDpi(Surface).DpiScaleX;
        return $"Seed {seed}  ·  {Connections.Count:N0} links\n" +
            $"{Surface.ActualWidth:F0} × {Surface.ActualHeight:F0} DIP  ·  {scale:P0}\n" +
            $"{Links.GetShape(Surface)}  ·  {mode}";
    }

    private void ReadStats(object sender, RoutedEventArgs e)
    {
        if (timer.IsRunning)
            return;
        // Count only on demand so the inspection never adds a graph walk to a sampled frame.
        var counts = Connections.GroupBy(link => Links.GetStatus(Surface, link))
            .OrderBy(g => g.Key).ToDictionary(g => g.Key, g => g.Count());
        int paths = counts.GetValueOrDefault(LinkStatus.Visible) + counts.GetValueOrDefault(LinkStatus.Continuation);
        int realized = Descendants(Surface).Count(e => Links.GetId(e) != null);
        PathCount.Text = paths == 1 ? "1 path" : $"{paths} paths";
        PathReport.Text = $"{Connections.Count:N0} records  ·  {realized:N0} controls\n" +
            string.Join("\n", counts.Select(p => $"{p.Key}    {p.Value:N0}"));

        if (RoutePicker.SelectedItem is not Link selected)
        {
            SelectedReport.Text = "No connection selected.";
            return;
        }
        var status = Links.GetStatus(Surface, selected);
        string hint = status switch
        {
            LinkStatus.Continuation => "Show ends brings the second port into view.",
            LinkStatus.Bundled => "Next in bundle selects another member.",
            LinkStatus.Visible => "Both attachment points are in view.",
            LinkStatus.Unrealized or LinkStatus.Offscreen => "Choose Show ends to reveal both rows.",
            LinkStatus.SameEndpoint => "Expand the shared parent.",
            _ => "Check the port names and current group state."
        };
        SelectedReport.Text = $"{selected.Source} → {selected.Target}\n{status} · {hint}";
    }

    private void Pin_Click(object sender, RoutedEventArgs e)
    {
        PinnedRun.Text = CurrentRun.Text;
        ReferenceRun.Visibility = Visibility.Visible;
    }
}
