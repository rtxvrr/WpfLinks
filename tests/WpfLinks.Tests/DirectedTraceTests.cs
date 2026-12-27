// SPDX-License-Identifier: MPL-2.0
using Xunit;

namespace WpfLinks.Tests;

public sealed class DirectedTraceTests
{
    [Fact]
    public void FollowsEachForwardRecordOnceAtItsEarliestDepth()
    {
        var first = new Link("a", "b").WithPorts("chosen", "in");
        var parallel = first with { };
        var b = new Link("b", "c");
        var back = new Link("c", "a");
        var index = new LinkTrace([back, first, first, new("z", "a"), b, first.WithPorts("other", "in"), parallel]);
        var origin = new LinkAddress("a", "chosen");
        Assert.Empty(index.Follow(origin, 0));
        Assert.Equal(new[] { first, parallel }, index.Follow(origin, 1));
        Assert.Equal(new[] { first, parallel, b, back }, index.Follow(origin, int.MaxValue));
        Assert.Equal(3, index.Follow(new("a"), 1).Count);
        Assert.Throws<ArgumentOutOfRangeException>(() => index.Follow(origin, -1));
    }
}
