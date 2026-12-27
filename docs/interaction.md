# Gestures, ports and nested lists

For two-click connections, dragging a selected end, scrolling at the
edge, hover expansion and command bindings, see [editing connections](editing.md).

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

In the demo, choose **Gesture → Custom…**. Tick any combination of
Ctrl, Alt, Shift and Win, then choose an optional extra key and a mouse
button. The row updates the host immediately. To try right-drag alone,
clear the boxes and choose **None** and **Right**. Switch back to
**Shift + drag** to restore the default. Windows may reserve shortcuts
before they reach the host.

A named port normally reserves only a small area around its marker.
Set `Links.AllowElementDrag="True"` to start or finish on the row as well.
The closest visible port on that row wins unless the pointer hits a port
directly. A press on the body waits for the system drag threshold.
Buttons can still receive a click. A button with `ClickMode="Press"` can
act on mouse down. Editors that capture the mouse keep that capture.
Without ports, the entire marked element starts the gesture immediately.
The closest marked ancestor of the top hit owns that input. A nested host
has its own IDs.

## Place and style endpoints

Use the [XAML example](../README.md) to create a port collection. A
`Port` has an `Id`, a `Side` (Left, Top, Right or Bottom), an `Offset`
from 0 to 1, a `Radius` in device-independent units and an optional
`Fill` brush. Measure the offset downward on vertical edges and rightward
on horizontal edges, before transforms. The default is halfway along the
right edge. Leave enough space on both sides of the border for a marker.

The endpoint ID and port ID are separate fields on `Link`. Null denotes
automatic attachment. A missing or ambiguous named port hides its link
until the port can be resolved again. The default uniqueness policy
rejects the same pair in reverse. Different ports on the same pair of controls
can have independent links. A gesture cannot link an element to itself.

Set `Links.Shape` to `Bezier` for a curve guided by port directions,
`Arc` for one bend, `Wave` for two opposite bends, `RoundedStep` for
horizontal and vertical runs with rounded corners, or `Straight`.
Bends near the host edge have less room to spread. The host also accepts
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

Connect two header IDs directly to link the groups. This adds one model
record and stays on the headers when the groups expand. To share a path
between all links projected onto the same pair of group ports, set
`Links.BundleGroupLinks="True"`. The first record supplies the path
style. Selecting any member raises that path over the others.
`Links.GetBundleMembers(host, link)` returns the records in collection
order. A click selects the first unless the bundle already has a selected
member. Deletion affects only that member. Separate group ports, two
ordinary rows and group-to-row links keep separate paths.

## Scroll and recycle rows

By default a line disappears when a center or named port leaves the host
or a scroll viewport. Set `Links.ShowOffscreenLinks="True"` for a hollow
circle on the boundary when one end scrolls away. If neither endpoint
is visible the line stays hidden. A missing port or a hidden control
does not become a continuation.

Realized elements supply their own bounds. For recycled rows, assign
an `IVirtualLinkLayout` to `Links.VirtualLayout`. Implement `IsCollapsed`
for absent group headers. Return a boundary point in host coordinates
and a port side from `Locate` only for known scrolled IDs and ports.
Call `Links.Refresh(host)` when the model changes without a WPF layout
notification. Give each reused container a current ID binding.
The [fixed-height example](../samples/WpfLinks.Demo/StressColumn.cs)
uses a row index and a pixel scroll offset. A view with variable heights
needs its own way to locate missing rows.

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
