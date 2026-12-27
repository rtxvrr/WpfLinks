# WpfLinks roadmap

The [backlog](backlog.md) tracks all 48 proposals in eight stages. The
first stage covers rendering work. The second covers compatibility,
visibility diagnostics and picking. Physical input and mixed DPI remain
[open](physical-input.md). The next editing changes start with optional
commands and validation before adding more ways to start a connection.

## What changes during a scroll

Projection maps the logical records to their current group endpoints and
lanes. Reusing an item container updates the visual ID map. As long as
the effective group states, records and bundling mode stay unchanged,
the existing projection remains valid. An adapter with virtual groups
still needs to answer state queries for tracked ancestors.

A full layout refresh measures realized endpoints. An incident index
yields routes with a visible end. The previous drawing order identifies
routes to retire. The overlay retains a drawing per visible path, a guide,
a separate port layer and at most 64 cleared spare drawings. Moving a
transform only visits its incident paths. Selection restyles at most the
old and new visible owners. Moving a guide on an unchanged surface leaves
committed paths untouched.

Initial indexing, editing the graph and changing collapse states can
still take time proportional to the model. A single visible endpoint
may also have many incident records. See [measurements](profiling.md)
for the workload and [diagnostics](visibility.md) for individual paths.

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
