// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace WpfLinks.Demo;

internal static partial class DemoCheck
{
    private static async Task CheckGrid(GalleryWindow window, bool input)
    {
        var page = await Page<GridPage>(window, "grid");
        var grid = page.Sources;
        var first = page.Routes[0];
        Require(page.Targets.FrozenColumnCount == 1 && grid.FrozenColumnCount == 1 &&
            Links.GetStatus(page.Host, first) == LinkStatus.Visible, "Frozen grid ports are unavailable.");
        var chrome = System.Windows.Documents.AdornerLayer.GetAdornerLayer(page.Host).GetAdorners(page.Host)
            .Single(a => a.GetType().Assembly == typeof(Links).Assembly);
        var ports = (System.Windows.Media.DrawingVisual)System.Windows.Media.VisualTreeHelper.GetChild(
            chrome, System.Windows.Media.VisualTreeHelper.GetChildrenCount(chrome) - 1);
        var rings = ports.Children.OfType<System.Windows.Media.DrawingVisual>()
            .Where(v => v.Drawing != null && v.Drawing.Children.Count == 3)
            .SelectMany(v => v.Drawing.Children.OfType<System.Windows.Media.GeometryDrawing>())
            .Select(drawing => drawing.Geometry).OfType<System.Windows.Media.EllipseGeometry>()
            .Where(ellipse => ellipse.RadiusX == 6).ToArray();
        Require(rings.Length == 2 && rings.All(r => ReferenceEquals(Links.HitTest(page.Host, r.Center), first)),
            "A grid handle is obscured by a scroll bar or a row header.");
        Require(Links.ChooseEndpoint(page.Host, "take-3/send", "out"), "Could not choose a source cell.");
        int count = page.Routes.Count;
        page.SortRows();
        await Idle();
        Require(((GridPage.Row)grid.Items[0]).Number == 2000, "The sort did not move the source cell.");
        if (Links.GetPendingSource(page.Host) != null)
        {
            Require(Links.ChooseEndpoint(page.Host, "bus-2/input", "in"), "The sorted draft did not commit.");
            var added = page.Routes[^1];
            Require(added.Source == "take-3/send" && added.Target == "bus-2/input" && page.Routes.Count == count + 1,
                "Sorting silently reassigned an endpoint to another record.");
            page.Reveal();
            await Idle();
            Require(Links.GetStatus(page.Host, added) == LinkStatus.Visible, "Could not reveal a sorted cell.");
        }
        else
            Require(page.Routes.Count == count, "Cancelling a sorted draft changed the collection.");
        page.SortRows();
        page.Selection.SelectedItem = first;
        page.Reveal();
        await Idle();
        Require(Links.ChooseEndpoint(page.Host, first.Source, "out"), "Could not start a grid draft.");
        page.Filter.IsChecked = true;
        await Idle();
        Require(Links.GetPendingSource(page.Host) == null && grid.Items.Count == 1000 &&
            Links.GetStatus(page.Host, first) != LinkStatus.Visible, "Filtering left a stale draft or drawing.");
        page.Freeze.IsChecked = false;
        page.Reveal();
        await Idle();
        Require(ReferenceEquals(page.Routes[0], first) && Links.GetStatus(page.Host, first) == LinkStatus.Visible &&
            grid.FrozenColumnCount == 0, "Clearing the filter did not restore the original link.");
        page.Freeze.IsChecked = true;
        await Idle();
        grid.SelectedCells.Clear();
        for (int r = 0; r < 2; r++)
        for (int c = 0; c < 2; c++)
            grid.SelectedCells.Add(new DataGridCellInfo(grid.Items[r], grid.Columns[c]));
        Require(grid.SelectedCells.Count == 4 && ApplicationCommands.Copy.CanExecute(null, grid),
            "Selecting a range no longer enables Copy.");
        Require(!Links.GetAllowElementDrag(page.Host) && !grid.Columns[1].IsReadOnly &&
            grid.Columns[2].IsReadOnly, "The data editor became a port.");
        if (input)
            await CheckGridInput(grid);
        Console.WriteLine("DataGrid: stable IDs, sort, filter, frozen columns and range selection passed.");
    }

    // Only on a dedicated test desktop. Normal --check never enters an editor or uses the clipboard.
    private static async Task CheckGridInput(DataGrid grid)
    {
        int copied = 0;
        grid.CopyingRowClipboardContent += (_, e) => copied += e.ClipboardRowContent.Count;
        ApplicationCommands.Copy.Execute(null, grid);
        Require(copied == 4, "Copy did not enumerate the selected rectangle.");
        var row = (GridPage.Row)grid.Items[0];
        grid.CurrentCell = new DataGridCellInfo(row, grid.Columns[1]);
        await Idle();
        Require(grid.BeginEdit(), "The grid rejected an ordinary cell edit.");
        await Idle();
        var box = (TextBox)grid.Columns[1].GetCellContent(row);
        box.Text = "Edited cell";
        Require(grid.CommitEdit(DataGridEditingUnit.Cell, true) &&
            grid.CommitEdit(DataGridEditingUnit.Row, true) && row.Description == "Edited cell",
            "The edited value did not reach the record.");
    }
}
