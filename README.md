# WpfLinks

Draw editable connections between existing WPF controls. Mark the controls
with attached properties and bind a collection of links to their common
ancestor. You can keep a Grid, a form, or two independently scrolling lists.

WpfLinks targets `net10.0-windows` and uses the WPF shared framework.
It has no third-party runtime packages.

## Try the demo

On Windows, use the SDK pinned in [global.json](global.json). Run from
the checkout root.

```powershell
dotnet restore WpfLinks.slnx --locked-mode
dotnet run --project samples/WpfLinks.Demo -c Release --no-restore
```

- Hold **Shift** and drag from a blue source port to a destination port.
  Press **Esc** during the drag to cancel. Choose **Drag** to work without
  a modifier, or **Ctrl + K + drag** to require both keys.
- Collapse **Studio A**, then **Capture**, then **Control room**. Lines
  move to the group headers. Select one to inspect the original endpoints.
  **Show endpoints** expands both paths and scrolls the rows into view.
- Click a curve to highlight it. Choose **Delete** to remove that one link.
  Use the connection picker to select an off-screen link.
- Change the shape, color, thickness or curvature while the links are visible.

Append `-- --audio` to the run command for the smaller example with a
TextBox, ComboBox and ToggleButtons. Both samples edit in-memory data.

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

The overlay follows rectangular bounds and 2D transforms within one
visual tree. Links pass over intervening controls. Automatic obstacle
routing, arbitrary clip paths, touch, stylus, popups and links across
separate windows are outside the tested scope.

[Gestures, ports and nested lists](docs/interaction.md) ·
[Tests and timings](docs/verification.md) ·
[Contributing](CONTRIBUTING.md) · [Task register](docs/tasks.md)

[Mozilla Public License 2.0](LICENSE) · [Copyright and dependencies](NOTICE.md)
