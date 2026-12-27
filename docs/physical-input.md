# Physical input and display checks

P10 remains open. Run these checks on an available Windows desktop.
The automated tests use off-screen windows and do not certify mouse
hardware, display changes, focus transfer to another process or scaling.

Record the commit, OS build, WPF runtime, display scales, theme, control
template and gesture. Choose **Examples → Input and DPI**. The demo
requests per-monitor awareness through its [manifest](../samples/WpfLinks.Demo/app.manifest).
Windows selects the first supported awareness mode in the list.
[Application manifests](https://learn.microsoft.com/en-us/windows/win32/sbscs/application-manifests)

Use **Measure** after moving the window, changing a theme or scrolling.
The layout-scale picker exercises transforms in a single window. Record
the reported monitor scale separately. Use **DataGrid cells** for
sorting and range tests and **Variable rows** for long lists.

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
