# WpfLinks backlog

P01–P48 identify proposals in their original order. Work through the stages
and rows below in dependency order. A dash means no proposal prerequisite.
Record progress here and reserve task numbers in
[the task register](tasks.md) when work starts. A proposal can span several
tasks. Stages leave release assignments open.

"Verified" refers to the automated scope of a numbered task. Hardware
coverage is recorded separately in the [physical input matrix](physical-input.md).
See [measurements](profiling.md) and [route diagnostics](visibility.md).

## Checks for every stage

- Follow the [build and test instructions](../CONTRIBUTING.md). Run the
  Windows regression suite, demo `--check`, package verification and isolated
  consumer tests. Cover every assembly family in the
  [compatibility matrix](compatibility.md). Record the runtime actually used
  and any gaps in coverage.
- Compare public signatures against the latest stable package for each
  family. Check existing XAML, classic C# callers, two-way selection and
  the legacy null-selection behavior. Run a client built against the stable
  assembly with the candidate DLL. Keep new behaviors opt-in where existing
  applications rely on the current defaults. P11 automates these checks.
- For input and drawing changes, try real controls in the demo. Check clicks,
  editing, scrolling, focus, cancellation and nested hosts. For performance
  changes, compare matched P12 runs and report the work counts alongside
  timings. Record the evidence before marking a row complete.

## 1. Measure and reduce rendering work

| ID | Task | Outcome | Acceptance checks | Depends on | Status |
| --- | --- | --- | --- | --- | --- |
| P12 | Profile repeatable workloads | A report attributes slow frames to indexing, projection, geometry or picking. | Compare two commits with the same seed, window, DPI and visible count. Show per-stage p50, p95, p99 and allocated bytes. Disabled logging allocates zero bytes for the log. | — | Verified 030, 085 |
| P03 | Batch collection updates | A burst of changes invalidates the index once. A frame, explicit synchronization or a read flushes pending work. | Add 5,000 parent records individually with no intervening reads. Count one rebuild. In a separate run, hit-test before the next frame and verify the new route immediately. Check Add, Remove, Replace and Reset in a batch. | P12 | Verified 031 |
| P01 | Update visible routes only | Scroll updates use the union of old and new visible IDs and their incident links. Recycling leaves the graph index intact. | Replay identical sequences of recycled rows with 40 visible paths and 10,000 then 100,000 records. Hold incident links constant. Compare per-frame route visits and require equal counts, zero graph rebuilds and correct entering and leaving paths. | P03 | Verified 032, 033 |
| P02 | Pool visible drawings | Active drawings follow visible paths independently of collection order. Recycled drawings release their old geometry, style and model references. | Count 25 drawings for bundled Dense 200 and 60 for a 60-path fixture, plus one gesture drawing in each. After 200 repeated scroll cycles the pool stays within its cap and stops growing. Check selection order and stale references. | P01 | Verified 033, 079, 080 |
| P33 | Isolate drag previews | Pointer movement updates the guide while position, style, selection and collection changes invalidate their own work. | Move the cursor 300 times over a fixed layout. Count zero tree walks and zero committed route recalculations. Move one endpoint and verify that its incident paths update. | P01, P02 | Verified 034, 039 |
| P34 | Test repeated host lifetimes | Sessions detach cleanly across reloads, binding changes and window deactivation. | Repeat 100 reload and collection replacement cycles with two independent windows. Interrupt a captured gesture in a separate deactivation test. Keep the current collection alive. Old sessions, containers and transforms become collectible. A new event triggers one handler in the intended host. | P02, P33 | Verified 034 |

## 2. Establish compatibility and diagnostics

| ID | Task | Outcome | Acceptance checks | Depends on | Status |
| --- | --- | --- | --- | --- | --- |
| P11 | Check public API compatibility | CI compares each assembly family with its stable counterpart and runs previously compiled clients. | Deliberately remove a method, change a return type and rename an attached property used in XAML. Each mutation fails its check. Unchanged binaries load against the candidate without recompilation. | — | Verified 035 |
| P10 | Verify physical input and DPI | A device matrix covers DataGrid, TreeView, ListBox, editors and nested scrolling. | At 100%, 125%, 150% and 200%, measure port alignment within 1 DIP. Repeat after monitor and theme changes. Escape, capture loss and Alt+Tab release capture and leave no preview. Record each result. | P34 | Fixture 048, 081, 084, 087 (physical pass pending) |
| P04 | Explain route visibility | A per-link query distinguishes offscreen, unrealized, duplicate ID, missing port, cyclic hierarchy, bundled and missing layer states. | Exercise each state independently. Restore a row or port and verify the updated result without reopening the window. A bundled member reports its shared path. | P01, P02, P11 | Verified 036, 085 |
| P32 | Measure curve picking | Picking uses a spatial index only when bounds scans dominate and the index pays for its updates. | Compare 10,000 seeded points against exhaustive stroke tests, including crossings and selection ties. Require zero mismatches. Report candidate counts and update cost. Keep the scan if total measured work does not improve. | P12, P02 | Verified 037 |

## 3. Define editing rules and ownership

| ID | Task | Outcome | Acceptance checks | Depends on | Status |
| --- | --- | --- | --- | --- | --- |
| P07 | Delegate edits to commands | Optional view-model commands own creation, deletion and reconnection when supplied. Existing callers retain direct edits. | For each operation, a disabled command makes zero changes. An enabled gesture executes once. A synchronous handler that edits the collection produces exactly one change with no library duplicate. | P11, P34 | Verified 041 |
| P08 | Explain rejected edits | Fast target hints and final validation return codes and localized messages. Existing predicates remain usable. | Exercise occupied input, wrong direction and version conflict. Count zero expensive checks over 300 pointer moves and one on confirmation. Verify the old predicate still rejects a proposal. | P07 | Verified 041, 042 |
| P21 | Support directed and parallel links | An opt-in uniqueness policy distinguishes reverse pairs and parallel records with application-supplied IDs. | The default rejects B→A after A→B. Directed mode accepts both. In parallel mode remove one of two equal-valued records by identity and verify the other remains selected independently. | P07, P11 | Verified 041 |
| P20 | Enforce port rules | Optional direction, type and capacity rules define whether a full input rejects or replaces a link. | Test incompatible types and reversed direction. With capacity one, reject mode preserves the old link and replace mode commits one replacement. Removing limits preserves all saved records. | P08, P21 | Verified 041 |
| P05 | Connect in two steps | A draft holds a stable source ID and port while the user scrolls or searches for a destination. | Connect Feed 1 to Output 2500 after recycling the first container. Revalidate both identities at confirmation. Escape, source removal and dataset replacement clear the draft with zero insertions. | P04, P08 | Verified 042 |
| P06 | Reconnect one endpoint | Handles on a selected curve let the user move either end while preserving style, position and selection. | Reconnect one member of a bundle with one Replace at its original index. Check all neighbors by reference. Rejection, Escape or row removal during the gesture produces no partial edit. | P07, P08, P20, P21 | Verified 042 |
| P22 | Undo and redo edits | The demo records reversible transactions with original collection positions. Applications receive transaction boundaries. | Undo 50 mixed creates, deletes and replacements to recover the exact initial sequence. Redo all 50 and compare the final sequence. A fresh edit clears the redo branch. | P06, P07, P20 | Verified 041, 042 |
| P17 | Highlight compatible targets | Visible ports show eligibility and offer a rejection reason on request. | In a 1,000-row list, query only visible candidates. Occupy a highlighted port during the drag. Final validation rejects the stale proposal without inserting a record. | P08, P20, P33 | Verified 042 |
| P18 | Scroll near drag edges | After a short delay, the nearest eligible viewport scrolls faster as the pointer approaches its edge. | With two nested viewers, only the intended one moves. Recycle a row and verify the current target ID. Cancel or deactivate and observe zero further scroll steps from that frame onward. | P10, P33 | Verified 043 (physical pass pending) |
| P19 | Expand groups on hover | A delayed hover reveals children and indicates when the header itself will receive the link. | Cross a header faster than the delay and observe no change. Hold over two nested headers and cancel. Restore only groups opened by the gesture, preserving manual expansion. | P17, P18 | Verified 043 (physical pass pending) |

## 4. Integrate application data and virtualized controls

| ID | Task | Outcome | Acceptance checks | Depends on | Status |
| --- | --- | --- | --- | --- | --- |
| P23 | Bind domain records directly | An optional adapter reads IDs and ports through selectors and observes changes. Simple collections still bind directly. | Bind an unrelated application type in the demo. Replace an item and then the collection. Old records become collectible and each new change updates exactly once. | P07, P21, P34 | Verified 045, 049 |
| P24 | Persist stable link data | A versioned sample stores IDs, ports and style keys, with explicit rename and missing-data handling. | Save, reload and compare all links. Resize, sort and change themes without changing saved bytes. Resolve a renamed ID and restore a missing port without recreating the link. | P21, P23 | Verified 045 |
| P25 | Locate variable-height rows | A height index incorporates realized measurements and follows the current scroll owner after template replacement. | Use 50,000 rows with wrapped text and expanded details. Reveal 100 seeded rows and measure each port within 1 DIP of its route. Repeat after replacing the template. | P01, P04, P10 | Verified 046 |
| P26 | Connect DataGrid cells | A sample uses data-backed cell IDs and explicit gesture areas across sorting, filtering and frozen columns. | Sort during a gesture and verify the intended row or a clean cancellation. Filter and restore it. Test frozen columns, editing, range selection and copy with the same results as a plain grid. | P05, P10, P25 | Verified 047 (physical pass pending) |

## 5. Navigate and operate dense diagrams

| ID | Task | Outcome | Acceptance checks | Depends on | Status |
| --- | --- | --- | --- | --- | --- |
| P16 | Search both endpoints | Application labels support localized lookup by endpoint, port, direction and parent group. | Find a collapsed child by its display name when the ID differs. Search from both directions. Reveal both ancestor paths and retain the original selected record. | P04, P25 | Verified 050, 056 |
| P13 | Inspect edge continuations | A marker opens a list of remote endpoints with direction and distance. Choosing one scrolls the far column. | Put 30 routes on one marker. Reach every record by name. The near offset stays unchanged and opening the list realizes zero hidden rows. | P16, P25 | Verified 051 |
| P14 | Focus incident links | A temporary view highlights neighbors and counts hidden endpoints from the model. | Select a group with direct and descendant links. Compare both counts independently with the model before and after collapse. Escape restores all previous styles. | P04, P21 | Verified 052, 088 |
| P15 | Choose overlapping curves | A repeat click or local command lists every candidate with port names and a preview highlight. | Select all 20 coincident records individually. Verify the default nearest-curve choice and that a control above a path receives its click. | P16, P32 | Verified 051 |
| P09 | Edit links by keyboard | Host-local commands select a source, navigate valid ports, confirm, inspect, reconnect and delete. | Complete the full cycle without a mouse. Confirm and cancel with focus restored to the initiating control. Delete and arrow keys still edit text inside a focused editor. | P05, P06, P15, P17 | Verified 053 (focus on CI) |
| P27 | Announce routes in Narrator | An accessible list exposes both ends, navigation and rejection messages. | With Narrator, distinguish the camera's two ports, hear the collapsed group and navigate to the correct link. Each rejection is announced once. | P08, P09, P16 | Verified 054 (speech pending) |
| P28 | Respect system contrast | System brushes, outlines, patterns and shapes distinguish states. Motion follows OS settings. | Switch themes with the window open and preserve the collection instance. Identify selection, error and unavailable states in grayscale. Disable animations and verify immediate transitions. | P10, P17 | Verified 055 (desktop themes pending) |

## 6. Style routes and markers

| ID | Task | Outcome | Acceptance checks | Depends on | Status |
| --- | --- | --- | --- | --- | --- |
| P31 | Resolve styles from data | Resource keys and custom port markers support domain states, with selection as a temporary override. | Change one record from pending to confirmed and count one changed route drawing. Select and deselect it to restore the resolved style. Verify host defaults with no rule. | P02, P23, P28 | Verified 057 |
| P30 | Style each line end | Independent arrows, rings, dots and diamonds follow endpoint tangents. Dashed strokes and trimmed ends preserve port clearance. | Test all five shapes in both directions at two scales and on short links. Check tangent alignment and zero marker overlap with the target port. | P10, P31 | Verified 058, 090 |
| P29 | Place labels along curves | Labels follow a fraction of path length with an offset, truncation and an optional selected-only mode. | On a strongly curved route, compare the midpoint with an independently sampled half-length point within 1 DIP. Verify truncation and click-through to an editor under a dense label. | P30, P31 | Verified 059 |

## 7. Evaluate editing and navigation experiments

Each experiment has a decision criterion. Record the fixture, measurements
and decision. Adopt a prototype only if the stated condition and the common
checks pass. Otherwise document the failure and keep the existing behavior.

| ID | Experiment | Outcome | Adoption condition | Depends on | Status |
| --- | --- | --- | --- | --- | --- |
| P35 | Connect selected rows in bulk | A preview counts valid, duplicate and rejected pairs before an atomic or partial edit. | For 100 pairs with 10 duplicates and 5 separate violations, show 85 valid. Partial mode adds exactly 85, all-or-none mode adds zero, cancellation commits zero and one Undo restores the original order. | P20, P22 | Verified 061 |
| P36 | Validate edits asynchronously | Pending routes wait for a server decision tied to an operation ID and data revision. | Deliver two replies in reverse order. Only the current accepted edit commits once. A cancelled request, removed row or changed revision produces zero late writes. Existing records remain usable while waiting. | P07, P08, P33 | Verified 062 |
| P37 | Compare two diagrams | Added and removed pairs appear by group. A stable link ID identifies a reconnection. | Match a fixture with one addition, one removal and one reconnection. Without stable IDs report the reconnection as removal plus addition. Zoom, style, sorting and collapse yield zero differences. | P21, P24 | Verified 063 |
| P38 | Trace paths across lists | A directed traversal highlights reachable links, including hidden nodes, up to a chosen depth. | On a cyclic three-column graph, the result matches the expected edge set at depths one through three, with no duplicates or reverse traversal. Changing depth causes zero additional arrange passes. | P14, P21 | Verified 064 |
| P39 | Find unmatched and conflicting rows | Sample filters report missing pairs, multiple targets and application rule conflicts. | Match reference counts for all three filters on the full model. Counts remain identical after collapse and scrolling. A custom rule changes only its expected results. | P20, P23, P16 | Verified 065 (sample) |
| P44 | Support touch and stylus input | Adjustable grip zones and two-step input preserve ordinary panning. | On physical touch and pen devices, each of 20 gestures makes one link despite mouse promotion. Vertical swipes scroll without edits. Lost contact clears the draft and releases capture. | P05, P10, P17 | Prototype 066 (hardware pending) |

## 8. Evaluate routing and integration experiments

See the [routing cases](routing.md) and [integration decisions](integration.md).
The transparent overlay failed its stacking-order test. The sample keeps
separate local routes for the two views.

| ID | Experiment | Outcome | Adoption condition | Depends on | Status |
| --- | --- | --- | --- | --- | --- |
| P45 | Accept custom route algorithms | A routing contract supplies coordinates, tangents, bounds and clearance. Drawing and picking use the same geometry. | Two independent algorithms pass the built-in tests for coincident ends, DPI changes, picking and cancellation. Reject invalid geometry safely before exposing an extension point. | P32, P30, P11 | Verified 068, 081 |
| P40 | Route around obstacles | An optional router avoids padded rectangles within a time budget. Drag previews remain inexpensive. | Clear a solvable maze with zero obstacle intersections. A blocked path returns an explicit failure within the configured budget. Rapid movement discards every stale result. | P45, P33 | Verified 069, 082, 086 |
| P41 | Mark crossings with bridges | A gap or arc identifies crossings on the selected route once motion stops. | A crossing gets one mark and a shared port gets none. Only visible candidates are examined. During a drag, pointer tracking stays continuous and the original paths remain selectable. | P32, P33, P30 | Verified 070 |
| P42 | Share a trunk across branches | A common segment shows the recipient count and offers branch selection. | One source with 100 targets draws one trunk labeled 100. Every branch is reachable. Selecting any branch highlights a continuous route from source to target and leaves the other 99 records intact. | P15, P21, P45 | Verified 071, 088 |
| P43 | Edit route waypoints | Intermediate points stored separately from port data follow the host or a chosen endpoint. | Scroll and resize a fixture with both coordinate modes. Each point stays within 1 DIP of its expected position. Removing the last point reproduces the automatic route. | P22, P45 | Verified 072 |
| P46 | Export visible geometry | A sample produces SVG from a geometry snapshot with styles and explicitly permitted labels. | Two identical captures produce identical bytes without screen capture. Hidden records, control text and unapproved labels are absent. Approved labels appear only for visible routes. | P02, P29, P31 | Verified 073, 089, 090 |
| P47 | Test popup and window boundaries | Compare paired local continuations with a transparent overlay across HWNDs. | Test focus, DPI, accessibility and pointer delivery across a popup and a second window. Reject the transparent overlay on any neighboring z-order change, focus loss or misdirected input. Keep local continuations only if all checks pass. | P10, P27, P13 | Prototype 074, 078 (overlay rejected, mixed DPI pending) |
| P48 | Diagnose XAML configuration errors | Runtime diagnostics guide an optional static analyzer for duplicate IDs, incompatible types and missing hosts. | First demonstrate actionable diagnostics for all three defects. Publish a separate analyzer only if it catches the static fixtures with zero false warnings for separate hosts, dynamic bindings and repeated templates. | P04, P11 | Verified 075, 076 (local tool) |
