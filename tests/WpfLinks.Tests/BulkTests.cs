// SPDX-License-Identifier: MPL-2.0
using Xunit;

namespace WpfLinks.Tests;

public sealed class BulkTests
{
    [Fact]
    public void ReservesOnlyValidPairsInSourceOrder()
    {
        var original = new Link("a", "bus").WithId("a");
        var current = new[] { original };
        var accepted = new Link("c", "bus").WithId("c");
        var plan = new LinkBatch(current, [new Link("bus", "a"), new Link("b", "bus"), accepted,
            accepted with { }, new Link("d", "bus"), new Link("e", "aux").WithId("c")],
            rules: (id, _) => id == "bus" ? new PortRule(capacity: 2) : null,
            validate: link => link.Source == "b" ? LinkValidation.Reject("locked", "Locked.") : LinkValidation.Allowed);
        Assert.Equal(1, plan.Valid);
        Assert.Equal(3, plan.Duplicates);
        Assert.Equal(2, plan.Rejected);
        Assert.Equal("capacity", plan.Items[4].Result.Code);
        Assert.Same(original, Assert.Single(plan.Result(false)));
        Assert.Same(accepted, plan.Result(true)[1]);
        Assert.True(plan.Matches(current));
        Assert.False(plan.Matches([original with { }]));
        Assert.False(plan.Matches([original, accepted]));
        Assert.Same(original, Assert.Single(current));
    }

    [Fact]
    public void PreventsEvictionAndCountsParallelInstances()
    {
        var link = new Link("a", "b");
        var plan = new LinkBatch([link], [new Link("c", "b")], rules: (id, _) =>
            id == "b" ? new PortRule(capacity: 1, overflow: PortOverflow.Replace) : null);
        Assert.Equal("would-replace", Assert.Single(plan.Items).Result.Code);
        var parallel = new LinkBatch([link], [link, link with { }, link with { }], LinkUniqueness.Parallel);
        Assert.Equal(2, parallel.Valid);
        Assert.Equal(1, parallel.Duplicates);
        Assert.Equal(3, parallel.Result(true).Count);
    }
}
