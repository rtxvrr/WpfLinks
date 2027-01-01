# Task register

Numbers increase across releases. The empty root (000) is the common
ancestor before the first stable release. It is the only bootstrap commit.

| ID | Title | Release | Scope |
| --- | --- | --- | --- |
| 000 | Initialize repository | Bootstrap | Establish a fresh history on master. |
| 001 | Set up the solution | 0.1.0 | Pin the build, configure Windows CI and test transformed endpoint geometry. |
| 002 | Connect existing controls | 0.1.0 | Bind links by ID, draw them over a host and handle mouse capture and cancellation. |
| 003 | Build the routing demo | 0.1.0 | Route two inputs to a scrolling list of outputs and move the microphone while connected. |
| 004 | Handle overlap and capture changes | 0.1.0 | Suppress reversed lines, track replaced controls and handle disposal during mouse capture. |
| 005 | Prepare the first package | 0.1.0 | Normalize build paths, document the API and verify the packaged library in a separate app. |
| 006 | Make packages reproducible | 0.1.0 | Derive ZIP timestamps from the source commit and compare repeated packs in CI. |
| 007 | Verify package contents | 0.1.0 | Check the packaged license, documentation and assembly against the inputs and record file hashes. |
| 008 | Isolate the build runtime | 0.1.0 | Run the compiler with the runtime shipped in the pinned SDK to reproduce the same symbols on Windows. |
| 009 | Configure link gestures and curves | 0.2.0 | Choose an activation chord, mouse button and editable Bézier or straight strokes. |
| 010 | Add named ports | 0.2.0 | Draw and pick multiple named ports on a control, retain port identity and filter proposed connections. |
| 011 | Resolve collapsed link endpoints | 0.2.0 | Project links onto collapsed ancestors and separate coincident routes without modifying the model. |
| 012 | Select and delete links | 0.2.0 | Hit-test the actual path, expose the selected model, and remove only that connection. |
| 013 | Demonstrate nested connections | 0.2.0 | Explore two nested lists, edit the gesture and style, and reveal or delete a selected route. |
| 014 | Update only affected links | 0.2.0 | Index transform dependencies, retain individual port drawings and recalculate only the affected paths. |
| 015 | Keep port hits in sync | 0.2.0 | Pick the current port after edits, reloading, scroll or movement, and respect nested input boundaries. |
| 016 | Document link interaction | 0.2.0 | Explain ports, collapse behavior and selection, and measure both sparse and shared-endpoint motion. |
| 017 | Pick the nearest curve | 0.2.0 | Resolve overlapping click targets by distance so users can select individual links between collapsed groups. |
| 018 | Bundle group links | 0.2.0 | Optionally draw one selectable path for links between the same two group ports without changing the model. |
| 019 | Add more curve shapes | 0.2.0 | Render single arcs, waves and rounded steps for both previews and committed links. |
| 020 | Drag from element bodies | 0.2.0 | Let the whole row start a link after the system drag threshold and snap both ends to the nearest visible port. |
| 021 | Keep offscreen links visible | 0.2.0 | Pin a single scrolled endpoint to its viewport and accept positions for virtualized rows without creating controls. |
| 022 | Build the stress demo | 0.2.0 | Virtualize 5,000 rows, generate 200 links, connect group headers and exercise offscreen routes and bundles. |
| 023 | Keep dense routes readable | 0.2.0 | Raise the selected curve, keep bends inside the host and honor visual order at crossings. |
| 024 | Document the load test | 0.2.0 | Explain the data distribution, scroll timing, virtualization adapter and group selection rules. |
| 025 | Target legacy WPF frameworks | 0.2.0 | Build the same controls and routing code for full .NET Framework, .NET Core and Windows .NET consumers. |
| 026 | Verify WPF package consumers | 0.2.0 | Build a separate XAML app against the packed library and verify framework selection, rendering and bindings. |
| 027 | Support classic CSharp callers | 0.2.0 | Let clients using C# 3 and 7.3 set port IDs and stroke overrides without init-only syntax. |
| 028 | Document compatibility and priorities | 0.2.0 | Describe package selection, runtime evidence, language constraints and proposals for larger workloads. |
| 029 | Clear legacy WPF selection | 0.2.0 | Handle null selection on CLR 2 without dropping a simple two-way binding or bypassing custom validation. |
| 030 | Profile visible link work | 0.2.0 | Measure projection, layout, drawing, picking and allocations while recycling 40 routes in two model sizes. |
| 031 | Batch parent index updates | 0.2.0 | Coalesce parent edits before the next frame and flush them on demand or before hit testing. |
| 032 | Reuse the link index during recycling | 0.2.0 | Retain the graph when only WPF containers change and observe group state transitions independently. |
| 033 | Render visible paths only | 0.2.0 | Refresh incident routes, keep a bounded pool of drawings and pick only active paths in visual order. |
| 034 | Isolate previews and verify session lifetimes | 0.2.0 | Check pointer-only work, defend capture reentry and verify 100 cycles of recycling, unload and collection replacement. |
| 035 | Verify the stable API contract | 0.2.0 | Compare all six builds against the stable public surface and run a v0.1.0 client with the candidate DLL. |
| 036 | Explain link visibility | 0.2.0 | Report why a specific link is hidden, pinned or grouped without retaining view objects or forcing layout. |
| 037 | Measure curve picking costs | 0.2.0 | Compare bounded stroke selection with an exhaustive search at ten thousand reproducible points. |
| 038 | Track the staged implementation plan | 0.2.0 | Map all 48 proposals to dependencies, acceptance checks and measured outcomes, including the outstanding physical input matrix. |
| 039 | Check the drag guide independently | 0.2.0 | Verify named preview anchors and cancellation without assuming a preview occupies a connection slot. |
| 040 | Pin the stable client source commit | 0.2.0 | Build the compatibility fixture from the exact stable revision even in a clone with no release tags. |
| 041 | Route link edits through commands | 0.2.0 | Validate links, enforce optional direction and capacity rules, and let the demo own edits through undoable commands. |
| 042 | Connect and retarget visible ports | 0.2.0 | Keep a two-step source across recycling, show eligible ports and reconnect either end of a selected path. |
| 043 | Assist drags through lists | 0.2.0 | Scroll the nearest viewport during a drag and expand hovered groups with rollback on cancellation. |
| 044 | Verify editing across WPF targets | 0.2.0 | Exercise the editing API from a packaged XAML client and document the new gestures, rules and validation limits. |
| 045 | Bind and save domain records | 0.2.0 | Project observable application records into links and round-trip stable IDs, ports and style keys in the demo. |
| 046 | Track variable row heights | 0.2.0 | Keep a measured height index, rediscover the scroll owner after a template swap and check the port alignment of 50,000 virtual rows. |
| 047 | Connect editable grid cells | 0.2.0 | Keep cell ports tied to record IDs across sorting, filtering, column freezing and recycling while preserving normal editing. |
| 048 | Measure ports on native controls | 0.2.0 | Add a DPI-aware input fixture for WPF grids, trees, virtual lists, editors and nested viewports with explicit hardware checks. |
| 049 | Verify data binding on legacy clients | 0.2.0 | Exercise record adapters, frozen paths and height lookup in every package client and describe the new examples. |
| 050 | Search both ends of a connection | 0.2.0 | Find model records by name, ID, port, direction and parent labels before revealing both original endpoints. |
| 051 | Inspect overlapping routes and continuations | 0.2.0 | List every curve at a point and reveal a chosen remote endpoint without moving the near viewport. |
| 052 | Focus incident connections | 0.2.0 | Dim unrelated routes and count direct links, descendant links and hidden endpoints independently of their containers. |
| 053 | Operate links from the keyboard | 0.2.0 | Choose visible ports, inspect a route, move either end and restore focus without intercepting editor keys. |
| 054 | Expose routes to assistive technology | 0.2.0 | Name both ports and their collapsed ancestors and issue one UI Automation notification per rejected edit. |
| 055 | Follow the system contrast palette | 0.2.0 | Distinguish selected, blocked and unavailable ports by shape and follow Windows colors and motion settings. |
| 056 | Verify navigation on packaged clients | 0.2.0 | Exercise keyboard, inspection and contrast on legacy clients and document route lookup by connection ID. |
| 057 | Resolve link styles from application data | 0.2.0 | Cache styles on visible drawings, refresh a single record on demand and allow custom port geometry. |
| 058 | Trim decorated strokes to port boundaries | 0.2.0 | Align independent arrowheads, rings, dots and diamonds with the route and reserve room for each connector. |
| 059 | Place captions by route length | 0.2.0 | Measure curved paths once, offset and truncate single-line labels and leave the underlying editor clickable. |
| 060 | Check decorated paths in package clients | 0.2.0 | Exercise vector ports, arrowheads, captions and live style changes from a classic C# client and document the Style tab. |
| 061 | Preview bulk connections before applying them | 0.2.0 | Classify selected rows, reserve capacity in order and apply or undo the batch as one model change. |
| 062 | Ignore late validation replies | 0.2.0 | Correlate pending proposals with a model revision and simulate delayed, rejected, cancelled and reordered replies in the gallery. |
| 063 | Compare connections by stable identity | 0.2.0 | Match ordered port pairs with multiplicity and distinguish a reconnection from removal and addition when IDs survive. |
| 064 | Trace directed connections across groups | 0.2.0 | Follow one outgoing port to a bounded depth, including hidden nodes and cycles, without arranging the host again. |
| 065 | Audit all rows before filtering the view | 0.2.0 | Report missing matches, multiple destinations and application conflicts over the entire model while paging and collapsing rows. |
| 066 | Reserve explicit grips for touch and pen | 0.2.0 | Separate pen and touch sessions from promoted mouse input, leave the row body to scrolling and expose a hardware fixture. |
| 067 | Verify model operations in package clients | 0.2.0 | Test bulk preview, request identity, comparison, traversal and contact attachment across the package matrix. |
| 068 | Validate custom routes before drawing | 0.2.0 | Use one validated path for rendering, hit testing and labels with fallback to the built-in route for invalid geometry. |
| 069 | Route around padded obstacles | 0.2.0 | Search bounded orthogonal paths off the UI thread, report blocked corridors and discard obsolete results. |
| 070 | Mark crossings after motion settles | 0.2.0 | Open a visual gap under the selected path without changing picking or processing hidden routes. |
| 071 | Share a trunk across visible branches | 0.2.0 | Draw a counted stem for a named source port, expose every original record on click and highlight the selected path end to end. |
| 072 | Edit waypoints in host or endpoint coordinates | 0.2.0 | Move independent route points, rebase them without a jump and restore the automatic curve when the last point is removed. |
| 073 | Export a privacy filtered route snapshot | 0.2.0 | Capture visible geometry and approved labels, then write deterministic SVG without retaining controls or record identifiers. |
| 074 | Compare paired paths across window boundaries | 0.2.0 | Exercise a popup and an owned window, keeping the transparent overlay confined to a disposable comparison in the demo. |
| 075 | Explain invalid endpoint declarations | 0.2.0 | Check realized host scopes, flag duplicates and incompatible ports and demonstrate repairs in the running demo. |
| 076 | Check static XAML before loading a view | 0.2.0 | Share a bounded XML reader between a standalone checker and an editable example, excluding dynamic and repeated declarations. |
| 077 | Exercise routing in installed package clients | 0.2.0 | Run custom routing, obstacle search, branches, snapshots and configuration checks through every consumer target. |
| 078 | Keep window overlays out of interactive sessions | 0.2.0 | Offer paired windows in the demo and retain the rejected overlay comparison only on the hosted Windows runner. |
| 079 | Reuse frozen pens across recycled rows | 0.2.0 | Read host drawing options once per refresh and share immutable default pens without retaining recycled records or freezing application brushes. |
| 080 | Preserve unchanged paths during row recycling | 0.2.0 | Reassign plain drawings within a single refresh and clear every unused spare before returning. |
| 081 | Refresh routes on visual DPI changes | 0.2.0 | Exercise four WPF root scales offscreen across real controls and both custom routers, including picking and cancellation. |
| 082 | Discard delayed obstacle paths | 0.2.0 | Hold a completed route in the demo and deliver it after a different wall layout has already produced a newer answer. |
| 083 | Customize drag gestures in the demo | 0.2.0 | Choose a mouse button, an optional key and any modifier combination in both explorers without recording input. |
| 084 | Record input and display measurements | 0.2.0 | Collect alignment, display scale and capture counters by test scenario and save a local JSON report without text from controls. |
| 085 | Compare scroll runs in the explorer | 0.2.0 | Show visible and shared path counts, explain a selected route and pin one set of WPF callback intervals for comparison. |
| 086 | Refresh obstacle paths after DPI changes | 0.2.0 | Discard stale barrier coordinates when the visual scale changes without a resize and verify every accepted path matches the current request. |
| 087 | Fit demo windows on compact displays | 0.2.0 | Limit initial demo sizes to the work area and keep controls, scroll viewers and picking usable below the design width. |
| 088 | Dim unrelated branch trunks | 0.2.0 | Apply focus and preview changes to a shared segment whenever any of its visible recipients is emphasized. |
| 089 | Export paths from gallery examples | 0.2.0 | Save a label-free SVG directly from each single-host example and check the exported XML in the demo. |
| 090 | Keep route markers inside short segments | 0.2.0 | Shrink or omit a marker before it crosses the first turn and verify obstacle paths remain orthogonal in SVG. |
| 091 | Document routing experiments and integration limits | 0.2.0 | Describe routing, safe export, XAML checks and the evidence against a transparent cross-window overlay. |
| 092 | Update the demo guide and verification record | 0.2.0 | Map all eight stages to their examples, record comparable measurements and identify the remaining hardware checks. |
| 093 | Plan the stable API | 1.0.0 | Define the stable surface, the unsupported boundaries and the verification plan for a single release. |
| 094 | Adapt virtual item views | 1.0.0 | Bind rows by ID and reveal both ends of a route across grouped and recycled views. |
| 095 | Preserve identities across bulk edits | 1.0.0 | Track selection by record ID and edit a set of routes without confusing parallel records. |
| 096 | Animate links and template ports | 1.0.0 | Use application templates for ports and opt into transitions that respect Windows motion preferences. |
| 097 | Measure sustained route updates | 1.0.0 | Exercise shared endpoints and large graphs, track allocations and avoid unnecessary projection work. |
| 098 | Show connections in motion | 1.0.0 | Ship an interactive patch panel and record deterministic previews from its WPF visual tree. |
| 099 | Verify the public package contract | 1.0.0 | Freeze the supported signatures across all six assemblies and exercise binary replacement and XAML clients. |
| 100 | Publish the integration guide | 1.0.0 | Lead with the running demo, explain setup and link to practical recipes and measured limits. |
| 101 | Validate the release candidate | 1.0.0 | Run the release suite and record the results and outstanding hardware checks. |
| 102 | Ignore retired frames and stale notifications | 1.0.0 | Prevent a late frame from reviving a detached overlay and keep repeated records current during nested notifications. |
| 103 | Link to NuGet | 1.0.0 | Link to the public package from the README and show how to install it in Visual Studio or with the .NET CLI. |
