// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using WpfLinks.Experimental;
using Xunit;

namespace WpfLinks.Tests;

public class ObstacleTests
{
    private static readonly RouteRequest Maze = new(new(15, 70), new(1, 0), new(385, 70), new(-1, 0),
        new(0, 0, 400, 140), 8, 0, 1);
    private static readonly TimeSpan Budget = TimeSpan.FromSeconds(1);

    [Fact]
    public void EverySegmentClearsPaddedWallsInBothDirections()
    {
        Rect[] walls = [new(60, 0, 30, 95), new(147, 50, 25, 90), new(216, 0, 36, 90), new(300, 40, 15, 100)];
        foreach (var request in new[] { Maze, Maze with { Start = Maze.End, End = Maze.Start } })
        {
            var answer = ObstacleRouter.Find(request, walls, Budget);
            Assert.Equal(ObstacleStatus.Found, answer.Status);
            Assert.True(answer.Points.Count >= 4);
            var prior = request.Start;
            foreach (var point in answer.Points.Append(request.End))
            {
                Assert.True(request.Bounds.Contains(point));
                Assert.True((point.X == prior.X) != (point.Y == prior.Y));
                foreach (var obstacle in walls)
                    Assert.False(Rect.Inflate(obstacle, request.Clearance, request.Clearance).IntersectsWith(new Rect(prior, point)));
                prior = point;
            }
        }
        var same = ObstacleRouter.Find(Maze, walls, Budget);
        Assert.Equal(same.Points.ToArray(), ObstacleRouter.Find(Maze, walls.Reverse().ToArray(), Budget).Points.ToArray());
    }

    [Fact]
    public void DistinguishesCancellationAndTimeoutFromBlockedCorridors()
    {
        Rect[] blocked = [new(100, 0, 50, 75), new(134, 67, 25, 73)];
        var result = ObstacleRouter.Find(Maze, blocked, Budget);
        Assert.Equal(ObstacleStatus.Blocked, result.Status);
        Assert.Empty(result.Points);
        Assert.Equal(ObstacleStatus.Blocked, ObstacleRouter.Find(Maze, [new(13, 69, 3, 5)], Budget).Status);
        Assert.Equal(ObstacleStatus.TimedOut, ObstacleRouter.Find(Maze, blocked, TimeSpan.Zero).Status);
        int checks = 0;
        Assert.Equal(ObstacleStatus.Cancelled, ObstacleRouter.Find(Maze, blocked, Budget, () => ++checks > 5).Status);
        Assert.Equal(ObstacleStatus.Invalid, ObstacleRouter.Find(Maze, [Rect.Empty], Budget).Status);
        Assert.Equal(ObstacleStatus.Invalid, ObstacleRouter.Find(Maze, new Rect[65], Budget).Status);
        var direct = ObstacleRouter.Find(Maze, [], Budget);
        Assert.Equal(ObstacleStatus.Found, direct.Status);
        Assert.Empty(direct.Points);
    }
}
