# WpfLinks

Connect existing WPF controls by dragging between them. Keep your layout,
templates and view models. A shared ancestor draws the paths and an
`ObservableCollection<Link>` holds the connections.

![Create a connection from Drum loop to Headphones, pick its curve and remove it](docs/media/connect.gif)

[NuGet](https://www.nuget.org/packages/WpfLinks/) · [Quick start](docs/quickstart.md) ·
[24 interactive examples](docs/gallery.md) ·
[Supported targets](docs/compatibility.md) · [API contract](docs/contract.md) ·
[Verification](docs/verification.md) · [Changes in 1.0](docs/changes.md)

## Install WpfLinks

In Visual Studio, open **Manage NuGet Packages → Browse**, select
**nuget.org** and search for [WpfLinks](https://www.nuget.org/packages/WpfLinks/).
Or run this command in your WPF project directory.

```powershell
dotnet add package WpfLinks --version 1.0.0
```

To build from source, reference [WpfLinks.csproj](src/WpfLinks/WpfLinks.csproj)
or [install a local package](docs/quickstart.md).

## Try the patch bay

On Windows, use the SDK pinned in [global.json](global.json). From the
repository root run

```powershell
dotnet restore WpfLinks.slnx --locked-mode
dotnet run --project samples/WpfLinks.Demo -c Release --no-restore -- --examples patch
```

Drag **Drum loop** to **Headphones**. Click the orange curve and press
**Delete**. Choose **Group inputs** to fold the three sources into one
control. Switch shapes and expand the group to see each connection return
to its original port.

## Add connections to a view

Expose this property on the view's data context.

```csharp
using System.Collections.ObjectModel;
using WpfLinks;

public sealed class Mixer
{
    public ObservableCollection<Link> Routes { get; } = new()
    {
        new Link("mic", "mix").WithId("route-1")
    };
}
```

In a window with `DataContext = new Mixer();`, bind the common parent and
give each endpoint a stable ID. A Grid, a form and an item template all
use the same attached properties.

```xml
<Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
      xmlns:wl="clr-namespace:WpfLinks;assembly=WpfLinks"
      wl:Links.Connections="{Binding Routes}"
      Background="Transparent" Focusable="True" Margin="24">
    <TextBox wl:Links.Id="mic" Text="Microphone" Width="140"
             HorizontalAlignment="Left" VerticalAlignment="Top" />
    <Button wl:Links.Id="mix" Content="Mix" Width="100"
            HorizontalAlignment="Right" VerticalAlignment="Center" />
    <Button wl:Links.Id="cue" Content="Headphones" Width="100"
            HorizontalAlignment="Right" VerticalAlignment="Bottom" />
</Grid>
```

The first connection is already visible. **Shift-drag** from the text box
to **Headphones** to create the second. **Esc** cancels a drag. A plain click
still places the caret in the text box. The patch bay above opts into a
gesture without modifiers.

## Keep the record when the view changes

![A group collapses to one input and expands again while the paths change shape](docs/media/group.gif)

A parent can represent a hidden child without changing its stored ID.
When two groups are collapsed, several records can share one path.
`ItemLinkLayout` can reveal both original rows after scrolling or recycling.
Try this with [two ordinary ListBox controls](samples/WpfLinks.QuickStart/MainWindow.xaml)
or open **Nested lists** for 50,000 rows on each side.

| What you want to do | Start here |
| --- | --- |
| Choose a key, mouse button, row body or named port | [Gestures and ports](docs/interaction.md) |
| Connect two lists, a tree or a grid | [Virtual views](docs/adapters.md) · [Editable cells](docs/data.md) |
| Validate, reconnect, undo or persist edits | [Editing and commands](docs/editing.md) · [Model examples](docs/model-examples.md) |
| Select several paths or highlight a connected chain | [Identity and bulk edits](docs/identity.md) |
| Change shape, add labels or design a port template | [Styles](docs/styling.md) · [Transitions](docs/motion.md) |
| Navigate with the keyboard and follow system contrast | [Navigation and accessibility](docs/navigation.md) |
| Explain a hidden line or measure a slow update | [Link status](docs/visibility.md) · [Profiling](docs/profiling.md) |
| Supply a router, try obstacles or export SVG | [Routing experiments](docs/routing.md) · [Integration](docs/integration.md) |

## Scope

One package contains six assemblies for .NET Framework 3.5 and 4.x,
.NET Core 3.0 and 3.1, and .NET 5–11 on Windows. The library has no
third-party runtime dependencies. The [compatibility table](docs/compatibility.md)
distinguishes package selection from runtime servicing.

Use a loaded host under an `AdornerLayer` in one WPF visual tree. The
renderer follows rectangular bounds, changes in layout and 2D transforms.
For separate windows or popups, pass a model ID between independent hosts.
See [device checks](docs/physical-input.md) for the limits of automated
input and DPI coverage. Features in `WpfLinks.Experimental` are opt-in.

[Contributing](CONTRIBUTING.md) · [Roadmap](docs/roadmap.md) ·
[Task register](docs/tasks.md) · [MPL 2.0](LICENSE) · [Notices](NOTICE.md)
