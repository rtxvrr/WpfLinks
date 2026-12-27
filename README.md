# WpfLinks

Draw editable connections between existing WPF controls. Mark the controls
with attached properties and bind a collection of links to their common
ancestor. You can keep a Grid, a form, or two independently scrolling lists.

One package covers WPF projects on .NET Framework 3.5 and 4.x, .NET
Core 3.0 and 3.1, and .NET 5–11 on Windows. The demo uses .NET 10.
The library has no third-party runtime packages. Check the
[target matrix and legacy limits](docs/compatibility.md) before deploying.

## Try the demo

On Windows, use the SDK pinned in [global.json](global.json). Run from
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
  See [editing connections](docs/editing.md) for the corresponding API.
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
  **Delete** always removes one connection.
- **Find** searches names, connection IDs, groups and ports. Click an edge
  marker to reveal just the far end. Pick a selected curve again to list
  overlapping records. **Focus** dims unrelated connections.
- **Keys** connects and moves ports from the keyboard. See
  [navigation and accessibility](docs/navigation.md) for shortcuts,
  contrast settings and UI Automation support.
- **Style** changes port symbols, line ends and labels. Try a ring at the
  source and an arrow at the destination. See [styling](docs/styling.md)
  to map a connection state to a resource.
- Open **Stats** to count paths and inspect the selected record. Choose
  **Dense 200** and **Test scroll**. After ten seconds, choose **Pin this
  run**, turn off **Bundle group links** and run the test again.
  The panel reports [WPF callback intervals](docs/verification.md).

Append `-- --studio` for a smaller explorer with two nesting levels and
a two-port camera. Append `-- --audio` to try a TextBox, ComboBox and
ToggleButtons. Choose **Examples** to open the other working samples.
The [data examples](docs/data.md) include a JSON file round trip,
50,000 variable-height rows and editable DataGrid cells. The examples
write files only when you choose to save or export.
Try [bulk selection, delayed replies, comparison, tracing and issue
filters](docs/model-examples.md) on the built-in datasets. The experimental
touch and pen adapter is disabled by default.

## Try a specific example

Open **Examples** or pass a key on the command line. The window keeps
your edits when you switch between examples.

```powershell
dotnet run --project samples/WpfLinks.Demo -c Release -- --examples maze
```

| Goal | Keys | Details |
| --- | --- | --- |
| Bind records, load JSON or try virtual rows and cells | `data`, `rows`, `grid` | [Data and virtualization](docs/data.md) |
| Measure alignment or test larger contact zones | `input`, `contact` | [Input checks](docs/physical-input.md) |
| Preview bulk changes or reorder approval replies | `batch`, `approve` | [Model examples](docs/model-examples.md) |
| Compare revisions, trace a cycle or find unmatched rows | `compare`, `trace`, `audit` | [Model examples](docs/model-examples.md) |
| Route around walls, mark crossings or edit bends | `routes`, `maze`, `bridge`, `branches`, `points` | [Routing experiments](docs/routing.md) |
| Export SVG or compare local views | `svg`, `windows` | [Integration limits](docs/integration.md) |
| Locate invalid IDs, port types or missing hosts | `diagnostics`, `xaml` | [Runtime and static checks](docs/integration.md) |

Use **Style → Save visible SVG…** to export from the explorer. The file
omits captions, endpoint names and UI content. The separate SVG example
lets you approve one specific caption and examine the result.

## Add a link to a view

Reference `src/WpfLinks/WpfLinks.csproj` or install the package from a
local build. Expose a collection on the view's data context.

```csharp
using System.Collections.ObjectModel;
using WpfLinks;

public sealed class RoutingViewModel
{
    public ObservableCollection<Link> Connections { get; } =
    [
        new Link("source", "preview") { SourcePort = "video", TargetPort = "in" }
    ];
}
```

Set `Links.Connections` on a common ancestor and `Links.Id` on each
endpoint. Use a unique, stable ID within the host. A port name only
needs to be unique on its own element.

```xml
<Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
      xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
      xmlns:wl="clr-namespace:WpfLinks;assembly=WpfLinks"
      wl:Links.Connections="{Binding Connections}" Background="Transparent"
      wl:Links.Modifiers="{x:Static ModifierKeys.None}"
      wl:Links.Stroke="#2564C0" wl:Links.Thickness="2.5" MinWidth="420">
    <TextBox wl:Links.Id="source" Text="Camera" Width="140" Height="64"
             HorizontalAlignment="Left" VerticalAlignment="Center" Margin="12">
        <wl:Links.Ports>
            <wl:PortCollection>
                <wl:Port Id="video" Side="Right" Offset="0.25" />
                <wl:Port Id="audio" Side="Right" Offset="0.75" Fill="Teal" />
            </wl:PortCollection>
        </wl:Links.Ports>
    </TextBox>
    <ToggleButton wl:Links.Id="preview" Content="Preview" Width="120"
                  HorizontalAlignment="Right" VerticalAlignment="Top" Margin="12">
        <wl:Links.Ports>
            <wl:PortCollection>
                <wl:Port Id="in" Side="Left" Radius="6" />
            </wl:PortCollection>
        </wl:Links.Ports>
    </ToggleButton>
</Grid>
```

Drag from the lower port to **Preview**. The first link remains in
place. The new link has `SourcePort = "audio"`. Clicking inside the text
box still lets you edit its contents.

For automatic attachment, omit both port collections and use
`new Link("source", "preview")`. The library then uses the edge facing
the other endpoint. Keep a modifier in that mode if controls need plain
left clicks. The default gesture is Shift plus the left mouse button.

## Behavior and limits

Use a loaded `FrameworkElement` host under an `AdornerLayer`. Standard
window templates normally provide the layer. With a custom template,
wrap the host in an `AdornerDecorator` if needed. A host without a layer
stays inactive. Endpoints can be ordinary `UIElement` instances.

Use `Links.GetStatus(host, link)` to [explain a missing path](docs/visibility.md).
The query observes pending collection edits. A burst of parent changes
normally needs just one index rebuild on the next frame.

The overlay follows rectangular bounds and 2D transforms within one
visual tree. Links pass over intervening controls by default. Applications
can supply explicit rectangles to the experimental obstacle router.
Arbitrary clip shapes and continuous links between windows are outside
the contract. The window example keeps separate local paths. Physical
touch, pen and mixed-monitor behavior still need [device tests](docs/physical-input.md).

[Gestures, ports and nested lists](docs/interaction.md) ·
[Tests and timings](docs/verification.md) · [Roadmap](docs/roadmap.md) ·
[Backlog](docs/backlog.md) ·
[Contributing](CONTRIBUTING.md) · [Task register](docs/tasks.md)

[Mozilla Public License 2.0](LICENSE) · [Copyright and dependencies](NOTICE.md)
