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
