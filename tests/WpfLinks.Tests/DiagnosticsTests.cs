// SPDX-License-Identifier: MPL-2.0
using System.Windows.Controls;
using WpfLinks.Experimental;
using Xunit;

namespace WpfLinks.Tests;

public partial class WindowTests
{
    [Fact]
    public Task RuntimeDiagnosticsRespectNestedHostBoundaries() => WithWindow(decorator =>
    {
        var root = new StackPanel();
        var outer = new Canvas { Name = "Outer" };
        var inner = new Canvas { Name = "Inner" };
        root.Children.Add(outer);
        outer.Children.Add(inner);
        var hostless = new Border();
        Links.SetId(hostless, "orphan");
        root.Children.Add(hostless);
        var outgoing = new Border();
        var incoming = new Border();
        Place(outer, outgoing, "a", 0, 0);
        Place(outer, incoming, "b", 50, 0);
        Place(inner, new Border(), "a", 0, 0);
        Links.SetConnections(inner, []);
        Links.SetConnections(outer, [new Link("a", "b").WithPorts("send", "receive")]);
        Links.SetPorts(outgoing, [new Port { Id = "send", DataType = "image" }]);
        Links.SetPorts(incoming, [new Port { Id = "receive", DataType = "sound" }]);
        decorator.Child = root;
        _ = GetAdorner(outer);
        var results = LinkDiagnostics.Inspect(root);
        Assert.Equal(2, results.Count);
        Assert.Contains(results, issue => issue.Code == "WL003" && issue.Message.Contains("orphan"));
        Assert.Contains(results, issue => issue.Code == "WL002" && issue.Message.Contains("Outer"));
        Links.SetPortRules(outer, (_, _) => new PortRule(type: "sound"));
        Assert.Empty(LinkDiagnostics.Inspect(outer));
        Assert.Empty(LinkDiagnostics.Inspect(incoming));
        var duplicate = new Border();
        Place(inner, duplicate, "a", 0, 0);
        var problem = Assert.Single(LinkDiagnostics.Inspect(outer));
        Assert.Equal("WL001", problem.Code);
        Assert.Contains("Inner", problem.Message);
        Links.SetId(duplicate, "another");
        Links.SetPorts(duplicate, [new Port { Id = "same" }, new Port { Id = "same" }]);
        Assert.Equal("WL004", Assert.Single(LinkDiagnostics.Inspect(outer)).Code);
        Links.SetPorts(duplicate, null);
        Assert.Empty(LinkDiagnostics.Inspect(outer));
    });
}
