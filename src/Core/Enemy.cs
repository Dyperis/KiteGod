using System;

namespace KiteGod.Core;

/// <summary>
/// An enemy's position, health, hitbox, attack cooldown and animation state.
/// Game decides when it hits something; the two kinds only differ in their
/// numbers and in where they want to stand.
/// </summary>
public abstract class Enemy : IMover
{
    private const double ArriveDistance = 0.5;

    private readonly double _speed;
    private readonly double _attackCooldownDuration;
    private readonly double _animationFps;
    private readonly PathFollower _follower = new();
    private double _attackCooldown;
    private double _frameTimer;

    public double X { get; private set; }
    public double Y { get; private set; }
    public Hitbox Hitbox { get; }
    public int MaxHealth { get; }
    public int Health { get; private set; }
    public double AttackDamage { get; }
    public bool IsDead => Health <= 0;
    public bool AttackReady => _attackCooldown <= 0;

    // What the view needs to pick the sprite. Frame 0 is also the idle frame.
    public int FrameCount { get; }
    public int Frame { get; private set; }
    public bool FacesLeft { get; private set; }

    protected Enemy(double x, double y, double speed, double hitboxHeight, int maxHealth,
        double attackDamage, double attackCooldown, int frameCount, double animationFps)
    {
        X = x;
        Y = y;
        _speed = speed;
        Hitbox = new Hitbox(x, y, 24.0, hitboxHeight);
        MaxHealth = maxHealth;
        Health = maxHealth;
        AttackDamage = attackDamage;
        _attackCooldownDuration = attackCooldown;
        FrameCount = frameCount;
        _animationFps = animationFps;
    }

    /// <summary>Where this enemy wants to stand right now.</summary>
    protected abstract Point ComputeTarget(Player player);

    public void Update(GameMap map, Player player, bool playerHidden, double dt)
    {
        // The cooldown runs even while frozen, so it can strike right away after.
        if (_attackCooldown > 0)
        {
            _attackCooldown -= dt;
        }
        if (playerHidden)
        {
            UpdateAnimation(false, dt);
            return;
        }

        double startX = X;
        double startY = Y;
        Point target = ComputeTarget(player);
        // SetTarget, not SetGoal: re-planning every tick would stall the chase.
        _follower.SetTarget(target.X, target.Y);
        _follower.Update(map, this, dt);

        double dx = X - startX;
        double dy = Y - startY;
        if (dx != 0)
        {
            FacesLeft = dx < 0;
        }
        UpdateAnimation(dx * dx + dy * dy > 0.01, dt);
    }

    /// <summary>Forces a fresh route on the next update.</summary>
    public void RepathTo(double x, double y)
    {
        _follower.SetGoal(x, y);
    }

    public void StartAttackCooldown()
    {
        _attackCooldown = _attackCooldownDuration;
    }

    public void TakeDamage(double amount)
    {
        if (amount < 0)
        {
            throw new ArgumentException("damage amount must be >= 0");
        }
        Health = Math.Max(0, (int)(Health - amount));
    }

    public void SetPosition(double x, double y)
    {
        X = x;
        Y = y;
        Hitbox.SetCenter(x, y);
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
        double step = Math.Min(_speed * dt, distance);
        SetPosition(X + dx / distance * step, Y + dy / distance * step);
        return true;
    }

    private void UpdateAnimation(bool isMoving, double dt)
    {
        if (!isMoving)
        {
            _frameTimer = 0.0;
            Frame = 0;
            return;
        }
        _frameTimer += dt;
        while (_frameTimer >= 1.0 / _animationFps)
        {
            _frameTimer -= 1.0 / _animationFps;
            Frame = (Frame + 1) % FrameCount;
        }
    }

    /// <summary>Runs straight at the player and hurts on contact.</summary>
    public class Melee : Enemy
    {
        public Melee(double x, double y, double speed)
            : base(x, y, speed, hitboxHeight: 48.0, maxHealth: 30, attackDamage: 10.0,
                attackCooldown: 0.75, frameCount: 3, animationFps: 5.0)
        {
        }

        protected override Point ComputeTarget(Player player)
        {
            return new Point(player.X, player.Y);
        }
    }

    /// <summary>Keeps 100 to 180 px away and throws ice balls.</summary>
    public class Ranged : Enemy
    {
        public const double ShootRange = 500.0;
        public const double IceBallSpeed = 420.0;

        private const double PreferredRange = 180.0;
        private const double RetreatRange = 100.0;

        public Ranged(double x, double y, double speed)
            : base(x, y, speed, hitboxHeight: 30.0, maxHealth: 20, attackDamage: 6.0,
                attackCooldown: 3.0, frameCount: 2, animationFps: 4.0)
        {
        }

        protected override Point ComputeTarget(Player player)
        {
            double dx = player.X - X;
            double dy = player.Y - Y;
            double distance = Math.Sqrt(dx * dx + dy * dy);
            if (distance < RetreatRange)
            {
                double awayX = distance > 0 ? dx / distance : 1.0;
                double awayY = distance > 0 ? dy / distance : 0.0;
                return new Point(X - awayX * PreferredRange, Y - awayY * PreferredRange);
            }
            if (distance > PreferredRange)
            {
                return new Point(player.X, player.Y);
            }
            return new Point(X, Y);
        }
    }
}
