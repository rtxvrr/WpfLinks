// SPDX-License-Identifier: MPL-2.0
using System.Windows.Media;
using Xunit;

namespace WpfLinks.Tests;

public sealed class ComparisonTests
{
    [Fact]
    public void ComparesPortsDirectionAndAnonymousMultiplicityWithoutStyling()
    {
        var first = new Link("a", "b").WithPorts("out", "one").WithId("stable");
        var second = first with { TargetPort = "two" };
        var anonymous = first.WithId(null);
        var original = new[] { first, anonymous, anonymous with { } };
        var next = new[] { anonymous with { Color = Colors.Green }, second };
        var delta = LinkComparison.Compare(original, next);
        Assert.Equal(2, delta.Count);
        Assert.Equal(LinkChange.Reconnected, delta[0].Change);
        Assert.Same(first, delta[0].Before);
        Assert.Same(second, delta[0].After);
        Assert.Same(original[2], delta[1].Before);
        Assert.Equal(3, LinkComparison.Compare(original, next, false).Count);
        Assert.Equal(2, LinkComparison.Compare([new Link("a", "b")], [new Link("b", "a")]).Count);
        Assert.Empty(LinkComparison.Compare(original, original.Reverse().Select(x => x with { Thickness = 4 })));
        Assert.Throws<ArgumentException>(() => LinkComparison.Compare(original, [first, second]));
        Assert.Throws<ArgumentException>(() => LinkComparison.Compare([first, second], next));
    }
}
