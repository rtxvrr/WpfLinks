# Why is a link missing?

In the demo, choose a connection and open **Stats**. The snapshot
counts records by status and shows a hint for the selected item. Use
**Refresh snapshot** after scrolling or selecting another entry. The
count of drawn paths includes continuations. A bundled member shares its
owner's drawing, so 200 records can produce just 25 paths.

Pass the same record instance that the view model put into the host
collection. A newly constructed, equal record has no position in that
collection. Run the query on the host's UI thread after layout.

```csharp
var status = Links.GetStatus(surface, route);
if (status == LinkStatus.Bundled)
{
    var members = Links.GetBundleMembers(surface, route);
    // Allow selection of each member even when only one curve is visible.
}
```

The query applies pending updates and returns a value without retaining
controls. It does not call `UpdateLayout`. After changing a virtual group's
state outside WPF, call `Links.Refresh(surface)` before querying. To apply
a burst of collection changes immediately, call `Links.Synchronize(surface)`
once. Reads such as hit testing already do this for you.

| Result | What to check |
| --- | --- |
| Visible, Continuation | A path exists. A continuation has one end on a viewport boundary. |
| Bundled | Another record draws the shared path. Its status tells you whether a continuation is visible. |
| InactiveHost, MissingAdornerLayer | Check the collection, the loaded event and the host's nearest adorner layer. |
| NotInCollection | Check record identity after replacement or deletion. |
| InvalidEndpoint, InvalidParent, ParentCycle | Check for blank IDs, conflicting parent records and loops. |
| SameEndpoint | Both ends resolve to one ID. Expand a common parent to reveal the children. |
| DuplicateId, DuplicatePort, MissingPort | Inspect the live template. Port names are local to the resolved control. |
| Unrealized | Neither a live container nor a virtual boundary is available. The adapter may not know this ID or port. |
| Hidden, Offscreen | Inspect visibility, size and scroll offsets. Continuations require one visible end. |
| Overlap | The controls overlap or the two attachment points coincide. |

When several issues coexist, the query reports one at a time. Fix the
reported problem and query again. An adapter returning no location cannot
distinguish a deleted row from a row it has never seen.
