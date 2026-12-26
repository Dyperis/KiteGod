using System;
using System.Collections.Generic;

namespace KiteGod.Core;

/// <summary>
/// Walks a mover along an A* route: re-plans every 0.4 s and slides along walls.
/// Used by click-to-move and by every enemy.
/// </summary>
public class PathFollower
{
    // A first waypoint this close is the mover's own tile, so it is skipped.
    private const double BackwardPrune = 20.0;
    private const double ArriveDistance = 0.6;
    // Counted in seconds, not frames. Re-planning more often makes slow movers
    // keep turning back toward their own tile and jitter.
    private const double RecomputeInterval = 0.4;

    private double _goalX;
    private double _goalY;
    private double _cooldown;
    private readonly List<Point> _waypoints = new();
    private int _index;

    public bool HasGoal { get; private set; }

    /// <summary>New goal, planned on the very next update.</summary>
    public void SetGoal(double x, double y)
    {
        SetTarget(x, y);
        _cooldown = 0.0;
    }

    /// <summary>
    /// Moves the goal but keeps the normal re-plan timing. Use this for a goal
    /// that changes every tick, such as a chased player.
    /// </summary>
    public void SetTarget(double x, double y)
    {
        _goalX = x;
        _goalY = y;
        HasGoal = true;
    }

    public void Update(GameMap map, IMover mover, double dt)
    {
        if (!HasGoal)
        {
            return;
        }
        if (_cooldown <= 0)
        {
            RecomputePath(map, mover);
            _cooldown = RecomputeInterval;
        }
        else
        {
            _cooldown -= dt;
        }
        Step(map, mover, dt);
    }

    private void RecomputePath(GameMap map, IMover mover)
    {
        _waypoints.Clear();
        _index = 0;
        List<Point> found = Pathfinder.FindPath(map, mover.Hitbox, _goalX, _goalY);
        for (int i = 1; i < found.Count; i++)
        {
            _waypoints.Add(found[i]);
        }
        if (_waypoints.Count == 0)
        {
            // Unreachable or already there: head straight for the goal.
            _waypoints.Add(new Point(_goalX, _goalY));
        }
        SkipWaypointsBehind(mover.X, mover.Y);
    }

    private void SkipWaypointsBehind(double x, double y)
    {
        while (_index < _waypoints.Count - 1)
        {
            double toX = _waypoints[_index].X - x;
            double toY = _waypoints[_index].Y - y;
            double nextX = _waypoints[_index + 1].X - x;
            double nextY = _waypoints[_index + 1].Y - y;
            bool close = Math.Sqrt(toX * toX + toY * toY) <= BackwardPrune;
            bool behind = toX * nextX + toY * nextY < 0;
            if (!close && !behind)
            {
                break;
            }
            _index++;
        }
    }

    private void Step(GameMap map, IMover mover, double dt)
    {
        if (_index >= _waypoints.Count)
        {
            HasGoal = false;
            return;
        }
        Point waypoint = _waypoints[_index];
        double savedX = mover.X;
        double savedY = mover.Y;

        bool enRoute = mover.MoveTowards(waypoint.X, waypoint.Y, dt);
        if (!map.CollidesWithSolid(mover.Hitbox))
        {
            if (!enRoute)
            {
                AdvanceOrFinish();
            }
            return;
        }

        // The full step hit a wall: undo it and slide along each axis instead.
        mover.SetPosition(savedX, savedY);
        bool movedX = TrySlide(map, mover, waypoint.X, mover.Y, dt);
        bool movedY = TrySlide(map, mover, mover.X, waypoint.Y, dt);
        double dx = mover.X - waypoint.X;
        double dy = mover.Y - waypoint.Y;
        bool arrived = Math.Sqrt(dx * dx + dy * dy) <= ArriveDistance;
        if (arrived || (!movedX && !movedY))
        {
            AdvanceOrFinish();
        }
    }

    private static bool TrySlide(GameMap map, IMover mover, double x, double y, double dt)
    {
        double savedX = mover.X;
        double savedY = mover.Y;
        mover.MoveTowards(x, y, dt);
        if (map.CollidesWithSolid(mover.Hitbox))
        {
            mover.SetPosition(savedX, savedY);
            return false;
        }
        return true;
    }

    private void AdvanceOrFinish()
    {
        _index++;
        if (_index >= _waypoints.Count)
        {
            HasGoal = false;
        }
    }
}
