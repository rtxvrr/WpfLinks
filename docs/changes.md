# Changes in 1.0

This release brings the development work from the 0.2 branch into one package.
The [task register](tasks.md) identifies every change. The two-list starter and
the main demo run on .NET 10 for Windows. The library targets a
[wider range of WPF applications](compatibility.md).

## Upgrading an existing view

Keep the existing `Links.Connections` binding and endpoint IDs. A Shift-drag
still starts a connection. With no ports declared the endpoints follow the
edges of the controls. Clicks in the gap can now select a path. Set
`Links.IsSelectionEnabled="False"` on the host if the application owns those
clicks. To enable Delete with a selected connection, make the host focusable.

- Add a [stable connection ID](identity.md) before reloading application
  records. Keep endpoint IDs unique within the host. A repeated pair needs
  `Links.Uniqueness="Parallel"`. Distinct IDs let selection survive a reload.
- Bind `Links.Parents` for collapsed rows. Register an [item view](adapters.md)
  when a connection must stay visible after its far container is recycled.
  Choose whether to pin continuations and whether to bundle group pairs.
- Assign [edit commands](editing.md) to validate writes and record undo
  history in the application. Ctrl-click selection is opt-in. Deleting several
  selected records needs a batch command that accepts the complete transaction.
- Set a [port template and transition duration](motion.md) to customize
  the overlay. Motion is off by default. Windows animation preferences and
  high contrast take precedence. Existing controls remain responsible for
  focus, editing and ordinary clicks.
- Use [keyboard choices and inspection](navigation.md) to make routes
  accessible without locating a narrow stroke. A view can expose a list
  with both endpoint names and commands to reach the original rows.

## What to check in your application

1. Load a form containing a text editor. Edit text, cancel a drag with
   Escape, create a link and delete it from a gap.
2. Select the second of two parallel records. Replace the collection in
   reverse order, then retarget the selected record. Check its ID and undo.
3. Scroll both views, collapse a parent, filter a child, then show both
   original ports. Ensure your filtering policy still applies.
4. Measure the [actual workload](profiling.md) using your templates and
   visible path count. The model size alone does not predict refresh time.

## Compatibility and release evidence

The supported [1.x contract](contract.md) is checked against all six builds.
The fixtures include the previous stable .NET 10 client and three applications
compiled against the last development snapshot. The examples in the README,
the package and the [quick start](quickstart.md) are compiled against a
separate local feed and checked for a visible path.

The gallery includes experiments for routing, touch, stylus input and
cross-window handoff. A continuous desktop overlay is outside the supported
surface. The [verification record](verification.md) distinguishes offscreen
tests and dedicated Windows CI from the [physical device matrix](physical-input.md).
A successful automated run does not certify monitor changes, Narrator speech
or a particular touch or pen device.
