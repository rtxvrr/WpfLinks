// SPDX-License-Identifier: MPL-2.0
namespace WpfLinks.Demo;

internal static class StressData
{
    private const int GroupCount = 100;
    private const int GroupSize = 25;
    private const int LinkCount = 200;
    private const int InitialRows = 6;

    internal static IReadOnlyList<Group> Build(bool destination)
    {
        var groups = new Group[GroupCount];
        for (var group = 0; group < groups.Length; group++)
        {
            var children = new Entry[GroupSize];
            for (var row = 0; row < children.Length; row++)
            {
                var number = group * GroupSize + row + 1;
                children[row] = destination
                    ? new Output($"Output {number}", "\uE7F4")
                    : new Feed($"Feed {number}", "\uE714");
            }

            var name = destination ? $"Hub {group + 1}" : $"Rack {group + 1}";
            groups[group] = new Group(name, destination, children) { IsFlat = true };
        }
        return groups;
    }

    internal static Link[] Generate(IReadOnlyList<Group> sources, IReadOnlyList<Group> destinations,
        int seed, bool dense)
    {
        var groupLimit = dense ? 5 : GroupCount;
        var feeds = sources.Take(groupLimit).SelectMany(group => group.Children).ToArray();
        var outputs = destinations.Take(groupLimit).SelectMany(group => group.Children).ToArray();
        var random = new Random(seed);
        var pairs = new HashSet<(int Source, int Target)>();
        var links = new List<Link>(LinkCount);

        void Add(int source, int target)
        {
            if (pairs.Add((source, target)))
            {
                links.Add(new Link(feeds[source].Id, outputs[target].Id)
                {
                    SourcePort = "Out",
                    TargetPort = "In"
                });
            }
        }

        // Give every initial row a visible route, then connect a few to distant groups.
        var left = Enumerable.Range(0, InitialRows).ToArray();
        var right = Enumerable.Range(0, InitialRows).ToArray();
        random.Shuffle(left);
        random.Shuffle(right);
        for (var row = 0; row < InitialRows; row++)
            Add(left[row], right[row]);

        for (var row = 0; row < 3; row++)
        {
            Add(left[row], random.Next(2 * GroupSize, outputs.Length));
            Add(random.Next(2 * GroupSize, feeds.Length), right[row]);
        }

        while (links.Count < LinkCount)
            Add(random.Next(feeds.Length), random.Next(outputs.Length));

        return links.ToArray();
    }
}
