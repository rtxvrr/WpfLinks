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
