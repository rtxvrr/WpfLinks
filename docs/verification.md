# Verifying 1.0

## Environment

The library ships six assemblies for [22 consumer targets](compatibility.md).
The main WPF test suite and demo use `net10.0-windows`. Package consumers
exercise the other targets in a separate application. The per-target
test has a narrower scope than the regression suite.

The development machine ran Windows 11 Pro 26H1 x64, SDK 10.0.401 and
Microsoft.WindowsDesktop.App 10.0.12. Windows CI uses the isolated SDK
archive on `windows-2025`. For package comparisons, see [Contributing](../CONTRIBUTING.md).

## What the checks exercise

Run the [build commands](../CONTRIBUTING.md). The window tests run on STA
threads. Some cases briefly request actual mouse capture. Use a free
desktop or a Windows runner for the full suite. The following demo check
uses the real application entry point and off-screen windows without
activation or input capture.

```powershell
dotnet run --project samples/WpfLinks.Demo -c Release --no-build -- --check
```

The shorter `--check-quick` pass makes four jumps per template. The
normal check makes 100, changes both the list width and template and
repeats the same 100 jumps. It also reads and writes a uniquely named
temporary test document. Use `--check-input` only on a dedicated test
desktop. This mode edits a grid cell and writes a sample range to the
clipboard. It also checks keyboard focus recovery and routes events from
a WPF test touch device. Windows CI uses this mode and checks native
window boundaries on its dedicated desktop. The XAML command runs
separately on one intentional failure and one clean document.

| Area | Evidence |
| --- | --- |
| Geometry | Rectangle intersection and outward normals under rotation, scaling, skew and reflection, plus Bézier tangents, coincident ends and separated paths. |
| Layout | Real Grid, Canvas, ItemsControl, TreeViewItem, StackPanel and ScrollViewer instances, including a plain UIElement added after load. |
| Input | Exact modifier checks, an activation key, capture loss, Escape, capture reentrancy, connection filtering, hit tests over a text editor, a crossing and 81 links between two collapsed groups. |
| Editing | Exercise disabled and deferred commands, competing edits, direction, capacity, type, repeated pairs and IDs. Compare indexed previews with final validation across 72 cases. Hover 300 times over a visible port among 1,000 rows without running the final validator. |
| Reconnection | Move each handle, including on a reversed bundle member. Verify the untouched record, style, ID, index and selection. Cancel if the original disappears or a port fills up. |
| Drag assistance | Advance the timer in tests. Check the nearest scroll viewer, edge speed, recycled IDs, nested expansion, cancellation, timer cleanup and rollback after a rejected drop. |
| Hierarchy | Independent collapse on both sides, removal and recreation of children, restoration to the same port, nested groups, cycles, duplicate parents and an iterative walk of 50,000 parent records. |
| Lifetime | Two windows, 100 reloads and collection replacements. Verify subscriptions and collection of retired sessions, transforms, publishers and containers. |
| Compatibility | Compare 607 entries in the supported surface across six assemblies and preserve the original 27 signatures. Swap DLLs under a v0.1.0 client and three clients built against the 0.2 development snapshot. |
| Workload | Compare [recycling costs](profiling.md), 5,000 parent additions, 300 preview moves and 10,000 seeded hit tests. |
| Demo | Three windows load. Verify five shapes and group links. Select Feed 1, recycle its row, connect to Output 2500, undo, then compare the original sequence by reference. Separately undo and redo 50 mixed edits. |
| Data and files | Replace and release observed items, rebind a collection and restore a missing port. Round-trip a document and reject malformed input before replacing records. |
| Virtual controls | Align 100 seeded jumps twice in 50,000 variable rows. Filter, sort and freeze DataGrid columns. Check six controls at four layout scales and four visual DPI scales. Parse all 96 measurements and keep missing paths distinct from zero error. |
| Explorer | Bind all five drag buttons, optional keys and modifiers. Test a compact 800 × 480 DIP work area, selection by pointer coordinates and bounded realization after scaling. |
| Navigation | Search both ends and closed groups. Inspect 20 overlapping paths and 30 continuations. Test keyboard editing, UI Automation names, a single rejection notification per attempt and a contrast palette swap. |
| Styling | Compare label placement against a densely sampled reference. Check markers at short turns, both directions, five shapes and two scales. Restyle one record and count one drawing change. |
| Operations | Preview 100 proposals, deliver out-of-order replies, compare stable and anonymous records, trace a cycle and verify issue counts over 5,000 sources. |
| Routing | Try two custom builders and an invalid result. Move walls 24 times, close the corridor and release a stale answer. Count one crossing and 100 selectable branches. Scroll and resize editable waypoints. |
| Export | Parse geometry-only SVG from single-host gallery examples, 200 paths of each built-in shape and a clipped crossing. Compare repeated bytes across cultures. Allow one caption and hide it with its route. |
| Diagnostics | Repair three live declarations, run static checks on separate hosts and dynamic values, and reject malformed XML, DTDs and oversized input. |

## Checks added for 1.0

- [Two lists](../samples/WpfLinks.QuickStart) resolve a visible line, follow an edge
  continuation to row 1,000 and add a connection by named ports.
- [Nested views](adapters.md) collapse three levels on both sides, reverse the
  view, apply a filter, then reveal both original ports. Other fixtures cover
  recycling, duplicate IDs, viewport transforms and explicit group notifications.
- [Multi-selection](identity.md) reloads parallel connections in a different
  order. The tests reject ambiguous IDs and a changed batch before commit.
- Reentrant edits change a record that occurs twice in one projection,
  including the case with two collection listeners. A prior collection's last
  notification cannot clear a selection on a replacement host. An already
  queued frame cannot recreate a detached overlay.
- [Motion](motion.md) uses a controlled clock for in-flight picks, export,
  template changes, cancellation on unload and disabling motion in contrast mode.
- [Shared source](profiling.md) forces every visible path to move and checks the
  number of actual redraws. A randomized comparison checks incremental updates
  against a freshly built projection after each replacement.

Use `dotnet test --solution WpfLinks.slnx -c Release --no-build --filter-not-trait "Category=Capture"`
on a busy desktop. Leave input capture cases and the demo's `--check-input`
to a free desktop or Windows CI.

## Compare scroll loads

The initial seed is 42. Each column contains 100 groups of 25 records.
Six random links pair the first six rows, three per side lead to distant
groups, and the remaining 188 pairs are drawn across the lists without
duplicates. Shuffle increments the seed. Dense mode limits the same
algorithm to the first five groups on each side.

With the initial window size, one local check counted 26 realized
endpoints including headers. Of 200 records, 18 had visible paths and
six had both ends in view. After choosing **Dense 200** the test found
25 group paths. Turning off bundling showed 200 paths for each shape.
The exact number of realized rows depends on layout and cache size.

Open **Stats** and choose **Test scroll**. After ten seconds the lists
return to their starting positions. Choose **Pin this run** and change
only the option you want to compare. Keep the same seed, size, offset,
selection and display scale. Use **Refresh snapshot** separately to
count current paths. The snapshot action is disabled during sampling.

The mean, median, 95th and 99th percentiles describe elapsed time between
distinct WPF rendering callbacks on the UI thread. They include dispatcher
delays. The peak and the number of intervals over 33 ms help expose a
pause that a mean would hide. In one offscreen trial at 93601e9 with
seed 43, Dense 200, Bézier and an 894 × 469 DIP surface at 100% scale,
the bundled and unbundled p95 values were 22.1 and 22.4 ms respectively.
Both runs had five intervals longer than 33 ms. The difference is too
small for a general conclusion. An offscreen run cannot establish when
the display presents a frame.

## Motion measurements

Run the tests with `--output Detailed`. These are observations from
one local Release run. The test data places many endpoints in a small
area so their centers remain visible.

| Visible links | Change per update | Updates | Total | Mean |
| ---: | --- | ---: | ---: | ---: |
| 200 | One destination translates | 300 | 1.93 ms | 0.006 ms |
| 1,000 | Two named destination ports share a transform | 300 | 4.12 ms | 0.014 ms |
| 1,000 | One moving source port feeds every link | 30 | 106.29 ms | 3.543 ms |

Each loop warms up first. The tests change a transform, call the
synchronous refresh method, check the resulting positions and verify
that the host did not receive another arrange pass. Timings include
coordinate calculations and updates to retained drawings. They exclude
frame presentation, compositor latency and physical input. They cannot
predict the frame rate of a particular application.

The overlay batches changes until the next rendering event and removes
the callback after that frame. Moving the pointer updates the guide.
A transform change marks affected IDs and the links incident to them.
A layout change can require measuring all visible endpoints. Changes to
the hierarchy or collection can require a new projection. Reusing a row
alone updates the visual ID map.
Picking a curve checks bounds before testing the actual stroke.

## Manual follow-up

Use the explorer to try a real drag, Escape, blank drops and switching
focus mid-gesture. Check typing, text selection, combo boxes and mouse
wheel input in the audio example. Repeat on displays with different
DPI settings and on the target application's own control templates.

The automated suite exercises WPF methods and routed events. The physical
mouse pass remains [open](physical-input.md). The stress window uses fixed-height
rows. A separate gallery sample covers variable heights. Arbitrary clip
shapes, physical pen and touch input and mixed-monitor behavior remain
unverified. See [the boundary experiment](integration.md) for what the
popup test did establish. The supported drawing surface stays within
one WPF tree.
