using KiteGod.Core;
using Xunit;
using static KiteGod.Tests.TestHelpers;

namespace KiteGod.Tests;

public class PathfindingTests
{
    // ---- Pathfinder: routing rules. ----

    // A wall block between start and goal forces the route over or under it;
    // no tile of the returned path may sit inside the wall rectangle.
    [Fact]
    public void PathfinderRoutesAroundAWall()
    {
        GameMap map = GameMap.FromText(new string[] {
                ".......",
                ".####..",
                ".####..",
                ".####..",
                "......." });
        List<(int Row, int Col)> path = Pathfinder.FindPath(map, 2, 0, 2, 6);
        Assert.False(path.Count == 0, "open ground exists above and below the wall");
        Assert.Equal((2, 0), path[0]); // route starts at the start tile
        Assert.Equal((2, 6), path[path.Count - 1]); // route ends at the goal tile
        for (int i = 1; i < path.Count; i++)
        {
            (int Row, int Col) a = path[i - 1];
            (int Row, int Col) b = path[i];
            Assert.Equal(1, Math.Max(Math.Abs(a.Row - b.Row), Math.Abs(a.Col - b.Col))); // consecutive tiles must be adjacent
        }
        for (int i = 0; i < path.Count; i++)
        {
            (int Row, int Col) tile = path[i];
            bool insideWallBlock = tile.Row >= 1 && tile.Row <= 3
                    && tile.Col >= 1 && tile.Col <= 4;
            Assert.False(insideWallBlock, "the route must go around the wall, not through it");
        }
    }

    // Start and goal on the same tile: the path is exactly that one tile.
    [Fact]
    public void SameStartAndGoalYieldsOneTilePath()
    {
        GameMap map = GameMap.FromText(new string[] { ".....", ".....", "....." });
        List<(int Row, int Col)> path = Pathfinder.FindPath(map, 1, 2, 1, 2);
        Assert.Single(path); // a path to your own tile is just that tile
        Assert.Equal((1, 2), path[0]);
    }

    [Fact]
    public void WallGoalYieldsEmptyPath()
    {
        GameMap map = GameMap.FromText(new string[] { "...", ".#.", "..." });
        Assert.True(Pathfinder.FindPath(map, 0, 0, 1, 1).Count == 0, "a goal on a wall tile is not a destination");
    }

    // A goal tile ringed by walls on all eight sides is unreachable.
    [Fact]
    public void EnclosedGoalYieldsEmptyPath()
    {
        GameMap map = GameMap.FromText(new string[] {
                ".....",
                ".###.",
                ".#.#.",
                ".###.",
                "....." });
        Assert.True(Pathfinder.FindPath(map, 0, 0, 2, 2).Count == 0, "a goal sealed behind walls cannot be reached");
    }

    // Diagonal moves may not squeeze between two walls meeting at a corner:
    // for every diagonal step, both orthogonal side tiles must be open.
    [Fact]
    public void PathfinderNeverCutsWallCorners()
    {
        GameMap map = GameMap.FromText(new string[] { "#..", ".#.", "...", "..." });
        List<(int Row, int Col)> path = Pathfinder.FindPath(map, 1, 0, 0, 1);
        Assert.False(path.Count == 0, "a way around the pinched corner must exist");
        for (int i = 1; i < path.Count; i++)
        {
            (int Row, int Col) a = path[i - 1];
            (int Row, int Col) b = path[i];
            if (a.Row != b.Row && a.Col != b.Col)
            {
                Assert.NotEqual(TileType.Wall, map.GetTile(a.Row, b.Col)); // a diagonal step may not cut a wall corner
                Assert.NotEqual(TileType.Wall, map.GetTile(b.Row, a.Col)); // a diagonal step may not cut a wall corner
            }
        }
    }

    // A 48x48 footprint covers two tile rows; a one-tile-tall gap in a wall
    // barrier leaves no legal 2x2 stand, so the barrier cannot be crossed.
    [Fact]
    public void WideBoxCannotPassOneTileGap()
    {
        GameMap map = GameMap.FromText(new string[] { "...#...", ".......", "...#..." });
        Hitbox actor = BoxAtTileCenter(1, 1, 48, 48);
        List<Point> path = Pathfinder.FindPath(map, actor, 176.0, 48.0);
        Assert.True(path.Count == 0, "a 48x48 box needs two free rows at the barrier; the gap is one tile tall");
    }

    // The same gap admits a 24x30 (single-tile) footprint.
    [Fact]
    public void SmallBoxPassesOneTileGap()
    {
        GameMap map = GameMap.FromText(new string[] { "...#...", ".......", "...#..." });
        Hitbox actor = BoxAtTileCenter(1, 1, 24, 30);
        List<Point> path = Pathfinder.FindPath(map, actor, 176.0, 48.0);
        Assert.False(path.Count == 0, "a 24x30 box fits through the single-tile gap");
        AssertNear(actor.CenterX, path[0].X, 0.001); // the first waypoint is the actor's current center
        AssertNear(actor.CenterY, path[0].Y, 0.001);
        Point last = path[path.Count - 1];
        AssertNear(176.0, last.X, 0.001); // the route ends exactly on the goal point
        AssertNear(48.0, last.Y, 0.001); // the route ends exactly on the goal point
    }

    // ---- PathFollower: waypoint following. ----

    // Moves straight toward a point at constant speed and snaps to it when the
    // rest of the way fits in one step.
    private sealed class TestMover : IMover
    {
        private readonly double _speed;

        public double X { get; private set; }
        public double Y { get; private set; }
        public Hitbox Hitbox { get; }

        public TestMover(double x, double y, double speed, double width, double height)
        {
            X = x;
            Y = y;
            _speed = speed;
            Hitbox = new Hitbox(x, y, width, height);
        }

        public bool MoveTowards(double targetX, double targetY, double dt)
        {
            double dx = targetX - X;
            double dy = targetY - Y;
            double distance = Math.Sqrt(dx * dx + dy * dy);
            double step = _speed * dt;
            if (distance <= Math.Max(step, 0.5))
            {
                SetPosition(targetX, targetY);
                return false;
            }
            SetPosition(X + dx / distance * step, Y + dy / distance * step);
            return true;
        }

        public void SetPosition(double x, double y)
        {
            X = x;
            Y = y;
            Hitbox.SetCenter(x, y);
        }
    }

    // Given a goal, the follower drives the mover around a wall barrier and
    // clears the goal once the mover arrives.
    [Fact]
    public void FollowerReachesGoalAroundWall()
    {
        GameMap map = GameMap.FromText(new string[] {
                ".......",
                "...#...",
                "...#...",
                "...#...",
                "......." });
        TestMover mover = new TestMover(48.0, 80.0, 200.0, 24.0, 30.0);
        PathFollower follower = new PathFollower();
        follower.SetGoal(176.0, 80.0);
        for (int i = 0; i < 2000 && follower.HasGoal; i++)
        {
            follower.Update(map, mover, 0.02);
        }
        Assert.False(follower.HasGoal, "the route finishes and the goal is cleared");
        AssertNear(176.0, mover.X, 1.0); // the mover arrives at the goal x
        AssertNear(80.0, mover.Y, 1.0); // the mover arrives at the goal y
    }

    // With no goal set there is no path to follow: update must leave the
    // mover untouched.
    [Fact]
    public void FollowerWithoutGoalDoesNotMoveMover()
    {
        GameMap map = GameMap.FromText(new string[] { ".......", ".......", "......." });
        TestMover mover = new TestMover(48.0, 48.0, 200.0, 24.0, 30.0);
        PathFollower follower = new PathFollower();
        for (int i = 0; i < 100; i++)
        {
            follower.Update(map, mover, 0.02);
        }
        Assert.False(follower.HasGoal, "no goal was ever set");
        AssertNear(48.0, mover.X, 0.0001); // an empty path must not move the mover
        AssertNear(48.0, mover.Y, 0.0001); // an empty path must not move the mover
    }
}
