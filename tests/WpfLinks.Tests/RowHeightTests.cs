// SPDX-License-Identifier: MPL-2.0
using Xunit;

namespace WpfLinks.Tests;

public sealed class RowHeightTests
{
    [Fact]
    public void UpdatesFiftyThousandOffsetsWithoutTouchingContainers()
    {
        var index = new RowHeightIndex(50000, 42);
        var heights = Enumerable.Repeat(42.0, index.Count).ToArray();
        var random = new Random(2319);
        for (int i = 0; i < 12000; i++)
        {
            int row = random.Next(index.Count);
            index[row] = heights[row] = random.Next(40, 1000) * .25;
        }
        double sum = 0;
        for (int i = 0; i < index.Count; i++)
        {
            Assert.Equal(sum, index.Offset(i));
            Assert.Equal(i, index.Find(sum));
            sum += heights[i];
            Assert.Equal(i, index.Find(sum - .01));
        }
        Assert.Equal(sum, index.Offset(index.Count));
        Assert.Equal(index.Count, index.Find(sum));
        Assert.Equal(0, new RowHeightIndex(0, 40).Find(12));
        Assert.Throws<ArgumentOutOfRangeException>(() => index[0] = 0);
        Assert.Throws<ArgumentOutOfRangeException>(() => index[0] = double.NaN);
        Assert.Throws<ArgumentOutOfRangeException>(() => index.Find(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => index.Offset(index.Count + 1));
    }
}
