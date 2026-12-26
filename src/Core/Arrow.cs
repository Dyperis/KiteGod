using System;

namespace KiteGod.Core;

/// <summary>The player's homing arrow. (X, Y) is its tip, and it only ever hits its target.</summary>
public class Arrow
{
    private readonly double _speed;
    private readonly Hitbox _hitbox;

    public double X { get; private set; }
    public double Y { get; private set; }
    public Enemy Target { get; }
    public double Damage { get; }

    public Arrow(double x, double y, double speed, Enemy target, double damage)
    {
        X = x;
        Y = y;
        _speed = speed;
        Target = target;
        Damage = damage;
        _hitbox = new Hitbox(x, y, 8.0, 8.0);
    }

    public void Update(double dt)
    {
        double dx = Target.X - X;
        double dy = Target.Y - Y;
        double distance = Math.Sqrt(dx * dx + dy * dy);
        if (distance <= 0)
        {
            return;
        }
        double step = Math.Min(_speed * dt, distance);
        X += dx / distance * step;
        Y += dy / distance * step;
        _hitbox.SetCenter(X, Y);
    }

    public bool HasHit() => _hitbox.Overlaps(Target.Hitbox);
}
