// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows;

namespace WpfLinks.Experimental;

/// <summary>Outcome of a bounded orthogonal search.</summary>
public enum ObstacleStatus
{
    /// <summary>A complete path was found.</summary>
    Found,
    /// <summary>No free path connects the two ports inside the host.</summary>
    Blocked,
    /// <summary>The configured search budget expired.</summary>
    TimedOut,
    /// <summary>The caller withdrew the request.</summary>
    Cancelled,
    /// <summary>The supplied coordinates were invalid or more than 64 obstacles were supplied.</summary>
    Invalid
}

/// <summary>Only a successful search returns vertices. The end attachments are implicit.</summary>
public sealed class ObstaclePath
{
    internal ObstaclePath(ObstacleStatus status, List<Point>? points = null)
    {
        Status = status;
        Points = (points ?? []).AsReadOnly();
    }

    /// <summary>Gets the search outcome.</summary>
    public ObstacleStatus Status { get; }

    /// <summary>Gets intermediate points in the order expected by <see cref="RouteBuilder"/>.</summary>
    public ReadOnlyCollection<Point> Points { get; }
}

/// <summary>Routes between two port positions on a grid of padded rectangle edges.</summary>
public static class ObstacleRouter
{
    /// <summary>Searches a snapshot of at most 64 rectangles. Call on a worker for interactive applications.</summary>
    /// <remarks>Pass a small nonblocking cancellation check. The budget is cooperative, checked during setup and at each expansion.</remarks>
    public static ObstaclePath Find(RouteRequest request, IList<Rect> obstacles, TimeSpan budget,
        Func<bool>? cancelled = null)
    {
        var clock = Stopwatch.StartNew();
        var area = request.Bounds;
        if (!Valid(area) || !area.Contains(request.Start) || !area.Contains(request.End) ||
            request.Start == request.End || !Compatibility.IsFinite(request.Clearance) || request.Clearance < 0 ||
            obstacles == null || obstacles.Count > 64)
            return new(ObstacleStatus.Invalid);
        var xs = new List<double> { area.Left, area.Right, request.Start.X, request.End.X };
        var ys = new List<double> { area.Top, area.Bottom, request.Start.Y, request.End.Y };
        AddExit(request.Start, request.StartOutward);
        AddExit(request.End, request.EndOutward);
        var walls = new List<Rect>(obstacles.Count);
        for (int i = 0; i < obstacles.Count; i++)
        {
            if (Stop() is { } stop)
                return new(stop);
            var wall = obstacles[i];
            if (!Valid(wall))
                return new(ObstacleStatus.Invalid);
            // Paths may run on a grid edge. Leave half a DIP outside the requested exclusion.
            wall.Inflate(request.Clearance + .5, request.Clearance + .5);
            if (!Valid(wall))
                return new(ObstacleStatus.Invalid);
            if (!wall.IntersectsWith(area))
                continue;
            walls.Add(wall);
            if (wall.Left > area.Left)
                xs.Add(wall.Left);
            if (wall.Right < area.Right)
                xs.Add(wall.Right);
            if (wall.Top > area.Top)
                ys.Add(wall.Top);
            if (wall.Bottom < area.Bottom)
                ys.Add(wall.Bottom);
        }
        if (Stop() is { } early)
            return new(early);
        if (!Free(request.Start) || !Free(request.End))
            return new(ObstacleStatus.Blocked);

        var x = xs.Distinct().OrderBy(v => v).ToArray();
        var y = ys.Distinct().OrderBy(v => v).ToArray();
        // Keep separate arrival costs for horizontal and vertical steps. Otherwise a cheaper
        // prefix with a different last turn can hide the best path to the destination.
        int source = Array.IndexOf(y, request.Start.Y) * x.Length + Array.IndexOf(x, request.Start.X);
        var queue = new SortedDictionary<Rank, int>();
        var costs = new double[x.Length * y.Length * 2];
        var previous = new int[costs.Length];
        for (int i = 0; i < costs.Length; i++)
            costs[i] = double.PositiveInfinity;
        for (int direction = 0; direction < 2; direction++)
        {
            int state = source * 2 + direction;
            costs[state] = 0;
            previous[state] = -1;
            queue.Add(new(0, state), state);
        }
        while (queue.Count != 0)
        {
            if (Stop() is { } stop)
                return new(stop);
            var first = queue.First();
            queue.Remove(first.Key);
            int state = first.Value;
            var here = Position(state);
            if (here == request.End)
                return Finish(state);
            int column = state / 2 % x.Length, row = state / 2 / x.Length;
            if (column > 0) Visit(column - 1, row, 0);
            if (column + 1 < x.Length) Visit(column + 1, row, 0);
            if (row > 0) Visit(column, row - 1, 1);
            if (row + 1 < y.Length) Visit(column, row + 1, 1);

            void Visit(int col, int line, int direction)
            {
                int next = (line * x.Length + col) * 2 + direction;
                var point = new Point(x[col], y[line]);
                var move = point - here;
                double amount = costs[state] + Math.Abs(move.X) + Math.Abs(move.Y) +
                    (state % 2 == direction ? 0 : 12);
                // Prefer a perpendicular exit without declaring a tight but usable corridor blocked.
                if (here == request.Start && move * request.StartOutward <= 0)
                    amount += 80;
                if (point == request.End && move * request.EndOutward >= 0)
                    amount += 80;
                // Between adjacent grid lines there is no wall boundary. One interior sample suffices.
                if (amount >= costs[next] || !Free(here + move * .5))
                    return;
                double remaining = Math.Abs(point.X - request.End.X) + Math.Abs(point.Y - request.End.Y);
                if (!double.IsInfinity(costs[next]))
                    queue.Remove(new(costs[next] + remaining, next));
                previous[next] = state;
                costs[next] = amount;
                queue.Add(new(amount + remaining, next), next);
            }
        }
        return new(Stop() ?? ObstacleStatus.Blocked);

        ObstacleStatus? Stop() => cancelled?.Invoke() == true ? ObstacleStatus.Cancelled :
            clock.Elapsed >= budget ? ObstacleStatus.TimedOut : null;

        void AddExit(Point port, Vector normal)
        {
            var tip = port + normal * Math.Max(10, request.Clearance);
            if (area.Contains(tip))
            {
                xs.Add(tip.X);
                ys.Add(tip.Y);
            }
        }

        bool Free(Point point)
        {
            foreach (var wall in walls)
                if (point.X > wall.Left && point.X < wall.Right && point.Y > wall.Top && point.Y < wall.Bottom)
                    return false;
            return true;
        }

        Point Position(int state) => new(x[state / 2 % x.Length], y[state / 2 / x.Length]);

        ObstaclePath Finish(int state)
        {
            var bends = new List<Point>();
            for (int last = previous[state]; previous[last] != -1; state = last, last = previous[last])
                if (state % 2 != last % 2)
                    bends.Add(Position(last));
            bends.Reverse();
            return Stop() is { } stop ? new(stop) : new(ObstacleStatus.Found, bends);
        }
    }

    private static bool Valid(Rect area) => !area.IsEmpty && Compatibility.IsFinite(area.Left) &&
        Compatibility.IsFinite(area.Right) && Compatibility.IsFinite(area.Top) && Compatibility.IsFinite(area.Bottom);

    private readonly record struct Rank(double Cost, int State) : IComparable<Rank>
    {
        public int CompareTo(Rank other) => Cost != other.Cost ? Cost.CompareTo(other.Cost) : State.CompareTo(other.State);
    }
}
