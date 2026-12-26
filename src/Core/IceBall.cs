using System;
using System.Collections.Generic;

namespace KiteGod.Core;

/// <summary>
/// A ranged enemy's projectile. Its route is planned once when thrown and never
/// changes, so the player can dodge it.
/// </summary>
public class IceBall
{
    private const double ArriveDistance = 1.0;
    private const double MaxLifetime = 5.0;

    private readonly double _speed;
    private readonly Player _target;
    private readonly Hitbox _hitbox;
    private readonly List<Point> _waypoints = new();
    private int _index;
    private double _age;

    public double X { get; private set; }
    public double Y { get; private set; }
    public double Damage { get; }

    public IceBall(double x, double y, double speed, Player target, double damage, GameMap map)
    {
        X = x;
        Y = y;
        _speed = speed;
        _target = target;
        Damage = damage;
        _hitbox = new Hitbox(x, y, 10.0, 10.0);

        List<Point> found = Pathfinder.FindPath(map, _hitbox, target.X, target.Y);
        for (int i = 1; i < found.Count; i++)
        {
            _waypoints.Add(found[i]);
        }
        if (_waypoints.Count == 0)
        {
            _waypoints.Add(new Point(target.X, target.Y));
        }
    }

    private bool IsFinished => _index >= _waypoints.Count;

    /// <summary>True when it reached the end of its route or got too old.</summary>
    public bool ShouldExpire => IsFinished || _age >= MaxLifetime;

    public void Update(double dt)
    {
        _age += dt;
        if (IsFinished)
        {
            return;
        }
        Point waypoint = _waypoints[_index];
        double dx = waypoint.X - X;
        double dy = waypoint.Y - Y;
        double distance = Math.Sqrt(dx * dx + dy * dy);
        if (distance <= ArriveDistance)
        {
            X = waypoint.X;
            Y = waypoint.Y;
            _index++;
        }
        else
        {
            double step = Math.Min(_speed * dt, distance);
            X += dx / distance * step;
            Y += dy / distance * step;
        }
        _hitbox.SetCenter(X, Y);
    }

    public bool HasHit() => _hitbox.Overlaps(_target.Hitbox);
}
