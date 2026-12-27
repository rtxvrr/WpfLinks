# Demo guide

## Start with a task

The gallery contains 24 working views. Choose **Examples** in the explorer.
For a packaged Windows build use `.\WpfLinks.Demo.exe --examples patch` in
PowerShell. Substitute any key in the table below. From a checkout run
`dotnet run --project samples/WpfLinks.Demo -c Release -- --examples patch`.

| View | Key | Try this |
| --- | --- | --- |
| Patch bay | `patch` | Drag Drum loop to Headphones. Group inputs, switch to Steps and expand. Select the orange line and press Delete. |
| Nested lists | `adapters` | Select Route 006, collapse all, reverse the order and filter. Show both ends should find the original ports. [How the adapter works](adapters.md) |
| Link selection | `selection` | Ctrl-click two paths, reload in reverse order and send the selection to Reserve. Undo the whole edit. [Selection rules](identity.md) |
| Motion and ports | `motion` | Toggle templates, add a connection and change the curve. Adjust the duration, then enable contrast. [Animation limits](motion.md) |
| Shared source | `fan` | Load 100,000 links. Move 200 or 1,000 paths together, pause, then recolor a single link. [What the timer includes](profiling.md) |

## Try the load test

On Windows, use the SDK pinned in [global.json](../global.json). Run from
the checkout root.

```powershell
dotnet restore WpfLinks.slnx --locked-mode
dotnet run --project samples/WpfLinks.Demo -c Release --no-restore
```

The load test starts with 2,500 rows per side and 200 distinct links.
Hold **Shift** and drag from a source to a destination. Choose **Drag**
to work without a modifier or **Custom…** to pick the button, extra key
and modifiers independently. Press **Esc** during a drag to cancel.

- Enable **Two clicks**, click the port on **Feed 1**, choose **Last rows**
  and click the port on **Output 2500**. Use **Show ends** to check the
  result. **Top** returns both lists to the start.
- Select a line and drag either orange handle to move one end. Try
  **Undo** and **Redo** after moving, deleting or replacing a link.
- Under **Edit**, choose **Directed** and **Both directions** for a
  return path or **Parallel** for repeated pairs. Try a busy input with
  **One · reject if busy** and **One · replace if busy**. Hover over a
  crossed-out port during an edit to see why it cannot accept the link.
- While dragging, hold near a list edge to scroll or over a collapsed
  header to expand it. Adjust the delay under **While dragging**.
  See [editing connections](editing.md) for the corresponding API.
- Drag from **Rack 1** to **Hub 1** for a direct group link. The group
  headers also represent their children when collapsed.
- **Drag from rows** lets the entire row start or finish a link.
  Clear it to require the circular ports. A plain click toggles a group.
- **Show offscreen links** keeps a line to the edge of a scrolled list.
  Pick a line or an entry in **Connections**, then choose **Show ends**.
- **Shuffle 200** replaces the current links and expands the lists.
  **Dense 200** replaces the links with pairs in the first five groups
  per side and collapses the lists. Turn off **Bundle group links** to
  see all 200 paths at once. **Next in bundle** selects individual records.
  **Delete** in this explorer removes one connection.
- **Find** searches names, connection IDs, groups and ports. Click an edge
  marker to reveal just the far end. Pick a selected curve again to list
  overlapping records. **Focus** dims unrelated connections.
- **Keys** connects and moves ports from the keyboard. See
  [navigation and accessibility](navigation.md) for shortcuts,
  contrast settings and UI Automation support.
- **Style** changes port symbols, line ends and labels. Try a ring at the
  source and an arrow at the destination. See [styling](styling.md)
  to map a connection state to a resource.
- Open **Stats** to count paths and inspect the selected record. Choose
  **Dense 200** and **Test scroll**. After ten seconds, choose **Pin this
  run**, turn off **Bundle group links** and run the test again.
  The panel reports [WPF callback intervals](verification.md).

Append `-- --studio` for a smaller explorer with two nesting levels and
a two-port camera. Append `-- --audio` to try a TextBox, ComboBox and
ToggleButtons. Choose **Examples** to open the other working samples.
The [data examples](data.md) include a JSON file round trip,
50,000 variable-height rows and editable DataGrid cells. The examples
write files only when you choose to save or export.
Try [bulk selection, delayed replies, comparison, tracing and issue
filters](model-examples.md) on the built-in datasets. The experimental
touch and pen adapter is disabled by default.

## More gallery views

Open **Examples** or pass a key on the command line. The window keeps
your edits when you switch between examples.

```powershell
dotnet run --project samples/WpfLinks.Demo -c Release -- --examples maze
```

| Goal | Keys | Details |
| --- | --- | --- |
| Bind records, load JSON or try virtual rows and cells | `data`, `rows`, `grid` | [Data and virtualization](data.md) |
| Measure alignment or test larger contact zones | `input`, `contact` | [Input checks](physical-input.md) |
| Preview bulk changes or reorder approval replies | `batch`, `approve` | [Model examples](model-examples.md) |
| Compare revisions, trace a cycle or find unmatched rows | `compare`, `trace`, `audit` | [Model examples](model-examples.md) |
| Route around walls, mark crossings or edit bends | `routes`, `maze`, `bridge`, `branches`, `points` | [Routing experiments](routing.md) |
| Export SVG or compare local views | `svg`, `windows` | [Integration limits](integration.md) |
| Locate invalid IDs, port types or missing hosts | `diagnostics`, `xaml` | [Runtime and static checks](integration.md) |

Use **Style → Save visible SVG…** to export from the explorer. The file
omits captions, endpoint names and UI content. The separate SVG example
lets you approve one specific caption and examine the result.
