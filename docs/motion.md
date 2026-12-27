# Port templates and transitions

Open **Motion and ports** in the gallery or run the demo with `--examples motion`.
Choose **Add link**, then switch from Bézier to Arc. Click a line and use
**Remove selected**. The duration slider makes the intermediate curve easier
to inspect. The page also supports Shift-drag between the named ports.

## Draw a port with a data template

Define the template in a resource dictionary visible to the host. A named
port's own template takes precedence over the host default. The following
view uses a letter for each output and a square for the monitor input.

```xml
<Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
      xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
      xmlns:wl="clr-namespace:WpfLinks;assembly=WpfLinks"
      wl:Links.Connections="{Binding Connections}"
      wl:Links.TransitionDuration="0:0:0.18">
    <Grid.Resources>
        <DataTemplate x:Key="Badge">
            <Grid>
                <Ellipse Fill="{Binding Fill}" Stroke="White" StrokeThickness="2"/>
                <TextBlock Text="{Binding Id}" Foreground="White"
                           HorizontalAlignment="Center" VerticalAlignment="Center"/>
            </Grid>
        </DataTemplate>
        <DataTemplate x:Key="Input">
            <Border Background="{Binding Fill}" BorderBrush="White"
                    BorderThickness="2" CornerRadius="4"/>
        </DataTemplate>
    </Grid.Resources>
    <wl:Links.PortTemplate>
        <StaticResource ResourceKey="Badge"/>
    </wl:Links.PortTemplate>
    <Grid.ColumnDefinitions>
        <ColumnDefinition Width="120"/>
        <ColumnDefinition/>
        <ColumnDefinition Width="120"/>
    </Grid.ColumnDefinitions>
    <Button Content="Studio" wl:Links.Id="studio">
        <wl:Links.Ports>
            <wl:PortCollection>
                <wl:Port Id="A" Radius="13" Fill="#176B78"/>
            </wl:PortCollection>
        </wl:Links.Ports>
    </Button>
    <Button Grid.Column="2" Content="Monitor" wl:Links.Id="monitor">
        <wl:Links.Ports>
            <wl:PortCollection>
                <wl:Port Id="1" Side="Left" Radius="13" Fill="#6450B5"
                         Template="{StaticResource Input}"/>
            </wl:PortCollection>
        </wl:Links.Ports>
    </Button>
</Grid>
```

The view model supplies an `ObservableCollection<Link>`. For example, add
`new Link("studio", "monitor").WithPorts("A", "1")` to connect the two badges.

The template's data context is the `Port`. Bind to properties such as `Id`,
`Fill`, `Side` or `DataType`. If a template binds to `Fill`, set it explicitly
or provide a `TargetNullValue`. Only the built-in marker uses the host stroke
as its fallback. For a fixed symbol, `Port.Symbol` draws a vector directly
without creating a WPF presenter.

A template occupies a square with side length twice the port radius, centered
on the anchor. Keep the content decorative and sized for that slot. WpfLinks
uses the same circular picking area as a standard port, with three extra
device-independent pixels for input. A square badge can extend beyond that
area at its corners. The adorner draws validation rings around the port and
reserves space for arrowheads. High contrast replaces the template with the
system marker so that rejection and selection remain distinguishable.

## Control motion

Set `Links.TransitionDuration` on the host. The default is zero. A duration
from zero through two seconds is valid. In C# the equivalent of the example is

```csharp
Links.SetTransitionDuration(host, TimeSpan.FromMilliseconds(180));
```

- A new visible connection fades in. A removed one fades out. The model
  changes immediately and a removed path leaves picking and SVG export
  before its fade completes.
- Changing the curve between fixed anchors interpolates the Bézier handles.
  The current geometry determines picking, marker placement and captions.
  A second change starts from the displayed curve.
- Moving, scrolling or recycling a control updates the endpoints immediately.
  The preview follows the pointer directly. Switching to a rounded step or
  custom path uses its new geometry directly.
- A replacement with the same unique `Link.Id` keeps the drawing. If it moves
  to a new port, the old drawing fades out as the new one appears. Use
  distinct IDs to disambiguate parallel connections.
- Turning off Windows animation, activating high contrast or setting the
  duration to zero settles any active transition. The host then draws each
  change in one update.

Use short durations for interactive editing. The gallery starts at 360 ms
to make the effect visible. For a dense view, prefer vector ports and leave
transitions off while measuring throughput. A templated port creates a WPF
visual tree for each visible marker. A moving curve also recomputes any
decorations and labels on each frame.

See the [example view](../samples/WpfLinks.Demo/Examples/MotionPage.xaml)
and [offscreen checks](../tests/WpfLinks.Tests/TransitionTests.cs).
