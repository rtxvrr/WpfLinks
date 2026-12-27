// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Controls;
using WpfLinks.Experimental;

namespace WpfLinks.Demo;

public partial class GalleryWindow : Window
{
    private sealed record Example(string Key, string Title, string Instructions, Func<UserControl> Create);
    private static readonly Example[] Pages =
    [
        new("patch", "Patch bay",
            "Drag from an input to an output. Select a line and press Delete to remove it. Switch shapes or fold the inputs while connected.",
            () => new PatchPage()),
        new("data", "Data and files",
            "Shift-drag between ports. Each line edits an application record. Save and reopen the versioned JSON file.",
            () => new RecordsPage()),
        new("rows", "Variable rows",
            "50,000 virtual rows wrap and expand. Jump to a row to connect it to Preview. Shift-drag to add another destination.",
            () => new VariableRowsPage()),
        new("adapters", "Nested lists",
            "Choose a route and show both ends. Collapse the folders, reverse the rows or filter the lists. Shift-drag to connect any pair of ports.",
            () => new AdaptersPage()),
        new("grid", "DataGrid cells",
            "Click an OUT port, then an IN port. Sort or filter the grid, then use Show both cells to find a link by its original IDs.",
            () => new GridPage()),
        new("input", "Input and DPI",
            "Choose a control and change its layout scale. Move the window to another display to measure the actual monitor scale.",
            () => new InputPage()),
        new("batch", "Bulk edit",
            "Select tracks and a destination. Preview counts all selected pairs. Dashed lines are proposals. Apply only valid links or require the entire batch to pass.",
            () => new BatchPage()),
        new("selection", "Link selection",
            "Ctrl-click paths or select rows. Reload copies to keep the selection by ID. Change several routes in one operation and undo the edit.",
            () => new SelectionPage()),
        new("approve", "Delayed validation",
            "Shift-drag to submit a connection or send a test request. The simulated server can approve, reject or reply out of order. Dashes mark the pending route.",
            () => new ApprovalPage()),
        new("compare", "Compare diagrams",
            "Compare the saved diagram with an edit. Shift-drag to add another connection. Turn off stable IDs to count a move as a removal and an addition.",
            () => new ComparePage()),
        new("trace", "Trace a path",
            "Follow the arrows from a chosen output. Change depth and close the processing group. The trace still follows the hidden records and stops at cycles.",
            () => new TracePage()),
        new("fan", "Shared source",
            "Move one source with 200 or 1,000 live destinations. Compare a single record replacement with updating the whole fan.",
            () => new FanPage()),
        new("audit", "Find problems",
            "Review all 5,000 sources. Filter by issue, select a row and send it to Main. The optional rule also blocks Reserve. Totals include collapsed and offscreen rows.",
            () => new AuditPage()),
        new("contact", "Touch and pen",
            "Drag a circular grip or enable two taps. Swipe the row body to scroll. Each successful gesture should add exactly one route. This example needs a real pen or touchscreen for hardware checks.",
            () => new ContactPage()),
        new("routes", "Custom routes",
            "Switch between two application routers and a built-in curve. Move the endpoint or change the clearance. The invalid example falls back to the automatic path.",
            () => new RoutesPage()),
        new("motion", "Motion and ports",
            "Add or remove a link, then change the curve. Shift-drag between badges to make your own connections. Toggle the templates or contrast to compare the port styles.",
            () => new MotionPage()),
        new("maze", "Obstacle routing",
            "Move the central barrier, close the corridor or deliberately expire the time budget. Dashes indicate the automatic fallback when no safe route is available.",
            () => new MazePage()),
        new("bridge", "Crossings",
            "Select a diagonal to see the gap beneath it. Move a port to suspend marks until the lines settle. Shared ends stay joined and the original paths remain selectable.",
            () => new BridgePage()),
        new("branches", "Shared branches",
            "One output feeds 100 individually named inputs. Click the count to list the recipients. Choose any row to trace the entire path or switch off the shared segment.",
            () => new BranchPage()),
        new("points", "Waypoints",
            "Drag a numbered point or move it with the arrow keys. Choose its origin, scroll the source or resize the drawing. Delete removes one point. Automatic restores the curve.",
            () => new PointsPage()),
        new("svg", "Export SVG",
            "Inspect the file before saving. Only the upper caption can be shared. Hide its route and even that caption disappears. The main demo also exports a drawing from Style.",
            () => new SvgPage()),
        new("windows", "Window boundaries",
            "Open a second view, then press Send and Receive. Each half draws to the same named handoff. Check focus, hit testing and DPI in the report.",
            () => new WindowsPage()),
        new("diagnostics", "Runtime diagnostics",
            "These live controls contain three configuration errors. Repair them one at a time. The checks read the current view and leave the connection collection alone.",
            () => new DiagnosticsPage()),
        new("xaml", "XAML checker",
            "Edit a complete view, then choose Analyze. The checker reads declarations as XML. It never creates controls or evaluates bindings. Choose a finding to jump to its line.",
            () => new XamlPage()),
    ];

    private readonly Dictionary<string, UserControl> pages = [];

    public GalleryWindow(string key = "patch")
    {
        InitializeComponent();
        DemoPalette.ApplyTo(this);
        Menu.ItemsSource = Pages;
        Open(key);
        Closed += (_, _) =>
        {
            foreach (var owner in pages.Values.OfType<IDisposable>())
                owner.Dispose();
            pages.Clear();
        };
    }

    internal void Open(string key)
    {
        Menu.SelectedItem = Pages.FirstOrDefault(e => e.Key == key) ?? Pages[0];
        Menu.ScrollIntoView(Menu.SelectedItem);
    }

    private void ExampleChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Menu.SelectedItem is not Example example)
            return;
        if (!pages.TryGetValue(example.Key, out var view))
            pages.Add(example.Key, view = example.Create());
        Heading.Text = example.Title;
        Instructions.Text = example.Instructions;
        Body.Content = view;
        SavePaths.Visibility = Drawing == null ? Visibility.Collapsed : Visibility.Visible;
        ExportResult.Text = "";
    }

    // Only examples with one named host share this action. The SVG example owns its label policy.
    private FrameworkElement? Drawing => Body.Content is UserControl view and not SvgPage
        ? view.FindName("Host") as FrameworkElement : null;

    internal byte[]? CapturePaths() => Drawing is { } host ? SceneSvg.Render(LinkScene.Capture(host)) : null;

    private void Export(object sender, RoutedEventArgs e)
    {
        if (CapturePaths() is { } bytes)
            ExportResult.Text = SceneSvg.Save(this, bytes);
    }
}
