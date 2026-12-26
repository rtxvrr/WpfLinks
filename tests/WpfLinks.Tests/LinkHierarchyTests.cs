// SPDX-License-Identifier: MPL-2.0
using Xunit;

namespace WpfLinks.Tests;

public class LinkHierarchyTests
{
    [Theory]
    [InlineData(false, false, "leaf", "out")]
    [InlineData(true, false, "inner", "input")]
    [InlineData(false, true, "outer", "bus")]
    [InlineData(true, true, "outer", "bus")]
    public void UsesTheOutermostCollapsedAncestorsPort(
        bool inner, bool outer, string expectedId, string expectedPort)
    {
        var hierarchy = new LinkHierarchy();
        hierarchy.Reset([
            new("leaf", "inner", "input"),
            new("inner", "missing", "unused"),
            new("missing", "outer", "bus")
        ]);
        var original = new EndpointKey("leaf", "out");
        var result = hierarchy.Resolve(original, id => id == "inner" ? inner : id == "outer" && outer);
        Assert.Equal(new EndpointKey(expectedId, expectedPort), result);
    }

    [Fact]
    public void ReplacesThePortAndReadsCollapseStateOnEachResolution()
    {
        var hierarchy = new LinkHierarchy();
        hierarchy.Reset([new("leaf", "group")]);
        var original = new EndpointKey("leaf", "out");
        Assert.Equal(new EndpointKey("group", null), hierarchy.Resolve(original, _ => true));
        Assert.Equal(original, hierarchy.Resolve(original, _ => false));
        hierarchy.Reset(null);
        Assert.Equal(original, hierarchy.Resolve(original, _ => true));
    }

    [Fact]
    public void RejectsOnlyPathsThatReachACycleOrAmbiguousParent()
    {
        var hierarchy = new LinkHierarchy();
        hierarchy.Reset([
            new("leaf", "a"), new("a", "b"), new("b", "a"),
            new("self", "self"),
            new("same", "x"), new("same", "x"),
            new("different", "x"), new("different", "y"),
            new("other", "x")
        ]);
        foreach (var id in new[] { "leaf", "self", "same", "different" })
            Assert.Null(hierarchy.Resolve(new(id, null), _ => true));

        Assert.Equal(new EndpointKey("x", null), hierarchy.Resolve(new("other", null), _ => true));
        Assert.Equal(new EndpointKey("A", null), hierarchy.Resolve(new("A", null), _ => true));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void RejectsBlankIdsAndPorts(string blank)
    {
        var hierarchy = new LinkHierarchy();
        hierarchy.Reset([new("leaf", "group"), new("group", blank), new("other", "root", blank)]);
        Assert.Null(hierarchy.Resolve(new("leaf", null), _ => true));
        Assert.Null(hierarchy.Resolve(new("other", null), _ => false));
        Assert.Null(hierarchy.Resolve(new(blank, null), _ => false));
        Assert.Null(hierarchy.Resolve(new("root", blank), _ => false));
    }

    [Fact]
    public void TraversesDeepChainsWithoutRecursion()
    {
        const int depth = 50_000;
        var hierarchy = new LinkHierarchy();
        hierarchy.Reset(Enumerable.Range(0, depth).Select(i => new LinkParent(i.ToString(), (i + 1).ToString())));
        Assert.Equal(new EndpointKey(depth.ToString(), null), hierarchy.Resolve(new("0", null), _ => true));
    }
}
