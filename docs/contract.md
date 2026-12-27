# The 1.x contract

A host owns the drawing layer. A view model owns the connections. IDs describe
logical endpoints and ports within that host. Use a distinct connection key
when two records can have the same endpoints. Keep those keys across a data
reload. Never persist a row index, a path or a reference to a control.

| Responsibility | Where to put it |
| --- | --- |
| Identity, validation, undo history, storage and data loading | Application model or commands |
| Visible elements, scroll position and realization | WPF view or item adapter |
| Projection onto collapsed ancestors, picking and drawing | WpfLinks host |
| Unknown heights, filtered records and unloaded child data | An explicit application policy |

Use one host per WPF presentation source. A popup has a separate visual
tree. Pass a model ID between hosts if the workflow crosses that boundary.
No desktop overlay runs in the library.

## Compatibility

Keep public members in the WpfLinks namespace callable throughout 1.x.
Adding optional behavior must preserve default gestures, existing bindings
and the ability to edit native controls. Preserve constructor and argument
names used from XAML and C#. Treat a removed signature, changed enum value
or change to default input handling as a compatibility review.

The WpfLinks.Experimental namespace is opt-in. It includes the routing
experiments and direct contact handling. Keep an application fallback for
those features. The sample windows, checker and profiling fixtures are
examples and tools, outside the library contract.

The development history through task 092 belongs to the 0.2 work branch.
Its changes roll into 1.0 without a separate 0.2 release. Check the packed
DLLs, an existing binary, a new XAML client and the running demo before
advancing the stable branch. Keep publication separate from verification.
