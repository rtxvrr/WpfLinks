# Export, diagnostics and window boundaries

These opt-in experiments live in `WpfLinks.Experimental`. The library
draws in a single WPF visual tree. The demo owns the SVG writer, file
dialogs, example handoffs and XAML editor.

## Export a diagram · svg

Use **Style → Save visible SVG…** in the explorer or **Save paths as SVG…**
in a single-host gallery example. Both actions omit all captions. To
test the effect of granting permission to one specific caption, open
**Examples → Export SVG**, allow the public label and inspect the XML.
Hiding that route removes the text.

```csharp
var geometryOnly = LinkScene.Capture(surface);
var withOneCaption = LinkScene.Capture(surface,
    link => ReferenceEquals(link, approvedRecord));
```

Capture on the host dispatcher. Keep the predicate free of side effects.
Each `ScenePath` contains the displayed stroke after trimming, any marker
and continuation geometry, and the crossing clip where applicable.
Shared trunks appear once. The result uses frozen geometries and scalar
values. It contains no controls, endpoint IDs, draft gestures or
implicit permission to emit text. An allowed label can itself contain
personal information. Review what the label resolver returns.

`Links.GetPath` gives the original centerline for picking or measurement.
Use the scene for the rendered stroke. This is a geometry export. It
does not reproduce arbitrary WPF effects, other controls or occlusion by
other windows. The [example writer](../samples/WpfLinks.Demo/Examples/SceneSvg.cs)
uses solid colors, substitutes slate gray for complex brushes, rounds
coordinates to three decimal places and writes UTF-8 XML using invariant
numbers. The tests compare repeated exports byte for byte and parse the
XML after a culture change.

## Diagnose the live view · diagnostics

Call `LinkDiagnostics.Inspect(root)` after the view has loaded. It reads
realized descendants and the nearest host, with a separate ID scope for
each nested host. The report describes the current tree. Run it again
after a binding, template or group changes. Use `Links.GetStatus` for
a [particular record](visibility.md), including unrealized rows.

| Finding | Repair |
| --- | --- |
| WL001 | Give each endpoint in one host a distinct `Links.Id`. |
| WL002 | Check the type of the two ports on this connection. The runtime rule supplied by `Links.PortRules` takes precedence over `Port.DataType`. |
| WL003 | Place a non-null `Links.Connections` collection on a common ancestor. |
| WL004 | Give ports on a single endpoint distinct names. |

`Port.DataType` is diagnostic metadata. Use [port rules](editing.md) to
reject incompatible proposals during editing. In **Runtime diagnostics**
the three repair buttons remove one finding at a time. **Reset** restores
the original declarations.

## Check static declarations · xaml

For a fixed initial connection, declare the collection in XAML with
`xmlns:wl="clr-namespace:WpfLinks;assembly=WpfLinks"` and
`xmlns:ex="clr-namespace:WpfLinks.Experimental;assembly=WpfLinks"`.

```xml
<wl:Links.Connections>
    <ex:ConnectionList>
        <ex:ConnectExtension Source="Input" SourcePort="out"
                             Target="Monitor" TargetPort="in" />
    </ex:ConnectionList>
</wl:Links.Connections>
```

The [sample view](../samples/WpfLinks.Demo/Examples/DiagnosticsPage.xaml)
deliberately contains three defects. From the repository root, run

```powershell
dotnet run --project tools/WpfLinks.Check -c Release -- samples/WpfLinks.Demo/Examples/DiagnosticsPage.xaml
```

Expect WL001, WL002 and WL003 with file, line and column. The standalone
.NET 10 command accepts multiple filenames. Exit 0 means no findings,
1 means at least one warning and 2 means invalid input or a read error.
Use **XAML checker** to edit the same cases interactively.

The checker parses XML without instantiating controls, loading assemblies
from markup or evaluating bindings. DTDs are disabled. The input limit is
1,048,576 characters. The walk rejects nesting past 128 levels. It checks
literal IDs and named ports within declared hosts. Dynamic values,
templates, resource dictionaries and styles are intentionally skipped.
Static type comparisons require an explicit connection list and no
application port rule. An ancestor supplied by code or another file is
invisible to this checker. Use runtime inspection for those views.

## Keep a route local to its window · windows

A [WPF Popup](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/controls/popup)
has a separate window. **Window boundaries** pairs two local routes
through a shared name, A17. Each side owns an adorner layer, button and
automation name. Choose **Open popup** or **Open window**, then try
**Send** and **Receive**. Each counter should respond only to its own
button. Closing the second view restores the inline preview.

On the Windows runner at 100% scale for both windows, the paired routes
kept keyboard focus on open, preserved local hit tests and passed the
screen-coordinate round trip within 1 DIP. The runner invoked the
remote button through UI Automation and checked the native targets using
[WindowFromPoint](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-windowfrompoint).

A second experiment compared each window's immediate neighbors using
[GetWindow](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-getwindow).
The transparent overlay changed the order in the popup case even after
the code excluded the overlay itself. That violates the adoption
condition for P47. The interactive demo offers only local continuations.
The [comparison](../samples/WpfLinks.Demo/Examples/OverlayTrial.cs) runs
only in the hosted input check. Physical input across monitors of
different scales remains open. There is no cross-window drag contract.
