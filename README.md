# WpfLinks

Connect two existing WPF controls by holding **Shift** and dragging with
the left mouse button. A preview follows the pointer. Release over a
second marked control to add a link, or press **Esc** to cancel. Ordinary
clicks, text editing and scrolling stay with the controls.

## Try it

On Windows, install the .NET SDK listed in [global.json](global.json).
Run these commands at the root of the checkout.

```powershell
dotnet restore WpfLinks.slnx --locked-mode
dotnet run --project samples/WpfLinks.Demo -c Release --no-restore
```

The audio routing example starts with three links. Drag from **Studio mic**
to **Live stream** while holding Shift. Move the microphone slider and
watch the lines follow it. Scroll the outputs, then choose **Undo**.
The example edits a collection in memory. It never opens an audio device.

## Connect controls in your own view

Reference `src/WpfLinks/WpfLinks.csproj` from your WPF project or install
the package from your local build. Expose a collection on the view's
existing data context. Leave it empty to start with a blank view.

```csharp
using System.Collections.ObjectModel;
using WpfLinks;

public sealed class RoutingViewModel
{
    public ObservableCollection<Link> Connections { get; } =
        [new Link("mic", "recorder")];
}
```

Bind `Links.Connections` to a common ancestor. Give each endpoint a
unique, case-sensitive `Links.Id`. Keep your existing layout panels.

```xml
<Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
      xmlns:wl="clr-namespace:WpfLinks;assembly=WpfLinks"
      wl:Links.Connections="{Binding Connections}" MinWidth="420">
    <TextBox wl:Links.Id="mic" Text="Studio mic" Width="140"
             HorizontalAlignment="Left" VerticalAlignment="Center" />
    <StackPanel HorizontalAlignment="Right" VerticalAlignment="Center">
        <ToggleButton wl:Links.Id="recorder" Content="Recorder" Width="120" />
        <ToggleButton wl:Links.Id="stream" Content="Live stream" Margin="0,32,0,0" />
    </StackPanel>
</Grid>
```

- A gesture appends a `Link(Source, Target)` on the UI thread. A control
  can participate in any number of links. The gesture ignores self-links
  and a second connection between the same pair in either direction.
- Remove items or call `Connections.Clear()` on the UI thread to erase
  lines. The collection stores strings, so a view model can save it
  without keeping a window alive. The caller owns validation of items
  inserted directly.
- Set `wl:Links.Modifiers="Ctrl"` on the host to reserve Ctrl instead of
  Shift. For a dedicated linking mode use `{x:Static ModifierKeys.None}`
  with the usual XAML `x` namespace. That mode consumes plain left-button
  input on marked controls. The demo shows how to turn it off.

## Scope of 0.1.0

Use one loaded `FrameworkElement` host under an `AdornerLayer` in the same
WPF window. Standard window templates normally provide the layer. With
a custom template, place an `AdornerDecorator` around the host if needed.
A host without a layer stays inactive. Endpoints may be plain `UIElement`
instances. Nested hosts maintain separate sets of IDs.

Lines follow rectangular bounds through standard 2D transforms. A link
disappears if either center scrolls out of view, an ID is absent or
ambiguous, or the two bounds leave no gap along the line. The collection
keeps the link. Lines pass over intervening controls and do not intercept
input. They do not route around obstacles or follow custom shape outlines.

See [verification notes](docs/verification.md) for tested environments,
timings and limits, and [Contributing](CONTRIBUTING.md) for builds,
task branches and releases.

[Mozilla Public License 2.0](LICENSE) · [Copyright and dependencies](NOTICE.md)
