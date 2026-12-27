// SPDX-License-Identifier: MPL-2.0
using System.ComponentModel;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows;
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
        return (T)window.Body.Content;
    }

    private static async Task CheckGallery()
    {
        var gallery = new GalleryWindow();
        ShowOffScreen(gallery);
        try
        {
            await CheckRecords(gallery);
        }
        finally { gallery.Close(); }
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
