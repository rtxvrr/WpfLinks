// SPDX-License-Identifier: MPL-2.0
using Xunit;

namespace WpfLinks.Tests;

public sealed class SearchTests
{
    [Fact]
    public void SearchesDisplayNamesGroupPortAndBothDirectionsInOrder()
    {
        var video = new Link("c1", "m2").WithPorts("video", "in");
        var audio = new Link("c1", "m2").WithPorts("audio", "in").WithId("patch-17");
        var back = new Link("m2", "c1").WithPorts("out", "monitor");
        Link[] records = [video, audio, back];
        var search = new LinkSearch((id, _) => id == "c1" ? "Камера · Studio A" : "Régie · Room 2");
        Assert.Same(video, Assert.Single(search.Find(records, "камера VIDEO room")));
        Assert.Equal(new[] { video, audio }, search.Find(records, "studio", LinkSearchScope.Source));
        Assert.Same(back, Assert.Single(search.Find(records, "КАМЕРА", LinkSearchScope.Target)));
        Assert.Same(audio, Assert.Single(search.Find(records, "c1 audio", LinkSearchScope.Source)));
        Assert.Same(audio, Assert.Single(search.Find(records, "patch-17 Room", LinkSearchScope.Target)));
        Assert.Empty(search.Find(records, "studio room", LinkSearchScope.Target));
        Assert.Equal(records, search.Find(records, "  "));
    }
}
