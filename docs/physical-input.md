# Physical input and display checks

Run P10 on an available Windows desktop.
The automated tests use off-screen windows and do not certify mouse
hardware, display changes, focus transfer to another process or scaling.

The automated example checks six control cases at four layout scales
and four root DPI scales. It uses
[SetRootDpi](https://learn.microsoft.com/dotnet/api/System.Windows.Media.VisualTreeHelper.SetRootDpi)
on the offscreen visual tree. The 96 readings were within 1 DIP on the
test machine. A compact 800 × 480 DIP fixture also checks the scaled
view after a resize. A hardware pass still needs separate readings.

Record the commit, OS build, WPF runtime, display scales, theme, control
template and gesture. Choose **Examples → Input and DPI**. The demo
requests per-monitor awareness through its [manifest](../samples/WpfLinks.Demo/app.manifest).
Windows selects the first supported awareness mode in the list.
[Application manifests](https://learn.microsoft.com/en-us/windows/win32/sbscs/application-manifests)

Use **Measure** after moving the window, changing a theme or scrolling.
The layout-scale picker exercises transforms in a single window. Record
the reported monitor scale separately. Use **DataGrid cells** for
sorting and range tests and **Variable rows** for long lists.

Choose a scenario such as **Escape** and perform the action. Press
**Record** to append a reading to this window's report. Use **Save JSON…**
to write the readings to a file. The selected scenario labels the action.
The report cannot establish whether Windows delivered a key.
Compare capture counters before and after the action. They accumulate
across samples until the example window closes. A missing reference path
has a null error. Count it separately from readings within tolerance.
**Clear** discards the in-memory readings. The report contains the
library build, Windows and runtime versions, window scale, fixture names, numeric
measurements and mode flags. Editor contents stay out of the report.

| Case | 100% | 125% | 150% | 200% | Observe |
| --- | --- | --- | --- | --- | --- |
| ListBox with recycling | Open | Open | Open | Open | Scroll both ways, drag from a port and from a row, reveal the far row. Check the original ID. |
| Nested ScrollViewer | Open | Open | Open | Open | Scroll each viewer separately. The continuation follows the clipping viewport. |
| TreeView | Open | Open | Open | Open | Collapse two levels, expand in reverse order and compare the restored port. |
| DataGrid | Open | Open | Open | Open | Edit a cell, change columns, sort and recycle. Verify the record and editor focus. |
| TextBox and ComboBox | Open | Open | Open | Open | Type, select text, use Delete, open a list and change focus. Check that editing creates no routes. |

For each row, test Escape, a blank drop, another control taking capture,
and Alt+Tab while dragging. Check that no connection is added, the guide
disappears, capture is released and a second drag works once. Switch themes
while a line is selected. Move the window between monitors with different
scales, then resize and scroll again.

In the explorer, arm **Feed 1** with **Two clicks**, scroll until its
container is reused, then click **Output 2500**. Repeat with Escape.
Move both orange handles, including on a selected member of a bundle.
Hold near the inside edge of a nested list and check which viewer moves.
Hover over two collapsed headers, cancel and confirm that manually
expanded groups stay open. Repeat with **Reject next edit**.

For a named port, measure the port center and the path end in the same
host coordinates after layout. Record the maximum Euclidean distance
in device-independent pixels. Require at most 1 DIP on both ends. In a
pixel capture convert each axis using the actual display scale. Exclude
deliberate continuations and automatic edge attachment. Keep failures
and untested cells visible in the report.

## Touch and pen

The [WPF input overview](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/advanced/input-overview)
describes the interaction between touch events, capture and manipulation.
The adapter handles the start only on a grip so a swipe on the row body
can reach the scroll viewer. The input runner sends events from a test
[TouchDevice](https://learn.microsoft.com/en-us/dotnet/api/system.windows.input.touchdevice).
Hardware verification remains open.

Use **Examples → Touch and pen**. Try the following with a finger, then
with the pen. Record the device, driver, runtime, scale and input stack.

1. Reset the counters. Drag from Clip 001 to Live 20 times. Expect 20
   routes. Mouse promotion must never create a second record.
2. Reset, enable **Two taps** and tap the source grip. Scroll away and tap
   the target grip. Expect just one record and no capture.
3. Swipe vertically from the center of the row. The viewer should scroll
   and the route count should stay unchanged.
4. Switch away or lose contact during a drag. Expect an empty draft, no
   captured device and no extra record. Try the next gesture immediately.
5. Repeat near the edge of the grip at 10 and 28 DIP. The size of the
   drawn port and the normal mouse hit area should stay the same.
