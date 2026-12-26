# Gestures, ports and nested lists

## Choose when dragging starts

The host checks the mouse button and exact modifier mask on mouse down.
If you set an extra key, it must also be held at that point. Releasing
the keys during a drag does not change the button used to finish it.

| Host property | Default | Example |
| --- | --- | --- |
| `Links.Modifiers` | `Shift` | `Ctrl+Shift` or `{x:Static ModifierKeys.None}` |
| `Links.ActivationKey` | `Key.None` | `K` |
| `Links.DragButton` | `Left` | `Middle` or `Right` |

For Ctrl+K and a left drag, set `Links.Modifiers="Ctrl"` and
`Links.ActivationKey="K"`. Set both values to their enum's `None` to
start with the mouse alone. Reserve Escape for cancellation. Choose a
chord that does not compete with application shortcuts. Holding an
ordinary key can type into a focused editor before a drag starts.

A named port reserves only a small area around its marker. Without ports,
the entire marked element starts the gesture. Input over the rest of the
control retains its WPF behavior. The closest marked ancestor of the top
hit owns that input. A nested host has its own IDs.

## Place and style endpoints

Use the [XAML example](../README.md) to create a port collection. A
`Port` has an `Id`, a `Side` (Left, Top, Right or Bottom), an `Offset`
from 0 to 1, a `Radius` in device-independent units and an optional
`Fill` brush. Measure the offset downward on vertical edges and rightward
on horizontal edges, before transforms. The default is halfway along the
right edge. Leave enough space on both sides of the border for a marker.

The endpoint ID and port ID are separate fields on `Link`. Null denotes
automatic attachment. A missing or ambiguous named port hides its link
until the port can be resolved again. Entering the same pair in reverse
does not add a duplicate. Different ports on the same pair of controls
can have independent links. A gesture cannot link an element to itself.

Set `Links.Shape` to `Bezier` or `Straight`. The host also accepts
`Links.Stroke`, `Links.Thickness`, `Links.Curvature` (0 through 1,
default 0.42) and `Links.SelectionStroke`. The optional `Color`,
`Thickness` and `Shape` on a link override the corresponding host
settings. Replace a record to change its style. Replace the selected
reference too if you want to keep the new record selected.

```csharp
connections[0] = connections[0] with
{
    Color = System.Windows.Media.Colors.Teal,
    Thickness = 3,
    Shape = LinkShape.Bezier
};
```

## Collapse groups without losing identity

Use the group header as a separate endpoint. Keep it visible when the
rows disappear. Bind `Links.Parents` on the host to a collection of
child-to-parent relationships. This works even if a collapsed template
removes its children from the visual tree.

```csharp
public ObservableCollection<LinkParent> Parents { get; } =
[
    new("camera", "studio", "summary"),
    new("studio", "capture", "summary"),
    new("preview", "control-room", "summary")
];
```

1. Give each header its own `Links.Id` and a port called `summary`.
   Omit the third argument for automatic attachment to a header edge.
2. Bind `Links.IsExpanded` on the header to the same Boolean that shows
   its children. The host can read the native state directly when the
   endpoint is an Expander or TreeViewItem. An explicit attached value
   takes precedence. With custom headers, the application controls the
   layout and expansion state.
3. Link the original rows. When the studio collapses, a camera link
   ends at the studio header. Collapsing capture moves it to the capture
   header. Opening capture restores the studio header if the studio
   remains closed. Both ends are resolved independently.

The logical collection never changes during collapse. If two ends map
to one header, the internal link is hidden. Multiple links projected
onto the same pair fan out so each remains selectable, including in
straight mode. A cycle or more than one parent for a child hides only
the affected paths. IDs are ordinal and case-sensitive.

Scrolling a row out of view does not collapse it. The library hides a
link if an endpoint center leaves the host or a ScrollContentPresenter,
or if a named port leaves that viewport. A missing child of an expanded
group waits for its visual to return. Recycling requires stable model
IDs and updated bindings on every reused container.

## Inspect, validate and remove

Bind `Links.SelectedLink` to a writable view-model property. Its default
binding mode is two-way. A click near the visible stroke selects the
original record. Where hit areas overlap, the nearest curve wins.
At a crossing, the topmost curve wins a tie. Use a bound list to select
individual links that are too close to distinguish with the mouse.
Clicking an empty gap clears the selection. Controls under a path
keep their input. `Links.HitTest(host, point)` accepts host coordinates.
Set `Links.IsSelectionEnabled="False"` to disable selection by clicking.

Use `Links.DeleteSelected(host)` for a toolbar action. On a focusable
host, clicking a line focuses the host and Delete removes that link.
Escape clears selection. Those keys leave a focused child editor alone.
The [explorer sample](../samples/WpfLinks.Demo/ExplorerWindow.xaml.cs)
shows how to expand both ancestor paths and bring the rows into view.
For virtualized lists, request realization through the list's own API
before scrolling to a specific container.

Bind `Links.ConnectionFilter` to a `Predicate<Link>` to apply a rule
before insertion. The predicate receives the original IDs and port
names on the UI thread. Keep it quick and free of side effects. Returning
false leaves the collection unchanged. Escape, capture loss, window
deactivation, dropping on blank space and unloading also cancel the
gesture. Direct changes to the collection bypass the gesture filter.
Make all changes to links, parents and ports on the host's dispatcher.
