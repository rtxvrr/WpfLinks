# Choosing a WpfLinks build

Install one WpfLinks package in the project that owns the WPF view.
NuGet selects the nearest compatible assembly. Enable WPF in the consuming
project and use a Windows target for .NET 5 and later. No SDK upgrade is
required solely to select a library asset that the application already
targets. Building this repository from source uses the SDK in
[global.json](../global.json).

| Consumer target | Assembly folder inside the package |
| --- | --- |
| .NET Framework 3.5 | `lib/net35` |
| .NET Framework 4.0 | `lib/net40` |
| .NET Framework 4.5, 4.5.1, 4.5.2, 4.6, 4.6.1, 4.6.2, 4.7, 4.7.1, 4.7.2, 4.8, 4.8.1 | `lib/net45` |
| .NET Core 3.0 and 3.1 | `lib/netcoreapp3.0` |
| .NET 5, 6, 7, 8 and 9 on Windows | `lib/net5.0-windows7.0` |
| .NET 10 and 11 on Windows | `lib/net10.0-windows7.0` |

The Windows suffix is a target platform version. It does not certify the
runtime on older versions of Windows. See Microsoft's [target framework
reference](https://learn.microsoft.com/en-us/dotnet/standard/frameworks)
and [Windows support matrix](https://learn.microsoft.com/en-us/dotnet/core/install/windows).

The build uses [Microsoft reference assemblies](https://learn.microsoft.com/en-us/dotnet/framework/migration-guide/reference-assemblies)
for classic targets. The [NuGet reference
packages](https://www.nuget.org/packages/Microsoft.NETFramework.ReferenceAssemblies/)
start at 3.5. The package makes no claim for .NET Framework 3.0.
[WPF arrived in .NET Core 3.0](https://devblogs.microsoft.com/dotnet/announcing-net-core-3-0/).
A .NET Standard target alone cannot supply WPF controls.

## Using an older C# language version

The same immutable record can be configured without an object initializer
or a `with` expression. Each method returns a new link. A null port uses
automatic attachment. A null style field inherits the host setting.

```csharp
var route = new WpfLinks.Link("camera", "preview")
    .WithPorts("video", "in")
    .WithStyle(System.Windows.Media.Colors.Teal, 3, WpfLinks.LinkShape.Arc);
```

Use `var members = WpfLinks.Links.GetBundleMembers(host, route)` to
consume a snapshot across targets. The .NET Framework builds return
`ReadOnlyCollection<Link>`. The Core and modern builds return
`IReadOnlyList<Link>`. Recompile application assemblies when moving
between those families.

## What the checks prove

[The package consumer](../tests/PackageConsumer) uses the newly packed
version from an isolated feed. The test compares DLL hashes with the
expected package entry, loads a TextBox and Button with named ports,
checks a curve and a rounded step, and deletes the selected record
through a two-way binding. Each client also loads a port template, restores
multi-selection after replacing an instance, requests a row by ID and
disposes the adapter. The same check runs on each consumer target.
The full regression suite and the load-test application target .NET 10.

- Framework 4.x applications run on the Windows runner's installed CLR 4.
  The older reference assemblies check API compatibility. Windows
  services the 4.x family in place. See [versions and dependencies](https://learn.microsoft.com/en-us/dotnet/framework/install/versions-and-dependencies).
- The 3.5 project uses C# 3 syntax and embedded XAML read at runtime.
  The modern markup compiler rejected the CLR 2 known-type table in our
  compiled XAML test. The runner also tries CLR 2 when installed. The
  local test explicitly uses CLR 4. These checks do not certify vintage
  versions of Visual Studio, NuGet or the designer.
- For 3.5, bind `SelectedLink` directly to a writable `Link` property
  with the default update trigger. The old WPF binding engine can throw
  when clearing a selection. The 3.5 build writes null to that simple
  source property and refreshes the binding. With a nested path, converter,
  explicit update trigger or validation rules, clear selection in the view
  model. The library leaves that binding in place.
- The Framework 4.x test uses C# 7.3. All language modes use a modern
  Roslyn compiler. The Windows job uses self-contained test applications
  for archived Core and .NET 5–9 runtimes. Only the .NET 11 consumer
  selects a second SDK. Neither SDK is shipped with WpfLinks.

Compatibility with existing applications is separate from product
servicing. Choose a current, patched runtime for new deployments. Check
Microsoft's [.NET lifecycle](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core)
and [.NET Framework lifecycle](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-framework)
before deciding which runtime to deploy.
