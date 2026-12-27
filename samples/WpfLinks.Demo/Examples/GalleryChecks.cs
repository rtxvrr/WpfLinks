// SPDX-License-Identifier: MPL-2.0
using System.ComponentModel;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace WpfLinks.Demo;

internal static partial class DemoCheck
{
    private static async Task Idle() => await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);

    private static async Task<T> Page<T>(GalleryWindow window, string key) where T : FrameworkElement
    {
        window.Open(key);
        await Idle();
        Require(window.Body.Content is T, $"Example {key} did not open.");
        var page = (T)window.Body.Content;
        if (window.SavePaths.IsVisible)
        {
            var bytes = window.CapturePaths();
            var doc = System.Xml.Linq.XDocument.Parse(Encoding.UTF8.GetString(bytes!));
            Require(doc.Root?.Name.LocalName == "svg" && !doc.Descendants().Any(n => n.Name.LocalName == "text"),
                $"The gallery export included text or invalid markup for {key}.");
        }
        else
            Require(key is "svg" or "windows" or "diagnostics" or "xaml" && window.CapturePaths() == null,
                $"Missing shared export for {key}.");
        return page;
    }

    private static async Task CheckGallery(bool quick, bool input)
    {
        var gallery = new GalleryWindow();
        ShowOffScreen(gallery);
        try
        {
            Require(gallery.Body.Content is PatchPage, "The gallery did not open the README example.");
            var patch = await Page<PatchPage>(gallery, "patch");
            await patch.Check();
            await CheckRecords(gallery);
            await CheckRows(gallery, quick ? 4 : 100);
            await CheckAdapters(gallery);
            await CheckGrid(gallery, input);
            await CheckInputScales(gallery);
            await CheckBatch(gallery);
            await CheckSelection(gallery);
            await CheckApprovals(gallery);
            await CheckComparison(gallery);
            await CheckTrace(gallery);
            var fan = await Page<FanPage>(gallery, "fan");
            fan.Count.SelectedIndex = 1;
            Click(fan.LoadGraph);
            await Idle();
            var model = Links.GetConnections(fan.Host)!;
            Require(model.Count == 100_000 && Links.GetStatus(fan.Host, model[999]) == LinkStatus.Visible
                && Links.GetStatus(fan.Host, model[1_000]) == LinkStatus.Unrealized, "Fan visibility changed.");
            Click(fan.Change);
            Require(model[333].Color == Colors.OrangeRed, "The fan changed the wrong record.");
            Click(fan.Run);
            await CheckAudit(gallery);
            Require((string)fan.Run.Content == "Start motion", "Leaving the page retained the frame handler.");
            await CheckContacts(gallery, input);
            await CheckRoutes(gallery);
            await CheckMotion(gallery);
            await CheckMaze(gallery);
            await CheckBridge(gallery);
            await CheckBranch(gallery);
            await CheckPoints(gallery);
            await CheckSvg(gallery);
            await CheckWindows(gallery, input);
            await CheckDiagnostics(gallery);
            await CheckXaml(gallery);
        }
        finally { gallery.Close(); }
    }

    private static async Task AtVisualScales(GalleryWindow window, Func<double, Task> run)
    {
        // This only changes the offscreen WPF visual tree. The HWND keeps its real monitor DPI.
        var original = VisualTreeHelper.GetDpi(window);
        try
        {
            foreach (double scale in new[] { 1, 1.25, 1.5, 2 })
            {
                VisualTreeHelper.SetRootDpi(window, new DpiScale(scale, scale));
                await Idle();
                await run(scale);
            }
        }
        finally { VisualTreeHelper.SetRootDpi(window, original); }
        await Idle();
    }

    private static async Task CheckInputScales(GalleryWindow window)
    {
        var fixture = await Page<InputPage>(window, "input");
        double maximum = 0;
        await AtVisualScales(window, async dpi =>
        {
            Require(VisualTreeHelper.GetDpi(fixture.Host).PixelsPerDip == dpi, "The fixture retained its old scale.");
            for (int control = 0; control < fixture.Kind.Items.Count; control++)
            {
                fixture.Kind.SelectedIndex = control;
                for (int scale = 0; scale < fixture.Scale.Items.Count; scale++)
                {
                    fixture.Scale.SelectedIndex = scale;
                    await Idle();
                    double error = fixture.MeasurePorts();
                    Require(error <= 1, $"{fixture.Kind.Text} at {fixture.Scale.Text} missed a port by {error} DIP.");
                    maximum = Math.Max(maximum, error);
                    Click(fixture.Record);
                }
            }
        });
        using var report = JsonDocument.Parse(fixture.Report());
        var readings = report.RootElement.GetProperty("Readings").EnumerateArray().ToArray();
        Require(readings.Length == 96 && readings.All(r => r.GetProperty("MaxErrorDip").GetDouble() <= 1)
            && readings.Select(r => (r.GetProperty("Control").GetString(), r.GetProperty("LayoutScale").GetDouble(),
                r.GetProperty("DpiX").GetDouble())).Distinct().Count() == 96 && fixture.SaveReport.IsEnabled,
            "The measurement report dropped an alignment reading.");
        fixture.Kind.SelectedIndex = 3;
        fixture.Scale.SelectedIndex = 0;
        fixture.Scenario.SelectedIndex = 2;
        await Idle();
        ((System.Windows.Controls.TextBox)fixture.TestControl.Content).Text = "Do not export this text";
        fixture.Target.Visibility = Visibility.Hidden;
        await Idle();
        Click(fixture.Record);
        string body = Encoding.UTF8.GetString(fixture.Report());
        using var missing = JsonDocument.Parse(body);
        var last = missing.RootElement.GetProperty("Readings")[96];
        Require(last.GetProperty("Scenario").GetString() == "Escape"
            && last.GetProperty("MaxErrorDip").ValueKind == JsonValueKind.Null && !body.Contains("Do not export"),
            "A missing path must stay unmeasured and control text must stay private.");
        Click(fixture.ClearReport);
        Require(!fixture.SaveReport.IsEnabled && !fixture.ClearReport.IsEnabled, "The report did not reset.");
        fixture.Target.Visibility = Visibility.Visible;
        Console.WriteLine($"Input fixtures: 6 controls x 4 layout scales x 4 visual DPI scales, max error {maximum:F3} DIP.");
    }

    private static async Task CheckRows(GalleryWindow window, int jumps)
    {
        var page = await Page<VariableRowsPage>(window, "rows");
        var first = page.Layout.Viewer;
        Require(first != null && page.Rows.Items.Count == 50000, "Missing virtual scroll owner.");
        var top = page.Layout.Heights[0];
        var toggle = ExplorerWindow.Descendants(page.Rows).OfType<System.Windows.Controls.Primitives.ToggleButton>()
            .First(button => button.DataContext == page.Rows.Items[0]);
        toggle.IsChecked = true;
        await Idle();
        Require(page.Layout.Heights[0] > top && page.Layout.Locate("Take 50000", "out") != null,
            "The measured detail height or virtual boundary is stale.");
        double maximum = 0;
        int peak = 0;
        for (int pass = 0; pass < 2; pass++)
        {
            if (pass == 1)
            {
                page.Narrow.IsChecked = true;
                page.SwapTemplate();
                await Idle();
                Require(page.Layout.Viewer != null && page.Layout.Viewer != first,
                    "The adapter retained the previous scroll owner.");
            }
            var seed = new Random(730);
            for (int i = 0; i < jumps; i++)
            {
                int index = i == 0 ? 49999 : i == 1 ? 0 : seed.Next(50000);
                var link = page.Jump(index);
                await Idle();
                if (i == 0)
                    Require(page.Layout.Locate("Take 1", "out") is { } edge && edge.Position.Y < page.Host.ActualHeight / 2,
                        "A recycled row was pinned to the wrong end of the viewport.");
                var endpoint = ExplorerWindow.Descendants(page.Rows).FirstOrDefault(e => Links.GetId(e) == link.Source);
                Require(endpoint != null && Links.GetStatus(page.Host, link) == LinkStatus.Visible,
                    $"Reveal {pass}/{i} did not reach {link.Source} ({Links.GetStatus(page.Host, link)}).");
                var expected = endpoint!.TranslatePoint(new Point(endpoint.ActualWidth, endpoint.ActualHeight / 2), page.Host);
                var path = Links.GetPath(page.Host, link)!;
                Require(path.IsFrozen, "The snapshot retained mutable geometry.");
                var start = PathGeometry.CreateFromGeometry(path).Figures[0].StartPoint;
                maximum = Math.Max(maximum, (start - expected).Length);
                peak = Math.Max(peak, page.Layout.Realized);
            }
        }
        Require(maximum <= 1 && peak is > 1 and < 150 && page.Layout.Measured > jumps,
            $"Unexpected alignment, realized count or measured heights: {maximum}, {peak}, {page.Layout.Measured}.");
        Console.WriteLine($"Variable rows: 50,000 rows, 2 x {jumps} jumps, maximum error {maximum:F3} DIP, peak {peak} containers.");
    }

    private static async Task CheckRecords(GalleryWindow window)
    {
        var page = await Page<RecordsPage>(window, "data");
        var links = page.Routes;
        Require(links.Count == 3 && links.All(l => Links.GetStatus(page.Host, l) == LinkStatus.Visible),
            "Application records did not draw.");
        var copy = links.ToArray();
        byte[] bytes = PatchFile.Encode(links.Records);
        string path = Path.Combine(Path.GetTempPath(), $"WpfLinks-{Guid.NewGuid():N}.json");
        try
        {
            PatchFile.Save(path, links.Records);
            Require(bytes.SequenceEqual(PatchFile.Read(path)), "Disk round-trip changed the patch bytes.");
        }
        finally { File.Delete(path); }

        window.Width -= 80;
        page.Rows.Items.SortDescriptions.Add(new SortDescription("Source", ListSortDirection.Descending));
        window.Resources["Accent"] = System.Windows.Media.Brushes.SteelBlue;
        await Idle();
        Require(PatchFile.Encode(links.Records).SequenceEqual(bytes), "View state leaked into the file.");
        page.Rows.Items.SortDescriptions.Clear();
        window.Width += 80;
        window.Resources["Accent"] = System.Windows.Media.Brushes.RoyalBlue;
        page.Rows.SelectedItem = links[0];
        page.ChangeRecord(false);
        Require(!links.Records[0].Live && links[0].Color == null, "A record update did not reach the drawing.");
        page.ChangeRecord(true);
        Require(links[0].Target == "disk", "Replacing an application record left a stale link.");
        page.LoadBytes(bytes);
        await Idle();
        Require(copy.SequenceEqual(links), "Stable IDs, ports or styles were lost.");
        page.LoadBytes(Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(bytes).Replace("screen", "legacy-monitor")));
        Require(copy.SequenceEqual(links) && page.Notice.Text.Contains("1 renamed"), "Legacy endpoint migration failed.");
        var saved = links[0];
        foreach (var invalid in new[] { "{}", "{\"version\":2,\"routes\":[]}", "{\"version\":1,\"routes\":[null]}",
                     Encoding.UTF8.GetString(bytes).Replace("A-02", "A-01") })
        {
            bool refused = false;
            try { page.LoadBytes(Encoding.UTF8.GetBytes(invalid)); }
            catch (Exception ex) when (ex is InvalidDataException or JsonException) { refused = true; }
            Require(refused && ReferenceEquals(saved, links[0]), "A malformed file replaced active data.");
        }
        page.Missing.IsChecked = true;
        await Idle();
        Require(Links.GetStatus(page.Host, saved) == LinkStatus.MissingPort, "The missing port should suspend the path.");
        page.Missing.IsChecked = false;
        await Idle();
        Require(Links.GetStatus(page.Host, saved) == LinkStatus.Visible && ReferenceEquals(saved, links[0]),
            "Restoring the port did not restore the old record.");
        Console.WriteLine("Data example: projection, schema validation, deterministic save and missing-port recovery passed.");
    }
}
