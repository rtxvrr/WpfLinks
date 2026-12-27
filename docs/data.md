# Bind application records and virtual rows

Open **Examples** from the load test, or pass `--examples data`,
`--examples rows`, `--examples grid` or `--examples input` to the demo.

## Connect a record collection

Use an `ObservableCollection<Link>` directly for a simple diagram. When
your application already owns records, project them through a
`LinkSource<T>`. The example assumes an immutable assignment with
`Key`, `Feed`, `Bus` and `Notes` properties.

```csharp
var routes = new LinkSource<Assignment>(
    assignments,
    row => new Link(row.Feed, row.Bus).WithId(row.Key).WithPorts("out", "in"),
    (link, old) => new Assignment(link.Id!, link.Source, link.Target, old?.Notes));
Links.SetNewLinkId(host, () => Guid.NewGuid().ToString("N"));
Links.SetConnections(host, routes);
```

The example requires an output named `out` and an input named `in`.
Use [port rules](editing.md) to constrain the gesture. If the application
has more ports, include their names in the record and both conversions.

The selector runs on collection changes and on
`INotifyPropertyChanged` notifications. Return a valid link for each
record. A writer must return a fresh record that projects back to the
proposed link. Avoid side effects in either delegate. Without the writer
the projection rejects direct edits. In that case bind commands to own
edits in the application. Do not write to both collections for one edit.

Call `routes.ReplaceSource(newAssignments)` to switch datasets with a
single reset. Detach the host and dispose the adapter when the owning
view model retires. Use the same dispatcher for source changes and the
view. The adapter does not sort records when a view changes its sort.

## Save logical data

[PatchFile](../samples/WpfLinks.Demo/Examples/PatchFile.cs) defines the
demo's version 1 document. Save JSON writes a file chosen by the user.
The writer checks a staged document before replacing an older file.
Each record stores the link ID, two endpoint IDs, both port names and
a style key. No coordinates, view objects or serialized brushes appear
in the file.

Try **Load legacy IDs**. An explicit migration maps `legacy-monitor`
to `screen`. Unknown endpoints remain in the collection and the status
line counts them. Remove the Preview input and restore it to see the
same instance resume drawing. Unsupported versions, repeated link IDs,
unknown style keys and invalid fields leave the active data intact.
The demo caps input at 4 MiB and 10,000 routes.

## Recycle rows

[VariableLayout](../samples/WpfLinks.Demo/Examples/VariableLayout.cs)
maintains a `RowHeightIndex` in display order. A measured height updates
a binary indexed tree. `Offset(i)` sums the heights before row i and
`Find(y)` finds a row at an offset. Unseen rows start with an estimate.
The first visible container supplies the current origin. Rebuild the
index when the order or wrapping width changes. A template replacement
can change the scroll owner, so release the old event subscription.

Use the control's own `ScrollIntoView` for navigation. The estimate
picks the boundary for a missing container. Realized ports always use
the current WPF transform. `Links.GetPath(host, link)` returns a frozen
centerline in host coordinates or null for a hidden path.

## Keep a grid editable

[GridPage](../samples/WpfLinks.Demo/Examples/GridPage.xaml) puts each
port inside a template column. IDs combine a stable row key with a
field name. The display index can change without altering a link. The
grid keeps its editing and selection gestures outside the port.
Filtering cancels a draft whose source disappears. **Show both cells**
restores a filtered source and scrolls both grids to the selected pair.
See the [physical input matrix](physical-input.md) for hardware checks.
