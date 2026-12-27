# Connect virtualized item views

Use `ItemLinkLayout` when a link should survive scrolling, sorting, filtering or
recycling. The adapter tracks IDs in each current WPF view. It reads positions
from visible elements and uses their order to choose a continuation edge for
a recycled row.

## Connect two lists

In the window below, both collections contain objects with an immutable
`Id` and a `Title`. The two sides use distinct IDs such as `take-7` and
`bus-2`. Bind `Routes` to an `ObservableCollection<Link>` on the view model.

```xml
<Grid x:Name="Host" xmlns:wl="clr-namespace:WpfLinks;assembly=WpfLinks"
      wl:Links.Connections="{Binding Routes}" wl:Links.ShowOffscreenLinks="True">
    <Grid.ColumnDefinitions>
        <ColumnDefinition />
        <ColumnDefinition Width="120" />
        <ColumnDefinition />
    </Grid.ColumnDefinitions>
    <ListBox x:Name="Takes" ItemsSource="{Binding Takes}"
             HorizontalContentAlignment="Stretch"
             ScrollViewer.HorizontalScrollBarVisibility="Disabled"
             VirtualizingPanel.VirtualizationMode="Recycling">
        <ListBox.ItemTemplate>
            <DataTemplate>
                <Border wl:Links.Id="{Binding Id}" Margin="0,3,14,3" Padding="6">
                    <wl:Links.Ports>
                        <wl:PortCollection><wl:Port Id="out" Side="Right" /></wl:PortCollection>
                    </wl:Links.Ports>
                    <TextBlock Text="{Binding Title}" TextWrapping="Wrap" />
                </Border>
            </DataTemplate>
        </ListBox.ItemTemplate>
    </ListBox>
    <ListBox x:Name="Buses" Grid.Column="2" ItemsSource="{Binding Buses}"
             HorizontalContentAlignment="Stretch"
             ScrollViewer.HorizontalScrollBarVisibility="Disabled"
             VirtualizingPanel.VirtualizationMode="Recycling">
        <ListBox.ItemTemplate>
            <DataTemplate>
                <Border wl:Links.Id="{Binding Id}" Margin="14,3,0,3" Padding="6">
                    <wl:Links.Ports>
                        <wl:PortCollection><wl:Port Id="in" Side="Left" /></wl:PortCollection>
                    </wl:Links.Ports>
                    <TextBlock Text="{Binding Title}" TextWrapping="Wrap" />
                </Border>
            </DataTemplate>
        </ListBox.ItemTemplate>
    </ListBox>
</Grid>
```

Register each view once after `InitializeComponent()`. The constructor installs
the adapter as `Links.VirtualLayout`. Keep it for the life of the view.

```csharp
layout = new ItemLinkLayout(Host);
layout.Add<Take>(Takes, item => item.Id, Dock.Right, "out");
layout.Add<Bus>(Buses, item => item.Id, Dock.Left, "in");
Closed += (_, _) => layout.Dispose();
```

Pass a link to `layout.Reveal(link)` to request both original rows. Use
`layout.Reveal(link.Source, link.SourcePort)` to scroll only the source.
A return value of `true` means the request was accepted. WPF may realize
the rows later. Query `Links.GetStatus(Host, link)` after layout to check
the result. A single shared viewport receives the target request last.

## Groups and filtering

For nested lists, bind `Links.IsExpanded` on each group header. Supply an
edge for every child in `Links.Parents`, including children of collapsed
groups. The parent port is the connector shown while that group is closed.

```csharp
layout.Add<Take>(Takes, row => row.Id, Dock.Right, "out",
    isCollapsed: id => !byId[id].Expanded,
    expand: id =>
    {
        byId[id].Expanded = true;
        RebuildVisibleTakes();
    },
    additionalPorts: new[] { "summary" });
```

Here `RebuildVisibleTakes()` updates the visible items synchronously.
During navigation the adapter expands each ancestor from the root down.
The callback must accept group IDs and return a consistent state for
the next lookup. For a tree, also pass `children: row => row.Children` in
display order. Bind `TreeViewItem.IsExpanded` to the same expansion state.
Mark the header inside the item template so the port remains on the header
when a branch grows. Supply the entire child sequence, including collapsed
branches, and call `layout.Refresh()` when a nested collection changes.

The adapter observes each registered control's `Items` collection while
loaded. A sort, filter or replacement invalidates the index. Scrolling
through recycled containers preserves it. A duplicate ID in the current
view is ambiguous until the view contains a single match. A filtered row
has no virtual boundary. To support navigation to filtered records, adjust
the application's filter before calling `Reveal`. A failed expansion can
leave already expanded ancestors open.

## View requirements

- Use vertical, single-column ordering with a common left or right edge
  for declared ports. ListBox and ListView prefer the current view index
  and fall back to WPF's `ScrollIntoView`. Use distinct item equality for
  native scrolling, especially in DataGrid.
  The adapter supports variable row heights and uses a visible endpoint
  as the reference for a continuation. A viewport without a visible
  endpoint cannot supply a reliable boundary.
- DataGrid uses row navigation on .NET Framework 4 and later. Put the
  endpoint in a cell that remains horizontally visible. For a particular
  offscreen column, call the grid's two-argument `ScrollIntoView` yourself.
- An ItemsControl needs a scrolling template. A realized item can use
  `BringIntoView`. A virtualizing panel needs index-based navigation.
  On .NET Framework 3.5 and 4.0, use logical scrolling with a
  `VirtualizingStackPanel`.
- For a TreeView, use a stable item model and supply the child sequence.
  Nested collection notifications are the application's responsibility.
  Lazy loading requires completing the load before requesting navigation.
- Use `IVirtualLinkLayout` directly for custom layouts such as wrapped rows,
  horizontally scrolling panels or ports with different facing edges.

## Try it

Run `dotnet run --project samples/WpfLinks.Demo -- --examples adapters`.
The two lists have 50,000 rows each, with three levels of groups and 200
connections. Choose **Route 006**, collapse all folders, reverse the order
and enable **Odd folders**. **Show both ends** restores the needed records,
expands their ancestors and scrolls both views. The gallery check compares
the resulting path endpoints with the original ports and checks that fewer
than 150 containers are realized on each side.

[Example XAML](../samples/WpfLinks.Demo/Examples/AdaptersPage.xaml) ·
[View code](../samples/WpfLinks.Demo/Examples/AdaptersPage.xaml.cs) ·
[Offscreen check](../samples/WpfLinks.Demo/Examples/AdapterChecks.cs)
