# Profiling recycled rows

Use a Release build of the solution. Run the same command on both commits
from the repository root in PowerShell.

```powershell
$env:WPFLINKS_PROFILE = '1'
dotnet test --solution WpfLinks.slnx -c Release --no-build --filter-method '*ProfilesRecycledRows' --output Detailed
Remove-Item Env:WPFLINKS_PROFILE
```

The test holds 40 pairs of live controls in a 320 × 240 DIP window.
Every iteration reassigns the IDs on the same 80 elements. Both runs
draw the same pages from the first 10,000 rows with seed 173. The larger
model has 90,000 additional links with neither end on screen. The last
record stays selected to catch a full scan for the highlighted line.

After five warm-ups, compare 200 samples using nearest-rank percentiles.
The shorter run without the variable checks correctness only. Report the
commit, CPU, runtime, measured client size, DPI and route count together
with the results. Only compare matching conditions.

- Index measures scanning the current WPF tree.
- Projection resolves logical IDs, groups and lanes.
- Drawing includes endpoint measurement, geometry and updating visuals.
- Refresh measures the synchronous call after rebinding. Hit measures one
  public hit test on the first visible line.
- Allocated counts managed bytes on the calling thread during refresh and
  hit testing. The counter object and the report are outside that interval.

The timings exclude initial attachment, the ID changes themselves, a real
list's layout and GPU composition. Use the load-test window to investigate
scrolling separately. A visible port with thousands of incident links is a
different workload. Keep wall-clock budgets out of CI on shared runners.

## Measured example

The same Windows x64 machine ran both Release builds with .NET 10.0.12
on a Ryzen 7 7800X3D. Client size was 306 × 226 DIP at 96 DPI, with 40
visible paths and 200 measured rebindings per case. Values are from a
single local run per revision. Small timing differences can be noise.

| Revision | Links | Route visits per step | Graph rebuilds in 200 steps | Refresh p50 / p95 / p99 in ms | Median bytes |
| --- | ---: | ---: | ---: | --- | ---: |
| 9f03ed3 | 10,000 | 10,000 | 200 | 4.379 / 5.823 / 11.587 | 1,507,808 |
| 9f03ed3 | 100,000 | 100,000 | 200 | 73.683 / 94.467 / 101.785 | 14,467,808 |
| d0b35bb | 10,000 | 40 | 0 | 0.439 / 0.595 / 0.613 | 72,416 |
| d0b35bb | 100,000 | 40 | 0 | 0.333 / 0.533 / 0.663 | 72,416 |

With 100,000 links the median projection time fell from 45.572 ms to
zero. The retained visual count went from 100,002 to 42, including the
guide and the port layer. The model and its incident index still hold
all 100,000 records. These measurements do not describe the cost of
100,000 simultaneously visible strokes.

## Reusing an unchanged path

A second pair of runs used the same fixture after the editing work.
The renderer now shares a frozen default pen. During one refresh it can
transfer a plain drawing to a re-bound row at the same position. An
unused spare is cleared before the refresh returns. A changed endpoint,
style or route still draws again.

| Revision | Links | Refresh p50 / p95 / p99 in ms | Median bytes |
| --- | ---: | --- | ---: |
| 78f9815 | 10,000 | 0.4390 / 0.5218 / 0.6968 | 72,416 |
| 8604124 | 10,000 | 0.2221 / 0.2471 / 0.2817 | 26,336 |
| 78f9815 | 100,000 | 0.3135 / 0.3692 / 0.5700 | 72,416 |
| 8604124 | 100,000 | 0.1984 / 0.2443 / 0.3027 | 26,336 |

All four cases kept 42 visuals, visited 40 routes per step and performed
zero graph rebuilds. At 8604124 each size needed only 40 drawing updates
over 200 steps. The test verifies the picked record on every step, even
when the geometry is reused. Allocations fell by 46,080 bytes per step.
The two graph sizes use the same visible workload. Differences in their
timings do not imply that adding records improves performance.

## Picking a curve

At 99aea8a the bounds check rejected 68–70% of candidates in four
fixtures with 31–32 visible paths. The selected records matched an
exhaustive stroke search at all 10,000 seeded points, including after
selection, a transform and deletion. The test also checks an exact tie.

An independent experiment with 1,000 crossing curves and 32 DIP horizontal
bands measured only the cost of filtering bounding boxes. The scan took
2.65 µs per point and the band lookup 0.92 µs. Rebuilding the bands took
19.27 µs. That would need about 12 lookups per rebuild to break even in
this fixture before exact stroke checks. The current click-driven path
keeps the active list and avoids a second index on every geometry change.

## Move a shared endpoint

Open **Examples → Shared source**. Load the graph and choose **Start motion**.
The host moves a single source with a render transform. Every visible path
has to follow that source. The panel times the transform and the synchronous
`Links.Synchronize` call over 120 rendering callbacks. Pause and choose
**Recolor one** to change one record at a fixed collection position.

The automated fixture uses 100,000 records, 200 or 1,000 distinct visible
destinations and one source. The remaining records have no live endpoints.
It verifies a redraw of each active line on each step. For a longer run use
the following commands in PowerShell from the root of a Release build.

```powershell
$env:WPFLINKS_PROFILE = '1'
$env:WPFLINKS_SOAK = '1800'
dotnet test --solution WpfLinks.slnx -c Release --no-build --filter-method '*MeasuresSharedEndpointMotion' --output Detailed
Remove-Item Env:WPFLINKS_PROFILE, Env:WPFLINKS_SOAK
```

With profiling enabled each case has 12 warm-ups and 300 timed samples.
The duration in seconds applies only to the 1,000-path case, after timing.
The sustained pass drains the dispatcher after each step, waits 25 ms and
samples managed memory after collection each minute. It checks retained
drawing count separately. The pause, dispatcher and garbage collection
are outside the timing samples.

On the same Windows x64 development machine, the library at `ca2f20a`
gave the following results with .NET 10.0.12. The window was offscreen.
The longer stress pass was running in a separate process during these
measurements. Timings are descriptive, with no fixed threshold in CI.

| Action | Paths | p50 ms | p95 ms | p99 ms | Median allocated bytes |
| --- | ---: | ---: | ---: | ---: | ---: |
| Rebind 40 rows, unchanged geometry | 40 | 0.207 | 0.282 | 0.318 | 26,336 |
| Translate one shared source | 200 | 0.927 | 1.148 | 1.481 | 191,208 |
| Translate one shared source | 1,000 | 1.417 | 5.195 | 8.898 | 888,808 |

The first row uses the recycling protocol above with 100,000 links. The
other two include setting the transform and redrawing every active path.
All three exclude GPU presentation and the layout cost of a consumer's
item templates. Compare with the application's own frame intervals under
the same scroll, DPI, styling and selection workload.

## Replace one record

For a changed style, the renderer can retain the collection position,
incident lists and all other path drawings. For a different endpoint,
the fast path requires a flat, unambiguous pair with no other parallel
lanes. A changed group, multiple occurrences of the same instance or an
active transition can need a full projection. A selected record that
is replaced may require an ID lookup across the model.

`LinkSource<T>` indexes observed instances on the first property notification
after a structural edit. A second notification for the same object visits
only its positions in the source. Keep projection callbacks inexpensive.
Use a single reset for a bulk reload and synchronize only after the batch.
