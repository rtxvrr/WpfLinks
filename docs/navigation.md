# Navigate a busy view

Open **Find** in the explorer. Type a port, row name or group. In Studio,
try `камера Video` with **Source only** after closing Capture. Search runs
on connection records and application labels. It does not expand the tree.
Enter on a result reveals both original ports.

A click in an empty area between controls selects the nearest stroke.
When the strokes tie, the one on top wins. Click the selected stroke
again to inspect all connections there, including members of a bundle.
The temporary preview changes as you move through the results. It does
not change which record Delete would remove.

An open circle at the viewport edge represents a continuation. Click it
once. The list identifies the remote end of each original record, even
for connections travelling in opposite directions. In the fixed-height
lists, the distance counts rows beyond the visible edge. In Studio the
distance is measured in device-independent units. **Show far end** scrolls
only the remote column. Choose **All connections** to leave this list.

## Integrate a picker

Call `Links.InspectAt(host, point)` with a point relative to the host or
bind `Links.InspectCommand`. Its parameter is a read-only list of
`LinkCandidate` objects. `RemoteSource` is true for a remote origin,
false for a remote destination and null for a stroke. Candidates keep
the collection order and original references. Clear `PreviewLink` on
dismissal and check that a record still exists before acting on it.
A TextBox or another interactive control on top wins the hit test.

Use `Links.SetFocusFilter(host, predicate)` to dim unrelated routes.
A match on any member keeps its entire bundle bright. Collection and
projection changes refresh the filter. Call `Links.RefreshFocus(host)`
when a rule depends on an external value. Pass null to remove it.

The **Focus** button uses one end or its nearest group. A direct link
touches the exact group. A descendant link touches a child and was not
counted as direct. Hidden ends count distinct original IDs that are
collapsed or whose centers are outside the view. A collapsed group can
have one stroke and many hidden ends. Escape clears focus first, then
the list of candidates.

## Work without a mouse

Press Alt+K and Tab into the port list. Use the arrow keys to choose a
source, press Enter, choose a destination and press Enter again. Escape
cancels the draft. Select a record in **Connections** and return to the
port list for these commands.

| Key | Action |
| --- | --- |
| R | Move the destination |
| Shift+R | Move the source |
| F | Inspect the selected record |
| Delete | Remove the selected record |

`GetKeyboardChoices` lists visible ports. `BeginKeyboardEdit` and
`BeginKeyboardReconnect` share validation with drag input and need no
mouse capture. Pass a choice to `PreviewKeyboardTarget`, then use
`ConfirmKeyboardEdit` or `CancelEdit`. A target recycled before confirmation
cannot receive the edit. The application owns shortcuts and focus. The
demo binds them on the port list so the search box keeps its editing keys.

The accessible result name includes direction, both ports and their
parent groups. Listen for `Links.EditRejected` to announce
`Links.GetLastResult(host).Message` once per failed submission. Hints and
layout updates do not raise this event. The demo sends one UI Automation
notification even if the previous error had the same text.

## Contrast and manual checks

The default `HighContrast` value follows Windows. The explorer can preview
it without changing the desktop. A selected stroke uses dashes and
a contrasting outline. A square marks the fixed port, a circle an eligible
target, a slash a rejection and a dotted square an unavailable port.
The explorer skips the animated scroll test when Windows animations are
disabled or **Reduce motion** is on. Ordinary updates are immediate.

Automation checks the names of two real list items, the notification
count and a live palette swap. To verify speech, run Narrator, close
Capture and Control room, open **Find** and type `camera`. Listen for
Video to Preview and Audio to Mix bus. Use Enter to reveal a route.
Try the same connection twice and check for one announcement per
rejection. Repeat in a Windows contrast theme with animations disabled.
Speech output and real desktop theme changes require a manual pass.
