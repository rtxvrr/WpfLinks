// SPDX-License-Identifier: MPL-2.0
using Microsoft.Win32;
using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;

namespace WpfLinks.Demo;

public partial class InputPage
{
    private static readonly string[] Observations = ["Layout", "Scroll", "Escape", "Blank drop", "Alt+Tab",
        "Capture loss", "Display move", "Theme change", "Link added"];
    private readonly List<Reading> readings = [];

    private sealed record Reading(string Control, string Scenario, double DpiX, double DpiY,
        double LayoutScale, double WindowScale, double? MaxErrorDip, bool HighContrast, bool TwoClicks,
        int Links, bool Captured, int CaptureStarts, int CaptureReleases);

    private void Record_Click(object sender, RoutedEventArgs e)
    {
        if (Kind.SelectedIndex < 0 || Scenario.SelectedIndex < 0)
            return;
        var error = MeasurePorts();
        var dpi = VisualTreeHelper.GetDpi(Host);
        var transform = TransformToAncestor(Window.GetWindow(this));
        double factor = (transform.Transform(new Point(1, 0)) - transform.Transform(default)).Length;
        readings.Add(new Reading(Cases[Kind.SelectedIndex], Observations[Scenario.SelectedIndex],
            dpi.PixelsPerInchX, dpi.PixelsPerInchY, Zoom.ScaleX, factor, double.IsFinite(error) ? error : null,
            SystemParameters.HighContrast, Double.IsChecked == true,
            links.Count, Host.IsMouseCaptured, captures, releases));
        ReportStatus.Text = $"{readings.Count} recorded  ·  {readings.Count(r => r.MaxErrorDip > 1)} over 1 DIP" +
            $"  ·  {readings.Count(r => r.MaxErrorDip == null)} missing";
        SaveReport.IsEnabled = ClearReport.IsEnabled = true;
    }

    private void Clear_Click(object sender, RoutedEventArgs e)
    {
        readings.Clear();
        ReportStatus.Text = "No readings";
        SaveReport.IsEnabled = ClearReport.IsEnabled = false;
    }

    internal byte[] Report() => JsonSerializer.SerializeToUtf8Bytes(new
    {
        Build = typeof(Links).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion,
        Runtime = Environment.Version.ToString(),
        Windows = Environment.OSVersion.Version.ToString(),
        Readings = readings
    }, new JsonSerializerOptions { WriteIndented = true });

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog { Filter = "JSON report|*.json", FileName = "WpfLinks-input.json" };
        if (dialog.ShowDialog(Window.GetWindow(this)) != true)
            return;
        try
        {
            File.WriteAllBytes(dialog.FileName, Report());
            ReportStatus.Text = $"Readings saved · {readings.Count}";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ReportStatus.Text = "Could not write the file. Choose a writable folder.";
        }
    }
}
