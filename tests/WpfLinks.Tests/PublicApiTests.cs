// SPDX-License-Identifier: MPL-2.0
using System.IO;
using System.Reflection;
using System.Runtime.Loader;
using Xunit;

namespace WpfLinks.Tests;

public class PublicApiTests
{
    // Public surface of lib/net10.0-windows7.0/WpfLinks.dll from v0.1.0.
    // Keep generated record members: compiled callers use them for with expressions.
    private const string Baseline = """
        System.Boolean WpfLinks.Link.Equals(System.Object obj)
        System.Boolean WpfLinks.Link.Equals(WpfLinks.Link other)
        System.Int32 WpfLinks.Link.GetHashCode()
        System.String WpfLinks.Link.ToString()
        System.String WpfLinks.Link.get_Source()
        System.String WpfLinks.Link.get_Target()
        System.Void WpfLinks.Link.Deconstruct(System.String& Source, System.String& Target)
        System.Void modreq(System.Runtime.CompilerServices.IsExternalInit) WpfLinks.Link.set_Source(System.String value)
        System.Void modreq(System.Runtime.CompilerServices.IsExternalInit) WpfLinks.Link.set_Target(System.String value)
        WpfLinks.Link WpfLinks.Link.<Clone>$()
        WpfLinks.Link implements System.IEquatable`1[WpfLinks.Link]
        WpfLinks.Link(System.String Source, System.String Target)
        property System.String WpfLinks.Link.Source
        property System.String WpfLinks.Link.Target
        sealed WpfLinks.Link : System.Object
        static System.Boolean WpfLinks.Link.op_Equality(WpfLinks.Link left, WpfLinks.Link right)
        static System.Boolean WpfLinks.Link.op_Inequality(WpfLinks.Link left, WpfLinks.Link right)
        static System.Collections.ObjectModel.ObservableCollection`1[WpfLinks.Link] WpfLinks.Links.GetConnections(System.Windows.FrameworkElement host)
        static System.String WpfLinks.Links.GetId(System.Windows.UIElement element)
        static System.Void WpfLinks.Links.SetConnections(System.Windows.FrameworkElement host, System.Collections.ObjectModel.ObservableCollection`1[WpfLinks.Link] value)
        static System.Void WpfLinks.Links.SetId(System.Windows.UIElement element, System.String value)
        static System.Void WpfLinks.Links.SetModifiers(System.Windows.FrameworkElement host, System.Windows.Input.ModifierKeys value)
        static System.Windows.Input.ModifierKeys WpfLinks.Links.GetModifiers(System.Windows.FrameworkElement host)
        static WpfLinks.Links : System.Object
        static readonly System.Windows.DependencyProperty WpfLinks.Links.ConnectionsProperty
        static readonly System.Windows.DependencyProperty WpfLinks.Links.IdProperty
        static readonly System.Windows.DependencyProperty WpfLinks.Links.ModifiersProperty
        """;

    [Theory]
    [InlineData("net35")]
    [InlineData("net40")]
    [InlineData("net45")]
    [InlineData("netcoreapp3.0")]
    [InlineData("net5.0-windows")]
    [InlineData("net10.0-windows")]
    public void PreservesTheFirstRelease(string target)
    {
        // The solution build produces all targets. A test-project-only build does not.
        var output = new DirectoryInfo(AppContext.BaseDirectory);
        var configuration = output.Parent!.Name;
        var path = Path.GetFullPath(Path.Combine(output.FullName, "../../../../../src/WpfLinks/bin",
            configuration, target, "WpfLinks.dll"));
        Check(target, path);
    }

    private static void Check(string target, string path)
    {
        Assert.True(File.Exists(path), $"Build the solution before testing {target}. Missing {path}");
        var actual = ReadSurface(path);
        var missing = Missing(actual);
        Assert.True(missing.Length == 0, $"{target} lost or changed public members:\n{string.Join("\n", missing)}");
    }

    private static string[] Missing(HashSet<string> actual) =>
        Baseline.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Except(actual, StringComparer.Ordinal).ToArray();

    [Fact]
    public void DetectsContractBreaks()
    {
        var actual = ReadSurface(typeof(Link).Assembly.Location);
        Assert.True(actual.Remove("static System.Windows.Input.ModifierKeys WpfLinks.Links.GetModifiers(System.Windows.FrameworkElement host)"));
        Assert.True(actual.Remove("static System.String WpfLinks.Links.GetId(System.Windows.UIElement element)"));
        actual.Add("static System.Object WpfLinks.Links.GetId(System.Windows.UIElement element)");
        Assert.True(actual.Remove("static readonly System.Windows.DependencyProperty WpfLinks.Links.IdProperty"));
        actual.Add("static readonly System.Windows.DependencyProperty WpfLinks.Links.IdentifierProperty");
        Assert.Equal(3, Missing(actual).Length);
    }

    private static HashSet<string> ReadSurface(string path)
    {
        var context = new AssemblyLoadContext(null, isCollectible: true);
        try
        {
            using var stream = File.OpenRead(path);
            var assembly = context.LoadFromStream(stream);
            var result = new HashSet<string>(StringComparer.Ordinal);
            foreach (var type in assembly.GetExportedTypes())
            {
                if (type.FullName is not ("WpfLinks.Link" or "WpfLinks.Links"))
                    continue;

                const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance |
                    BindingFlags.Static | BindingFlags.DeclaredOnly;
                var name = type.FullName;
                var kind = type.IsAbstract && type.IsSealed ? "static" : type.IsSealed ? "sealed" : "class";
                result.Add($"{kind} {name} : {type.BaseType?.FullName}");
                foreach (var item in type.GetInterfaces())
                    result.Add($"{name} implements {Name(item)}");
                foreach (var field in type.GetFields(flags))
                {
                    var readOnly = field.IsInitOnly ? "readonly " : "";
                    result.Add($"{Scope(field.IsStatic)}{readOnly}{Name(field.FieldType)} {name}.{field.Name}");
                }
                foreach (var property in type.GetProperties(flags))
                    result.Add($"property {Name(property.PropertyType)} {name}.{property.Name}");
                foreach (var constructor in type.GetConstructors(flags))
                    result.Add($"{name}({Parameters(constructor)})");
                foreach (var method in type.GetMethods(flags))
                {
                    var modifiers = method.ReturnParameter.GetRequiredCustomModifiers();
                    var required = string.Concat(modifiers.Select(modifier => $" modreq({Name(modifier)})"));
                    result.Add($"{Scope(method.IsStatic)}{Name(method.ReturnType)}{required} " +
                        $"{name}.{method.Name}({Parameters(method)})");
                }
            }
            return result;
        }
        finally
        {
            context.Unload();
        }
    }

    private static string Scope(bool isStatic) => isStatic ? "static " : "";

    private static string Parameters(MethodBase member) => string.Join(", ",
        member.GetParameters().Select(p => $"{Name(p.ParameterType)} {p.Name}"));

    private static string Name(Type type)
    {
        if (!type.IsGenericType)
            return type.FullName!;
        // Ignore assembly versions in closed generic names across framework targets.
        return $"{type.GetGenericTypeDefinition().FullName}[{string.Join(", ", type.GetGenericArguments().Select(Name))}]";
    }
}
