// SPDX-License-Identifier: MPL-2.0
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using WpfLinks;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        var reference = Assembly.GetExecutingAssembly().GetReferencedAssemblies().Single(a => a.Name == "WpfLinks");
        var loaded = typeof(Link).Assembly.GetName();
        Check(reference.Version == new Version(0, 1, 0, 0), "Expected a client compiled against v0.1.0.");
        Check(loaded.Version == Version.Parse(args[0]), "Unexpected WpfLinks runtime assembly.");
        Console.WriteLine($"Client reference {reference.Version}, loaded {loaded.Version}");

        var link = new Link(Source: "a", Target: "b");
        var (source, target) = link;
        var copy = link with { Target = "c" };
        Check(source == "a" && target == "b" && link.Source == "a" && link.Target == "b" &&
            copy == new Link("a", "c") && copy != link && copy.Equals((object)new Link("a", "c")) &&
            copy.GetHashCode() == new Link("a", "c").GetHashCode(), "Link record contract changed.");

        var host = (Grid)System.Windows.Markup.XamlReader.Parse("""
            <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                  xmlns:w="clr-namespace:WpfLinks;assembly=WpfLinks" w:Links.Id="row" />
            """);
        Check(Links.GetId(host) == "row", "Legacy XAML failed to set the ID.");
        var endpoint = new Border();
        var links = new ObservableCollection<Link> { link };
        Check(Links.GetModifiers(host) == ModifierKeys.Shift, "Default gesture changed.");
        Links.SetConnections(host: host, value: links);
        Links.SetId(element: endpoint, value: source);
        Links.SetModifiers(host: host, value: ModifierKeys.Control);
        Check(ReferenceEquals(Links.GetConnections(host), links) && Links.GetId(endpoint) == source &&
            Links.GetModifiers(host) == ModifierKeys.Control, "Attached property round trip failed.");
        CheckProperty(Links.ConnectionsProperty, "Connections", typeof(ObservableCollection<Link>));
        CheckProperty(Links.IdProperty, "Id", typeof(string));
        CheckProperty(Links.ModifiersProperty, "Modifiers", typeof(ModifierKeys));
        Links.SetConnections(host, null);
        Links.SetId(endpoint, null);
        Check(Links.GetConnections(host) == null && Links.GetId(endpoint) == null, "Clearing failed.");
    }

    private static void CheckProperty(DependencyProperty property, string name, Type type) =>
        Check(property.Name == name && property.OwnerType == typeof(Links) && property.PropertyType == type,
            $"Attached property {name} changed.");

    private static void Check(bool success, string message)
    {
        if (!success)
            throw new InvalidOperationException(message);
    }
}
