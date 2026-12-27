# Style a connection

In the explorer open **Style**. Turn on **Color by status**, pick a
connection and set its state to Conflict. Clear the selection to see the
new color. Each port can have its own filled geometry. The sample
changes the shared `PortIcon` resource to update the visible ports.

```xml
<wl:LinkAppearance x:Key="Pending" Stroke="#985B06" Thickness="2.5"
                   StartMarker="Ring" EndMarker="Arrow" Dashed="True"
                   Label="Awaiting review" LabelOnlyWhenSelected="True" />
```

Return the resource from a resolver on the host. This example keeps the
status in an application dictionary keyed by connection ID.

```csharp
Links.SetStyleResolver(surface, link =>
    link.Id is string id && statuses.TryGetValue(id, out var key)
        ? surface.TryFindResource(key) as LinkAppearance
        : null);

statuses[changed.Id!] = "Pending";
Links.InvalidateStyle(surface, changed);
```

Use the actual collection instance for `changed`. A bundle uses the
first record's style. The resolver runs on the UI thread, so keep it
free of I/O and collection edits. Results are cached with visible drawings.
Changing a shared resource calls for `Links.InvalidateStyle(surface)`.
Passing a single record refreshes just its visible owner. The regression
test changes a pending route to confirmed and checks for one rule lookup,
one drawing change and zero endpoint and hierarchy passes.

A missing override leaves the stored shape, width and color in effect.
Unset values on the record inherit host defaults. Selection and preview
temporarily replace the brush and widen the path. High contrast takes
precedence over colors and uses a patterned selection.

## Port and line symbols

```xml
<wl:Port Id="Signal" Side="Right" Offset="0.4" Radius="6"
         Symbol="M 0,6 L 6,0 12,6 6,12 Z" />
```

The symbol fits a square centered on the port. The hit radius does not
change. The contrast palette reserves shapes for availability and
validation states.

`StartMarker` and `EndMarker` accept None, Arrow, Ring, Dot and Diamond.
The renderer aligns them to the path, reserves the port radius and a
two-unit gap, and trims the stroke to the inside of each symbol. Short
lines reduce the requested `MarkerSize`. If even a four-unit symbol would
overlap a port, the symbols disappear. A clipped end keeps its continuation
circle. On a custom polyline each symbol fits inside the straight run
up to the first bend. A short exit can suppress the symbol at one end
while leaving the other intact. `Links.GetPath` still reports the full centerline from port to port.

## Captions

`LabelPosition` is a fraction of the full length. Zero is the source
and one is the destination. `LabelOffset` moves the caption in host
coordinates. `LabelMaxWidth` limits the single line before padding.
The caption uses an ellipsis and never takes input. `Links.GetLabel`
returns the displayed text and bounds, including the offset.
`LabelOnlyWhenSelected` also shows the caption during inspection.

The path-length table is shared by the symbols and caption and survives
a color or selection change. No table is allocated on an ordinary path
without decorations. The renderer does not attempt to untangle a dense
set of overlapping labels. Use selected-only mode for crowded views.
