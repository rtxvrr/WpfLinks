# Change the path between two ports

Select a built-in shape first. Use `WpfLinks.Experimental` when you need
control over the route itself. The examples below assume a loaded
`surface` with a `Links.Connections` collection. All coordinates are
device-independent units in that host.

## Return intermediate points · routes

Choose **Examples → Custom routes**. The first router connects two
outward stubs through a central channel. The second runs above both
ends. Move the endpoint or change clearance, then check the result.

```csharp
using System.Windows;
using WpfLinks.Experimental;

Routing.SetClearance(surface, 12);
Routing.SetBuilder(surface, (link, r) =>
{
    var a = r.Start + r.StartOutward * r.Clearance;
    var b = r.End + r.EndOutward * r.Clearance;
    var x = (a.X + b.X) / 2 + r.Lane;
    return new[] { a, new Point(x, a.Y), new Point(x, b.Y), b };
});
```

The builder receives a record and a `RouteRequest`. Both unit normals
point out of the endpoint controls. `Bounds` gives the available
rectangle and `PixelsPerDip` gives the horizontal scale. A signed
`Lane` lets your router separate parallel links. The library supplies
the first and last points. Committed paths use the builder. Dragging
continues to use the inexpensive built-in preview.

| Builder output | Result |
| --- | --- |
| `null` | `Automatic` uses the selected built-in shape. |
| An empty sequence | `Custom` draws a straight segment. |
| Up to 2,048 finite points in bounds | `Custom` follows the polyline and skips consecutive duplicates. |
| Invalid coordinates, too many points or an ordinary exception | `Rejected` draws the built-in fallback. |

`Routing.GetResult(surface, link)` reports the outcome, including
`Hidden` when there is no visible owner. `Routing.GetRequest` returns the
current request for a visible custom-routed record. Supply the original
instance. When external routing data changes, call
`Routing.Invalidate(surface, link)` to recompute just that path. Omit
the link to invalidate all visible paths. Set the builder to null to
restore the standard routing policy.

The callback and enumeration run on the UI thread. Keep both bounded
and free of model edits. Validation catches bad output. It cannot
interrupt a blocking callback or detect a route through an obstacle.

## Route around rectangles · maze

The [maze example](../samples/WpfLinks.Demo/Examples/MazePage.xaml.cs)
copies the request and wall rectangles on the UI thread. A worker calls
`ObstacleRouter.Find(request, walls, TimeSpan.FromMilliseconds(50), cancelled)`.
The builder reads an accepted result from the cache. It never waits for a
worker. Replace an answer only if the revision, request and rectangles
still match. Recheck on DPI, visibility and layout changes.

- `Found` provides intermediate points for an orthogonal path. The
  rectangle edges include the requested clearance and another half DIP.
  Allow room for the stroke and markers in your chosen clearance.
- `Blocked` means the grid search could not connect both ends.
  `TimedOut` and `Cancelled` are independent outcomes. The budget is
  cooperative and excludes dispatch and queue delays.
- `Invalid` covers invalid geometry or more than 64 input rectangles.
  Supply a local set of obstacles relevant to that connection.

The example shows the automatic route dashed while waiting or after
failure. A dashed fallback can cross a wall. If crossing any wall is
unacceptable, keep the proposed record outside the committed collection
until a current search succeeds.

Try **Rapid moves**, **Close corridor** and **Zero budget**. To reproduce
a late reply, open the corridor, choose **Hold reply**, close it, then
choose **Release reply**. The new blocked state should survive the old
successful result.

## Make a crossing readable · bridge

`Crossings.SetIsEnabled(surface, true)` requests a gap in each line
passing under the selected path. Geometry changes cancel pending work
and clear the clips. After 120 ms of stability, the dispatcher checks
intersecting bounds among visible paths and subdivides the work into
short batches. It leaves space around endpoints and existing captions.
Coincident segments and shared endpoints do not create a crossing.

Read `Crossings.GetCount(surface)` after the calculation settles.
The clips are visual only. Selecting a path beside a gap and using
`Links.InspectAt` on overlapping paths still work.

## Share a source segment · branches

`Branches.SetLength(surface, 135)` enables sharing on named source
ports that feed distinct destinations. Set zero to disable it. The
junction must fit inside the host, with at least eight units left in
the outgoing direction before the destination. A clipped continuation
uses its own path. The visible count covers distinct destination ports.

`Branches.GetTrunk(surface, link)` returns the common segment.
`Links.GetPath(surface, link)` returns the individual branch, starting at
the junction. Use `Branches.GetCountLabel` to locate the count and
`Links.InspectCommand` to offer all recipients there. Selection highlights
both segments. A focus filter dims the trunk only when it dims every
visible branch. The example changes one selection among 100 inputs and
keeps all 100 records.

## Keep editable bends · points

Store waypoints in the application, keyed by stable connection ID.
`Waypoint.At(request, position, WaypointOrigin.Host)` keeps a fixed
host position. `Source` and `Target` keep an offset from the matching
attachment. `Waypoint.Nearest` chooses an end once. Moving the other
endpoint past it does not switch the origin.

```csharp
Routing.SetBuilder(surface, (link, r) =>
    link.Id != null && bends.TryGetValue(link.Id, out var points) && points.Count > 0
        ? points.Select(p => p.Resolve(r)) : null);
```

Here `bends` is a `Dictionary<string, List<Waypoint>>`. After each edit
invalidate the affected link. Drag a grip, use the arrows, scroll the
source, narrow the view and undo a move. **Automatic** clears the list.
The last removal must return null to restore the previous curve.

See [styles](styling.md) for marker clearance and [export](integration.md)
for the difference between a centerline and the displayed stroke.
