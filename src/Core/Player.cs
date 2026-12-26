using System;

namespace KiteGod.Core;

/// <summary>The player's position, health, hitbox and walk-animation state.</summary>
public class Player : IMover
{
    public const double BaseSpeed = 250.0;
    public const int WalkFrameCount = 4;

    private const double WalkFps = 10.0;
    private const double ArriveDistance = 0.5;

    private double _frameTimer;

    public double X { get; private set; }
    public double Y { get; private set; }
    public Hitbox Hitbox { get; }
    public int MaxHealth => 100;
    public int Health { get; private set; }
    public bool IsDead => Health <= 0;

    // What the view needs to pick the sprite.
    public bool IsMoving { get; private set; }
    public bool FacesLeft { get; private set; }
    public int WalkFrame { get; private set; }

    public Player(double x, double y)
    {
        X = x;
        Y = y;
        Hitbox = new Hitbox(x, y, 24.0, 30.0);
        Health = MaxHealth;
    }

    public void SetPosition(double x, double y)
    {
        X = x;
        Y = y;
        Hitbox.SetCenter(x, y);
    }

    /// <summary>One keyboard step; each direction is -1, 0 or 1.</summary>
    public void Move(int xChange, int yChange, double dt)
    {
        SetPosition(X + xChange * BaseSpeed * dt, Y + yChange * BaseSpeed * dt);
    }

    public bool MoveTowards(double targetX, double targetY, double dt)
    {
        double dx = targetX - X;
        double dy = targetY - Y;
        double distance = Math.Sqrt(dx * dx + dy * dy);
        if (distance <= ArriveDistance)
        {
            SetPosition(targetX, targetY);
            return false;
        }
        double step = Math.Min(BaseSpeed * dt, distance);
        SetPosition(X + dx / distance * step, Y + dy / distance * step);
        return true;
    }

    public void TakeDamage(double amount)
    {
        if (amount < 0)
        {
            throw new ArgumentException("damage amount must be >= 0");
        }
        Health = Math.Max(0, (int)(Health - amount));
    }

    public void Heal(int amount)
    {
        if (amount < 0)
        {
            throw new ArgumentException("heal amount must be >= 0");
        }
        Health = Math.Min(MaxHealth, Health + amount);
    }

    public void RefillHealth()
    {
        Health = MaxHealth;
    }

    /// <summary>Advances the walk cycle; standing still resets it.</summary>
    public void UpdateAnimation(double dt, bool isMoving, double dx)
    {
        if (dx != 0)
        {
            FacesLeft = dx < 0;
        }
        IsMoving = isMoving;
        if (!isMoving)
        {
            _frameTimer = 0.0;
            WalkFrame = 0;
            return;
        }
        _frameTimer += dt;
        while (_frameTimer >= 1.0 / WalkFps)
        {
            _frameTimer -= 1.0 / WalkFps;
            WalkFrame = (WalkFrame + 1) % WalkFrameCount;
        }
    }
}
