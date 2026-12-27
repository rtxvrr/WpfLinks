// SPDX-License-Identifier: MPL-2.0
using Xunit;

namespace WpfLinks.Tests;

public sealed class ApprovalTests
{
    [Fact]
    public void ConsumesOnlyTheLatestMatchingReply()
    {
        var gate = new LinkApprovals();
        var link = new Link("source", "target").WithPorts("out", "in");
        var old = gate.Begin(link, 2);
        var next = gate.Begin(link, 2);
        Assert.NotEqual(old.Operation, next.Operation);
        Assert.Null(gate.Complete(old.Operation, true, 2, _ => true));
        Assert.Same(next, gate.Pending);
        Assert.Same(link, gate.Complete(next.Operation, true, 2, _ => true));
        Assert.Null(gate.Complete(next.Operation, true, 2, _ => true));
        Assert.Null(gate.Complete(gate.Begin(link, 2).Operation, true, 2, x => x.Port != "in"));
        Assert.Null(gate.Complete(gate.Begin(link, 2).Operation, true, 3, _ => true));
        Assert.Null(gate.Complete(gate.Begin(link, 2).Operation, false, 2, _ => true));
        var last = gate.Begin(link, 2);
        gate.Cancel();
        Assert.Null(gate.Complete(last.Operation, true, 2, _ => true));
    }

    [Fact]
    public void KeepsNewerRequestIfTheEndpointCheckReenters()
    {
        var gate = new LinkApprovals();
        var first = gate.Begin(new Link("a", "b"), 5);
        var second = new Link("a", "c");
        Assert.Null(gate.Complete(first.Operation, true, 5, x =>
        {
            if (x.Id == "a")
                gate.Begin(second, 5);
            return true;
        }));
        Assert.Same(second, gate.Pending?.Proposal);
    }
}
