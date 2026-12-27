# Select and edit existing links

Open **Link selection** in the gallery, or start the demo with
`--examples selection`. The two links from Camera to Mixer share their
endpoints. Their IDs, L-01 and L-02, identify separate records.

1. Select L-02 and L-03 in the list or Ctrl-click their paths.
2. Choose **Reload copies**. The example creates new instances in reverse
   order. Both selected rows and their paths stay selected.
3. Choose **Send to reserve**. L-02 and L-03 move to Reserve. L-01 still
   ends at Mixer.
4. Choose **Delete**, then **Undo** twice. The example restores the original
   records, order and selection.

## Give each record a stable ID

Use a key from the application model. Compare IDs using ordinal,
case-sensitive equality. Assign a distinct, nonblank key to every record
that must survive a reload. A connection ID is independent of the IDs
of its endpoints and ports.

```csharp
var connections = new ObservableCollection<Link>
{
    new Link("Camera", "Mixer").WithId("L-01"),
    new Link("Camera", "Mixer").WithId("L-02")
};
Links.SetConnections(host, connections);
Links.SetUniqueness(host, LinkUniqueness.Parallel);
Links.SetNewLinkId(host, () => Guid.NewGuid().ToString("N"));
Links.SelectLinks(host, new[] { connections[1] });
```

When a loaded host receives a replacement, a reset or a new collection,
it keeps each selected instance that still exists. For a missing instance,
it looks for one record with the same nonblank ID. A missing or ambiguous
match drops that selection. Removing an item clears its selection even
when another record has the same ID. Removing and then adding a record
are separate notifications. Use one replacement or a reset for a reload.

A `LinkSource<T>` can project a persistent key with `WithId(row.Key)`.
For example, `ReplaceSource` raises one reset. Within an unchanged source,
property notifications use an index of the observed record instances.
The first notification after a structural change rebuilds the index.
Repeated occurrences of a record share one subscription and each occurrence
receives its own projected link. Give such records separate keys if you
need to restore each occurrence independently.

## Select paths and inspect a chain

```xml
<Grid wl:Links.Connections="{Binding Connections}"
      wl:Links.SelectedLink="{Binding Current}"
      wl:Links.IsMultiSelectionEnabled="True"
      wl:Links.HighlightChain="True"
      wl:Links.BatchEditCommand="{Binding ApplyGroup}"
      Focusable="True">
    <!-- Existing controls and their ports -->
</Grid>
```

A plain click selects one path. With multiple selection enabled, Ctrl-click
toggles a path. Ctrl-click in an empty gap leaves the selection alone.
Controls and ports keep their own input behavior. Use `Links.SelectLinks`
to select a sequence of distinct instances from the current collection.
An empty sequence clears the selection. `Links.GetSelectedLinks` returns
a read-only snapshot in selection order. The last item is the primary
`SelectedLink` used for reconnect handles. Assigning a different primary
directly replaces the selection with that item.

Subscribe with `Links.AddSelectionChangedHandler` to update a separate list.
Read a fresh snapshot in the handler and guard against recursive changes
when synchronizing a list's selected rows. Remove the handler with
`Links.RemoveSelectionChangedHandler` when the listener is detached.

`HighlightChain` dims paths outside the connected components of the
selection. It follows both directions through shared logical endpoint IDs.
The traversal includes hidden records and stops at cycles. A collapsed
group can represent several unrelated records. A shared path stays bright
when any member is in the chain. For a directed, depth-limited walk use
[LinkTrace](navigation.md) instead. With no selection, the normal
`FocusFilter` applies.

## Commit one group edit

Configure `BatchEditCommand` to own the transaction, including undo.
A single deletion uses the existing delete command. Deleting multiple
selected links requires the batch command. A missing or disabled batch
command rejects the operation before any write.

```csharp
LinkValidation result = Links.EditSelected(host, link =>
    link.Target == "Reserve" ? link : link with { Target = "Reserve" });
```

The transform receives each selected record in collection order. Return
the original instance to skip it, a replacement with the same ID to
change it, or null to delete it. Keep the transform and validators free
of side effects. Port rules, uniqueness, the connection filter and the
edit validator run before the command. A group can swap occupied ports
because validation releases all changed slots before reserving new ones.
It cannot evict an unrelated record.

The command receives a `LinkGroupEdit`. Its `Before` and `After` snapshots
preserve collection order. Each entry in `Edits` uses its original index
in `Before`. Check `Matches` before applying a deferred transaction.
For an application that owns the connection collection, one commit can
replace its bound property and notify the view.

```csharp
void ApplyGroup(LinkGroupEdit edit)
{
    if (!edit.Matches(Connections))
        return;

    undo.Push(Connections);
    Connections = new ObservableCollection<Link>(edit.After);
    OnPropertyChanged(nameof(Connections));
}
```

If the application owns domain records, apply the transaction to those
records and publish the resulting projection. An accepted command can
defer the write. The application decides when to persist it and whether
to restore the previous selection on undo.

See the [gallery implementation](../samples/WpfLinks.Demo/Examples/SelectionPage.xaml.cs)
and [group tests](../tests/WpfLinks.Tests/GroupSelectionTests.cs).
