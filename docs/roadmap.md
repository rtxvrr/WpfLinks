# What to try next

These proposals have no assigned version. Reserve a number in the
[task register](tasks.md) when work begins. Keep core changes small enough
to use with an existing view, its own layout and its own data model.

## Make the visible workload measurable

The load test has 5,000 rows but only 200 links. Increasing row count
alone misses several costs. Use the same seed, window, scroll offsets,
theme and DPI for each comparison. Record the runtime and CPU alongside
p50, p95, p99 and allocations. Keep the optional counters disabled outside
tests or a diagnostic session.

| Question | Current behavior | Experiment and acceptance check |
| --- | --- | --- |
| What if data arrives incrementally? | Each notification on the attached parent collection calls `LinkHierarchy.Reset`. Appending 5,000 edges individually visits 12,502,500 entries in the input loops alone. | Invalidate the snapshot, rebuild on the next read or frame. Test one rebuild for an uninterrupted batch, including a hit test before rendering. |
| What if most links have two hidden ends? | `LinkAdorner.RefreshLines` visits every model index on a layout refresh. | Reuse the incident index for endpoints entering and leaving the viewport. Compare 10,000 and 100,000 links with the same 40 relevant paths and count visits. |
| What if groups contain thousands of links? | Each link keeps its own drawing even when many project onto one path. | Assign drawings to visible paths, bound the spare pool and test that 60 paths need 60 active drawings plus the guide. Check selection and z-order after recycling. |
| How costly is picking a curve? | Picking tests bounds, then the stroke and distance for overlapping hits. | Count candidates first. If warranted, compare a spatial index to the linear reference at 10,000 points, including crossings and selected links. Include the cost of maintaining the index. |

Two sets of tests matter. Hold the visible workload constant as the model
grows. Then hold the model constant and expose increasingly dense paths.
Measure both before choosing a larger cache or a new data structure.

## Connect distant rows without holding a button

Allow a user to mark a port, search or scroll, and confirm the other end.
Store the endpoint ID, port ID and host identity. A recycled container
must never substitute its current row for the original source. Resolve
both logical records again on confirmation. Cancel on Escape, source
removal, host disposal or dataset replacement.

Use the same flow for keyboard commands and a list accessible to screen
readers. Announce both port names and a rejection reason once. Check
with a text editor focused, high contrast enabled, and a collapsed row
whose container no longer exists.

## Edit and explain a connection

- Reconnect one end by keeping the old record until the new target
  passes validation. Replace exactly one item, retain its style and
  reselect it. Test capture loss and concurrent deletion of the original.
- Offer optional create, reconnect and delete commands. Let a view model
  own mutation when it handles a command. Test for double insertion,
  undo, redo and a synchronous collection reset during execution.
- Let a host ask why a specific link is invisible. Distinguish invalid
  IDs, ambiguous ports, cycles, group projection, clipping, recycling
  and a missing adorner layer. A diagnostic result must not retain
  controls or subscribe to application events.
- At a continuation marker, list all destinations sharing that boundary
  point. Scroll only the far column on selection. Preserve the near
  column's offset and avoid materializing the full dataset.
- Highlight neighbors of one row and distinguish direct group links from
  child paths. A temporary focus filter must not change the collection.

## Establish evidence before adding more API

Try a variable-height DataGrid with sorting, grouping, filtering, frozen
columns and an active cell editor. Compare measured and projected port
positions after recycling and a template change. Repeat with RTL, mixed
DPI and multiple monitors. Instrument 100 unload and reload cycles using
weak references to old hosts, containers, collections and transforms.

For routing experiments, start with an optional list of rectangles to
avoid. Compare bounded routing time and fallback behavior with the
current preview. Keep drawing and hit testing on the same path. Test a
shared trunk, labels and arrowheads first in a sample. Cross-window
links need separate investigation of focus, input and DPI. Keep them
outside the single-tree contract until those checks pass.
