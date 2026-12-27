# WpfLinks roadmap

The [backlog](backlog.md) records all 48 proposals in dependency
order. The [task register](tasks.md) maps their implementations to Git
branches. The 1.0 line integrates all eight original stages and adds
[virtual item views](adapters.md), [group selection](identity.md),
[templates and motion](motion.md) and a [runnable starter](quickstart.md).
Features
under `WpfLinks.Experimental` remain opt-in. The application-specific
file format, undo policy, asynchronous service simulation and SVG writer
live in the demo.

| Stage | What to try | Evidence and limits |
| --- | --- | --- |
| 1 · Rendering | Use **Dense 200**, switch bundling and compare pinned scroll runs. | [Work counts and percentiles](profiling.md) |
| 2 · Diagnostics | Open **Stats** and refresh the view snapshot after scrolling. | [Route status](visibility.md) and [package matrix](compatibility.md) |
| 3 · Editing | Change the gesture, connect distant ports, move one end and undo. | [Interaction](interaction.md) and [editing](editing.md) |
| 4 · Data | Round-trip a document, recycle variable rows or sort a cell grid. | [Adapters and stable IDs](data.md) |
| 5 · Navigation | Search both ends, focus a group and use the keyboard port list. | [Keyboard and UI Automation](navigation.md) |
| 6 · Styling | Apply status colors, markers and captions to the same selection. | [Appearance rules](styling.md) |
| 7 · Model operations | Review 100 proposals, deliver a late reply or trace a cycle. | [Model examples](model-examples.md) |
| 8 · Integration | Edit a route, block a corridor, export paths or check a declaration. | [Routing](routing.md) and [integration](integration.md) |

## What changes during a scroll

Projection maps the logical records to their current group endpoints and
lanes. Reusing an item container updates the visual ID map. As long as
the effective group states, records and bundling mode stay unchanged,
the existing projection remains valid. The built-in item adapter checks
newly visible and recently hidden group headers. It polls all tracked
ancestors when the collection view changes or the application calls
`Links.Refresh`. A custom adapter may be polled on any index pass.

A full layout refresh measures realized endpoints. An incident index
yields routes with a visible end. The previous drawing order identifies
routes to retire. The overlay retains a drawing per visible path, a guide,
a separate port layer and at most 64 cleared spare drawings. Moving a
transform normally visits its incident paths. With item views and edge
continuations, a viewport transform refreshes visible paths because a
recycled end has no container to observe. Single selection restyles the
old and new owners. Moving a guide on an unchanged surface leaves
committed paths untouched.

A style-only record replacement can reuse the projection. A flat pair can
also move in place when neither pair shares a lane. Ambiguous instances,
trunks, active transitions, group moves and lane changes use a full rebuild.
Initial indexing and collapse changes can take time proportional to the model. A single visible endpoint
may also have many incident records. See [measurements](profiling.md)
for the workload and [diagnostics](visibility.md) for individual paths.

## Before promoting a release

- Collect the [device matrix](physical-input.md) for mouse capture,
  Escape, Alt+Tab, nested scrolling, changing themes and movement between
  monitors. Recheck a real grid editor, drag scrolling and delayed hover
  expansion. Keep pen and touch experimental until each device passes.
- Verify speech with Narrator, including the two ports on Studio camera,
  a collapsed group and repeated rejections. Compare the actual Windows
  contrast theme with the preview. Keep the device and runtime with the
  results.
- Keep the single-tree boundary. The hosted popup experiment changed
  neighboring window order when a transparent overlay appeared. The
  paired handoff remains a sample pending mixed-monitor testing.
- Recheck [the package and stable client](verification.md) at the exact
  candidate commit. The compatibility matrix describes projects that can
  consume the package. It does not extend runtime servicing.
