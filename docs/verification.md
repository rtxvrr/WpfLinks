# Verifying 0.1.0

## Environment

The library targets `net10.0-windows` with `UseWPF`. This is the lowest
currently supported .NET LTS baseline for a new WPF library in December
2026. Microsoft lists support through November 14, 2028. .NET 8 and 9
reached end of support on November 10, 2026. A second library build for
.NET 11 would expose the same API. The project makes no test claim for
that runtime or for .NET Framework.

Local checks used Windows 11 Pro 26H1 x64 (build 28000.3501), SDK
10.0.401 and Microsoft.WindowsDesktop.App 10.0.12. The GitHub workflow
uses `windows-2025` and the same pinned SDK. Check Windows edition and
servicing requirements against Microsoft's [support policy](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core)
and [Windows matrix](https://learn.microsoft.com/en-us/dotnet/core/install/windows).
Keep the runtime on deployed machines serviced independently of the SDK pin.

## What the checks exercise

Run the [build commands](../CONTRIBUTING.md) first. The tests use STA
threads and off-screen WPF windows. Three cases briefly request actual
mouse capture within their test windows. Run the full suite on a free
desktop or a Windows runner. The demo check does not capture input.

```powershell
dotnet run --project samples/WpfLinks.Demo -c Release --no-build -- --check
```

The check starts the demo through its application entry point. It loads
the real XAML without activating the window and checks the initial
drawings, modifier binding, microphone translation, Undo, Reset and
scrolling. A failure returns a nonzero exit code.

| Area | Evidence |
| --- | --- |
| Geometry | Rectangle intersection under scale, rotation, skew and reflection, plus nonfinite and degenerate inputs. |
| Layout | Real Grid, Canvas, StackPanel, ScrollViewer, plain UIElement and templated controls. Moving or resizing one endpoint changes the affected lines. |
| Input | Hit tests respect the frontmost control. Gesture tests call the capture and completion methods, route Escape and simulate capture loss and disposal. |
| Lifetime | Collection replacement, missing or duplicate IDs, removal, reload, detachment and a weak-reference check while the collection stays alive. |

## Cost of moving one endpoint

Run `dotnet test --solution WpfLinks.slnx -c Release --no-build --output Detailed`
and look for `MovingOneEndpointDoesNotArrangeTheHost`. One local run
took **138.29 ms for 300 synchronous updates** (about 0.46 ms each) after
30 warmups. The test moves one endpoint among 200 links sharing the
same source. It checks that the other 199 drawing bounds stay fixed and
that the host receives no additional arrange passes during the loop.

This measures coordinate calculation and updating retained WPF drawings
on the UI thread. It excludes presentation, compositor latency and human
input. It gives no frame-rate guarantee. The library coalesces changes
until the next rendering event and removes its callback after that
frame. A pointer-only update draws the preview. Moving a transform
recalculates link coordinates and reuses unchanged drawings. Layout
can require a new visual tree scan, particularly for plain UIElement
endpoints or unresolved IDs.

## Manual follow-up

Use the demo to try a real Shift-drag, Escape during a drag, dropping
on blank space and changing focus mid-drag. Confirm that normal typing,
selection, combo box interaction and mouse-wheel scrolling still work.
This physical input pass remains open. Automated checks do not cover
hardware input, crossing monitors with different DPI settings, arbitrary
clip geometries, virtualized recycling, popups, separate HWNDs, touch
or stylus input.
