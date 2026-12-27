// SPDX-License-Identifier: MPL-2.0
namespace WpfLinks;

/// <summary>Maintains measured row heights and estimated offsets for a virtualized list in layout order.</summary>
/// <remarks>Rebuild the index when the data order or wrapping width changes.
/// Measurements and prefix queries take logarithmic time and allocate no containers.</remarks>
public sealed class RowHeightIndex
{
    private readonly double[] heights;
    private readonly double[] sums;

    /// <summary>Initializes every row to the supplied positive estimated height in DIPs.</summary>
    public RowHeightIndex(int count, double estimate)
    {
        if (count < 0 || count == int.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(count));
        CheckHeight(estimate);
        heights = new double[count];
        sums = new double[count + 1];
        for (int i = 1; i <= count; i++)
        {
            heights[i - 1] = estimate;
            sums[i] = estimate * (i & -i);
        }
    }

    /// <summary>Gets the fixed number of rows.</summary>
    public int Count => heights.Length;

    /// <summary>Gets or sets the estimated or measured height including margins.</summary>
    public double this[int index]
    {
        get => heights[index];
        set
        {
            CheckHeight(value);
            double change = value - heights[index];
            if (change == 0)
                return;
            heights[index] = value;
            for (int i = index + 1; i <= Count && i > 0; i += i & -i)
                sums[i] += change;
        }
    }

    /// <summary>Returns the offset of a row's top. Pass Count for the total extent.</summary>
    public double Offset(int index)
    {
        if (index < 0 || index > Count)
            throw new ArgumentOutOfRangeException(nameof(index));
        double sum = 0;
        for (int i = index; i > 0; i -= i & -i)
            sum += sums[i];
        return sum;
    }

    /// <summary>Gets the index containing a nonnegative offset, or Count past the last row.</summary>
    public int Find(double offset)
    {
        if (offset < 0 || !Compatibility.IsFinite(offset))
            throw new ArgumentOutOfRangeException(nameof(offset));
        int bit = 1;
        while (bit <= Count / 2)
            bit *= 2;
        int index = 0;
        for (; bit > 0; bit /= 2)
        {
            int next = index + bit;
            if (next <= Count && sums[next] <= offset)
            {
                offset -= sums[next];
                index = next;
            }
        }
        return index;
    }

    private static void CheckHeight(double height)
    {
        if (!Compatibility.IsFinite(height) || height <= 0)
            throw new ArgumentOutOfRangeException(nameof(height));
    }
}
