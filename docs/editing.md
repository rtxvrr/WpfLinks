# Editing connections

Bind `Links.Connections` to an `ObservableCollection<Link>` on the host.
WpfLinks edits this collection directly by default. Configure each
operation independently. Make changes on the host's dispatcher. The
[XAML example](../README.md) shows the namespace and port declarations.

## Choose how to connect

The default gesture is Shift plus a left drag. These options all default
to false. Enable them on the same host as the connections.

```xml
<Grid x:Name="Surface" wl:Links.Connections="{Binding Connections}"
      wl:Links.SelectedLink="{Binding SelectedLink}"
      wl:Links.TwoStep="True" wl:Links.AllowReconnect="True"
      wl:Links.HighlightTargets="True" wl:Links.AutoScroll="True"
      wl:Links.ExpandOnHover="True" />
```

With `TwoStep`, click a named source port with the left button, scroll or
search for the destination, then click its port. The default Shift-drag
still works. If the drag gesture is also a plain left press, two-click
mode wins on named ports. Automatic endpoints use the configured gesture.
The draft stores IDs, so a recycled row can disappear between clicks.
Read `Links.GetPendingSource(host)` and `Links.GetPendingPort(host)` to
show the starting point. Escape, window deactivation, unloading and
replacing the connection collection cancel the draft. Call
`Links.CancelEdit(host)` before switching datasets in place.

For virtualized lists, supply `Links.SetEndpointExists(host, exists)`.
The callback receives an element ID and an optional port name. Look
them up in the current data, including rows outside the viewport.
Return false for a deleted row or missing port. Call `Links.Refresh(host)`
after a model-only removal so the draft can be discarded. A missing
container alone does not mean the row was deleted.

```csharp
// Each call corresponds to one click on a visible port.
if (Links.ChooseEndpoint(Surface, "camera", "video"))
    Links.ChooseEndpoint(Surface, "preview", "in");
```

The first successful call arms the draft. The second submits the edit.
An unavailable endpoint returns false before submission. For a submitted
edit, check `Links.GetLastResult(Surface)` for feedback.

With `AllowReconnect`, select a line and drag either orange handle to
another endpoint. The move preserves the ID, style and untouched end.
It replaces the selected record at its original index and selects the
replacement. For a bundle, only the selected member moves.

## Set rules and explain a refusal

The default `Undirected` policy treats A → B and B → A as one pair.
`Directed` permits both. `Parallel` also permits repeated pairs as
separate instances. A pair includes the port names. Self-links are
rejected. Selection, deletion and reconnection use object identity, even
when two records have equal values. Non-null `Link.Id` values must be
unique. Supply IDs on programmatic proposals and use
`Links.SetNewLinkId(Surface, () => Guid.NewGuid().ToString("N"))` for gestures.

```csharp
var output = new PortRule(PortDirection.Output, "video");
var input = new PortRule(PortDirection.Input, "video", 1, PortOverflow.Replace);
Links.SetPortRules(Surface, (id, port) => port switch
{
    "video" => output,
    "in" => input,
    _ => null
});
Links.SetValidator(Surface, edit => isLocked
    ? LinkValidation.Reject("locked", "Unlock the diagram before editing.")
    : LinkValidation.Allowed);
```

Rules apply to logical IDs, including virtualized rows. A null rule
imposes no restriction. A null type accepts any type. Otherwise the
type names must match exactly. Capacity counts both incoming and outgoing
links. Zero means unlimited. A full port rejects new links by default.
`Replace` allows creation to displace one record. If two records would
have to move, the edit fails. Reconnection can only replace its original.

`HighlightTargets` checks visible ports against the built-in rules and
the optional `Links.HintFilter`. Read `Links.GetTargetHint(host)` for the
hovered target's reason. A green ring indicates an eligible port, a red
slash marks a refusal and orange identifies the fixed end. Keep the hint
filter cheap. Confirmation checks
the current collection again, applies `ConnectionFilter` to creation and
reconnection, then runs `Validator` for all three operations. A preview
can become stale while a port is occupied by another edit.

`Links.Create(host, proposal)` and `Links.Reconnect(host, original, proposal)`
return a `LinkValidation`. Use `original with { Target = "monitor" }` to
preserve the other fields. `Links.DeleteSelected(host)` returns a Boolean.
`Links.GetLastResult(host)` returns null before the first result and
after `Links.ClearResult(host)`. Use a rejection's `Code` for decisions
and `Message` for display.

## Own changes and record undo

Bind `Links.CreateCommand`, `Links.DeleteCommand` and `Links.ReconnectCommand`
to application commands. Each receives a `LinkEdit`. If `CanExecute`
returns false, the edit stops. Otherwise WpfLinks calls `Execute` once
and leaves the write to the command. An accepted command can defer its
write. Recheck the model before applying a deferred edit.

`edit.ApplyTo(connections)` performs one Add, Remove or Replace. It
returns false if the expected position changed. Record successful edits
for undo using `Index`, `Original` and `Proposed`. An append has no original,
a deletion has no proposal, and a replacement has both, including a
`Create` that displaced an occupant. Undo restores the original instance
at that index. Clear redo after a new edit and discard stale history
after external changes. See [EditHistory](../samples/WpfLinks.Demo/EditHistory.cs).

## Scroll and expand during a drag

`AutoScroll` starts after 180 ms near a scrollable viewport edge. Move
closer to scroll faster. The nearest eligible viewer in the host scrolls.
`ExpandOnHover` opens a collapsed header after `Links.HoverDelay` (550 ms
by default). `Links.GetHoverGroup(host)` identifies the waiting header.
Cancellation restores groups opened by the gesture. A successful drop
keeps them open.

For custom or recycled headers, supply both `Links.GroupExpanded` and
`Links.GroupExpansionChanged`. The lookup returns null for a non-group.
Update the model synchronously so the lookup reflects the change on
return. Use these callbacks for bound headers on .NET Framework 3.5.
The callbacks expose current state only. A model that closes and reopens
the same header between two timer ticks cannot signal that it took over
the expansion. Cancel the gesture first for such programmatic changes.
