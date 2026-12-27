# Connect existing controls

The shortest path is to bind a collection, then give each endpoint an ID.
A port is useful when a control accepts more than one type of connection.

## Use a local package

In PowerShell at the repository root, build the package into its own feed.
The commands use the SDK pinned by [global.json](../global.json).

```powershell
dotnet restore WpfLinks.slnx --locked-mode
dotnet pack src/WpfLinks/WpfLinks.csproj -c Release --no-restore -o artifacts/feed
$feed = (Resolve-Path artifacts/feed).Path
```

In the same shell, go to the directory containing your WPF project.
Install from that feed, then restore using your usual package sources.
Keep the local feed available to your project if you clear the package cache.

```powershell
dotnet add package WpfLinks --version 1.0.0 --source $feed
```

Alternatively, add a project reference to the library. Use only one of
these references. The [compatibility table](compatibility.md) lists the
DLL selected for each Windows target.

## Add a link to a view

Expose a collection on the view's data context. For this example, assign
`DataContext = new RoutingViewModel();` after the window's
`InitializeComponent()` call. The collection initializer uses C# 12.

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

## Connect two existing lists

The [two-list sample](../samples/WpfLinks.QuickStart/MainWindow.xaml) is a
small WPF window with its own view model and two recycling ListBox controls.
Run it from the repository root.

```powershell
dotnet run --project samples/WpfLinks.QuickStart -c Release
```

1. The first and third rows are linked across the gap. A third route
   continues below the right viewport. Choose **Input 2 → Output 1000**
   in the picker and click **Show both ends**.
2. Hold Shift and drag from Input 1 to Output 1000. The view model now
   contains four records. Select the new one and press Delete in the gap.
3. For application data, replace the string items with your view models.
   Bind `wl:Links.Id="{Binding Key}"` and return the same key from
   `layout.Add<Row>(view, row => row.Key, Dock.Right, "out")`. Prefix local
   IDs when both lists can contain the same key. Keep display names separate.

The [window class](../samples/WpfLinks.QuickStart/MainWindow.xaml.cs) owns the
adapter. The model stores only records. Use the [adapter guide](adapters.md)
for groups, variable heights and filters and the [editing guide](editing.md)
to take ownership of writes.

## When a line is missing

Check `Links.GetStatus(host, link)` with the actual record in the collection.
A host needs an adorner layer. A custom window template may need an
`AdornerDecorator` around the host. A duplicate endpoint ID, a recycled row
and a missing port have different [diagnostics](visibility.md). For a view
model update, inspect the application binding log and the collection before
investigating drawing order.
