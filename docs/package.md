# WpfLinks

Connect existing WPF controls with an editable path. This package has
no third-party runtime dependencies. Use it in a Windows desktop project
with WPF enabled.

## Draw the first path

Give the view model a collection of records. Use the same ID strings in
the view. A connection can have its own ID even when several connections
share an endpoint.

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

Set `DataContext = new Mixer();` after `InitializeComponent()` in the
window constructor. Put the following Grid in the window.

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

Hold Shift and drag from the text box to Headphones. Press Escape to cancel.
Select a line in the gap and press Delete to remove it. With a custom window
template, place an AdornerDecorator around the Grid if there is no adorner layer.

## Integration

Use `Links.Ports` to attach named connectors. A virtualized list can report
where a hidden row belongs through `ItemLinkLayout`. Call
`Links.GetStatus(host, link)` to check a connection without keeping a
reference to a control.

Use a separate host for each WPF window. The package includes opt-in
routing and input experiments in `WpfLinks.Experimental`. See the
[project](https://github.com/rtxvrr/WpfLinks) for the demo, the compatibility
matrix, documentation and source under MPL 2.0.
