using System;
using System.Collections.Generic;

namespace KiteGod.Core;

public enum ControlMode
{
    Wasd,
    Mouse
}

public enum GameState
{
    Title,
    Playing,
    Paused,
    LevelCleared,
    Defeat,
    Victory
}

/// <summary>
/// Owns every rule of the game: stages, movement, hiding, combat and boosts.
/// Entities only hold their own state, and the view only reads this class and
/// forwards input to it. Everything is in map pixels and seconds.
/// </summary>
public class Game
{
    public const int BoostSlots = 3;

    private const double LevelClearDelay = 2.0;
    private const double MeleeSpeed = 160.0;
    private const double RangedSpeed = 120.0;
    private const double MinSpawnDistance = 8 * GameMap.TileSize;
    private const double RiverSpeedFactor = 0.5;

    private const double AttackCooldown = 1.0;
    private const double AttackRange = 600.0;
    private const double ArrowSpeed = 650.0;
    private const double ArrowDamage = 10.0;
    private const double CursorPickRadius = 48.0;
    private const double LineOfSightStep = 8.0;

    private const double BoostSpawnInterval = 5.0;
    private const double BoostLifetime = 5.0;
    private const double BoostEffectDuration = 5.0;
    private const double HealFraction = 0.10;
    private const double GhostSpeedFactor = 1.3;
    private const double RageDamageFactor = 1.2;
    private const double DashSpeed = 960.0;
    private const double DashDuration = 0.2; // 960 px/s * 0.2 s = 192 px
    private const double DashMinCursorDistance = 1.0;
    private const double FlashRange = 128.0;
    private const double FlashStep = 4.0;
    private const double FlashMinDistance = 4.0;

    private static readonly BoostType[] BoostTypes = Enum.GetValues<BoostType>();

    private readonly Level[] _levels;
    private readonly Random _random = new();
    private readonly Boost?[] _heldBoosts = new Boost?[BoostSlots];

    private int _levelIndex;
    private double _levelClearTimer;
    private bool _wasHidden;
    private PathFollower _playerFollower = new();
    private double _attackCooldown;
    private bool _moveKeyHeld;
    private double _boostSpawnTimer;
    private double _dashTimer;
    private double _dashDirectionX;
    private double _dashDirectionY;

    public Player Player { get; } = new(0.0, 0.0);
    public GameMap Map => _levels[_levelIndex].Map;
    public GameState State { get; private set; } = GameState.Title;
    public ControlMode Mode { get; private set; } = ControlMode.Wasd;
    public int LevelNumber => _levelIndex + 1;
    public int LevelCount => _levels.Length;

    public List<Enemy> Enemies { get; } = new();
    public List<Arrow> Arrows { get; } = new();
    public List<IceBall> IceBalls { get; } = new();

    /// <summary>Boosts lying on the ground.</summary>
    public List<Boost> Boosts { get; } = new();

    /// <summary>True while the player stands in a bush. Decided once per update.</summary>
    public bool IsPlayerHidden { get; private set; }

    /// <summary>Where a click-to-move walk is heading, or null when not walking.</summary>
    public Point? MoveTarget { get; private set; }

    public double GhostTimeRemaining { get; private set; }
    public double RageTimeRemaining { get; private set; }

    public Game() : this(new Level[]
    {
        new(GameMap.FromText(Maps.Map03), 4, 2),
        new(GameMap.FromText(Maps.Map01), 7, 2),
        new(GameMap.FromText(Maps.Map02), 10, 3)
    })
    {
    }

    public Game(Level[] levels)
    {
        _levels = levels;
    }

    public Boost? GetHeldBoost(int slot) => _heldBoosts[slot];

    // ---- Stage flow --------------------------------------------------------

    /// <summary>Enter: starts a run from the title, or a new one after winning or losing.</summary>
    public void StartGame()
    {
        if (State is GameState.Title or GameState.Defeat or GameState.Victory)
        {
            LoadLevel(0);
        }
    }

    /// <summary>R: retries the lost stage, or starts over after a win.</summary>
    public void Retry()
    {
        if (State == GameState.Defeat)
        {
            LoadLevel(_levelIndex);
        }
        else if (State == GameState.Victory)
        {
            LoadLevel(0);
        }
    }

    /// <summary>N: skips to the next stage, or to the win screen from the last one.</summary>
    public void SkipLevel()
    {
        if (State != GameState.Playing)
        {
            return;
        }
        if (_levelIndex >= _levels.Length - 1)
        {
            State = GameState.Victory;
        }
        else
        {
            LoadLevel(_levelIndex + 1);
        }
    }

    public void TogglePause()
    {
        if (State == GameState.Playing)
        {
            State = GameState.Paused;
        }
        else if (State == GameState.Paused)
        {
            State = GameState.Playing;
        }
    }

    public void RestartLevel()
    {
        if (State == GameState.Paused)
        {
            LoadLevel(_levelIndex);
        }
    }

    public void RestartGame()
    {
        if (State == GameState.Paused)
        {
            LoadLevel(0);
        }
    }

    private void LoadLevel(int index)
    {
        _levelIndex = index;
        Player.SetPosition(Map.Width / 2.0, Map.Height / 2.0);
        Player.RefillHealth();

        Enemies.Clear();
        Arrows.Clear();
        IceBalls.Clear();
        Boosts.Clear();
        Array.Clear(_heldBoosts);
        _boostSpawnTimer = BoostSpawnInterval;
        GhostTimeRemaining = 0.0;
        RageTimeRemaining = 0.0;
        _dashTimer = 0.0;
        _attackCooldown = 0.0;
        IsPlayerHidden = false;
        _wasHidden = false;
        CancelWalk();

        Level level = _levels[index];
        for (int i = 0; i < level.EnemyCount; i++)
        {
            Enemy enemy = i < level.MeleeCount
                ? new Enemy.Melee(0, 0, MeleeSpeed)
                : new Enemy.Ranged(0, 0, RangedSpeed);
            Point? spot = FindRandomGroundSpot(enemy.Hitbox, MinSpawnDistance);
            if (spot.HasValue)
            {
                enemy.SetPosition(spot.Value.X, spot.Value.Y);
            }
            Enemies.Add(enemy);
        }
        State = GameState.Playing;
    }

    // Center of a random ground tile where a box of this size fits, at least
    // minDistance from the player. Null if 1000 tries find nothing.
    private Point? FindRandomGroundSpot(Hitbox size, double minDistance)
    {
        for (int attempt = 0; attempt < 1000; attempt++)
        {
            int row = _random.Next(1, Map.Rows - 1);
            int col = _random.Next(1, Map.Cols - 1);
            if (Map.GetTile(row, col) != TileType.Ground)
            {
                continue;
            }
            double x = (col + 0.5) * GameMap.TileSize;
            double y = (row + 0.5) * GameMap.TileSize;
            if (Distance(x, y, Player.X, Player.Y) < minDistance)
            {
                continue;
            }
            if (!Map.CollidesWithSolid(new Hitbox(x, y, size.Width, size.Height)))
            {
                return new Point(x, y);
            }
        }
        return null;
    }

    // ---- Controls ----------------------------------------------------------

    public void SetMode(ControlMode mode)
    {
        Mode = mode;
        MoveTarget = null;
    }

    /// <summary>A click in mouse mode: walk there.</summary>
    public void SetMoveTarget(double x, double y)
    {
        if (State != GameState.Playing || _dashTimer > 0)
        {
            return;
        }
        MoveTarget = new Point(x, y);
        _playerFollower.SetGoal(x, y);
    }

    private void CancelWalk()
    {
        MoveTarget = null;
        _playerFollower = new PathFollower();
    }

    // ---- Simulation --------------------------------------------------------

    /// <summary>Advances the game by dt seconds. Each direction is -1, 0 or 1.</summary>
    public void Update(double dt, int xChange, int yChange)
    {
        if (State == GameState.LevelCleared)
        {
            _levelClearTimer -= dt;
            if (_levelClearTimer <= 0)
            {
                LoadLevel(_levelIndex + 1);
            }
            return;
        }
        if (State != GameState.Playing)
        {
            return;
        }

        GhostTimeRemaining = Math.Max(0.0, GhostTimeRemaining - dt);
        RageTimeRemaining = Math.Max(0.0, RageTimeRemaining - dt);
        if (_attackCooldown > 0)
        {
            _attackCooldown -= dt;
        }
        _moveKeyHeld = xChange != 0 || yChange != 0;

        MovePlayer(dt, xChange, yChange);
        UpdateHiding();
        UpdateEnemies(dt);
        UpdateArrows(dt);
        UpdateIceBalls(dt);
        UpdateBoosts(dt);
        CheckLevelEnd();
    }

    private void MovePlayer(double dt, int xChange, int yChange)
    {
        // Slowing time down for the player's step slows the player without ever
        // touching the base speed.
        double factor = Map.GetTileAtPixel(Player.X, Player.Y) == TileType.River
            ? RiverSpeedFactor : 1.0;
        if (GhostTimeRemaining > 0)
        {
            factor *= GhostSpeedFactor;
        }
        double moveDt = dt * factor;
        double startX = Player.X;
        double startY = Player.Y;

        if (_dashTimer > 0)
        {
            TickDash(dt);
        }
        else if (Mode == ControlMode.Mouse)
        {
            if (MoveTarget.HasValue)
            {
                _playerFollower.Update(Map, Player, moveDt);
                if (!_playerFollower.HasGoal)
                {
                    MoveTarget = null;
                }
            }
        }
        else
        {
            Player.Move(xChange, yChange, moveDt);
            if (Map.CollidesWithSolid(Player.Hitbox))
            {
                Player.SetPosition(startX, startY);
            }
        }

        double dx = Player.X - startX;
        double dy = Player.Y - startY;
        Player.UpdateAnimation(dt, dx * dx + dy * dy > 0.0001, dx);
    }

    private void TickDash(double dt)
    {
        double used = Math.Min(_dashTimer, dt);
        _dashTimer -= used;
        double startX = Player.X;
        double startY = Player.Y;
        Player.SetPosition(startX + _dashDirectionX * DashSpeed * used,
            startY + _dashDirectionY * DashSpeed * used);
        if (Map.CollidesWithSolid(Player.Hitbox))
        {
            Player.SetPosition(startX, startY);
            _dashTimer = 0.0;
        }
    }

    private void UpdateHiding()
    {
        IsPlayerHidden = Map.GetTileAtPixel(Player.X, Player.Y) == TileType.Bush;
        if (_wasHidden && !IsPlayerHidden)
        {
            // Just left a bush: everyone re-routes now instead of within 0.4 s.
            for (int i = 0; i < Enemies.Count; i++)
            {
                Enemies[i].RepathTo(Player.X, Player.Y);
            }
        }
        _wasHidden = IsPlayerHidden;
    }

    private void UpdateEnemies(double dt)
    {
        for (int i = 0; i < Enemies.Count; i++)
        {
            Enemy enemy = Enemies[i];
            enemy.Update(Map, Player, IsPlayerHidden, dt);
            if (IsPlayerHidden || !enemy.AttackReady)
            {
                continue;
            }
            if (enemy is Enemy.Melee && Player.Hitbox.Overlaps(enemy.Hitbox))
            {
                Player.TakeDamage(enemy.AttackDamage);
                enemy.StartAttackCooldown();
            }
            else if (enemy is Enemy.Ranged
                && Distance(enemy.X, enemy.Y, Player.X, Player.Y) <= Enemy.Ranged.ShootRange
                && HasLineOfSight(enemy.X, enemy.Y, Player.X, Player.Y))
            {
                IceBalls.Add(new IceBall(enemy.X, enemy.Y, Enemy.Ranged.IceBallSpeed,
                    Player, enemy.AttackDamage, Map));
                enemy.StartAttackCooldown();
            }
        }
    }

    // The lists below are walked backwards so entries can be removed on the way.

    private void UpdateArrows(double dt)
    {
        for (int i = Arrows.Count - 1; i >= 0; i--)
        {
            Arrow arrow = Arrows[i];
            if (!Enemies.Contains(arrow.Target))
            {
                Arrows.RemoveAt(i);
                continue;
            }
            arrow.Update(dt);
            if (arrow.HasHit())
            {
                arrow.Target.TakeDamage(arrow.Damage);
                Arrows.RemoveAt(i);
            }
        }
        for (int i = Enemies.Count - 1; i >= 0; i--)
        {
            if (Enemies[i].IsDead)
            {
                Enemies.RemoveAt(i);
            }
        }
    }

    private void UpdateIceBalls(double dt)
    {
        for (int i = IceBalls.Count - 1; i >= 0; i--)
        {
            IceBall ball = IceBalls[i];
            ball.Update(dt);
            if (ball.HasHit())
            {
                Player.TakeDamage(ball.Damage);
                IceBalls.RemoveAt(i);
            }
            else if (ball.ShouldExpire || Player.IsDead)
            {
                IceBalls.RemoveAt(i);
            }
        }
    }

    private void UpdateBoosts(double dt)
    {
        _boostSpawnTimer -= dt;
        if (_boostSpawnTimer <= 0)
        {
            _boostSpawnTimer = BoostSpawnInterval;
            SpawnRandomBoost();
        }
        for (int i = Boosts.Count - 1; i >= 0; i--)
        {
            Boost boost = Boosts[i];
            if (boost.Tick(dt))
            {
                Boosts.RemoveAt(i);
                continue;
            }
            int slot = Array.IndexOf(_heldBoosts, null);
            if (slot >= 0 && Player.Hitbox.Overlaps(boost.Hitbox))
            {
                _heldBoosts[slot] = boost;
                Boosts.RemoveAt(i);
            }
        }
    }

    private void SpawnRandomBoost()
    {
        BoostType type = BoostTypes[_random.Next(BoostTypes.Length)];
        Boost boost = new(type, 0, 0, BoostLifetime);
        Point? spot = FindRandomGroundSpot(boost.Hitbox, 0.0);
        if (spot.HasValue)
        {
            boost.SetPosition(spot.Value.X, spot.Value.Y);
            Boosts.Add(boost);
        }
    }

    // Death is checked before the stage clear, so a trade counts as a loss.
    private void CheckLevelEnd()
    {
        if (Player.IsDead)
        {
            State = GameState.Defeat;
        }
        else if (Enemies.Count == 0)
        {
            if (_levelIndex >= _levels.Length - 1)
            {
                State = GameState.Victory;
            }
            else
            {
                State = GameState.LevelCleared;
                _levelClearTimer = LevelClearDelay;
            }
        }
    }

    // ---- Attack ------------------------------------------------------------

    /// <summary>
    /// Shoots a homing arrow at the enemy under or near the cursor. Returns
    /// false when a rule forbids the shot.
    /// </summary>
    public bool TryAttack(double cursorX, double cursorY)
    {
        if (State != GameState.Playing || _dashTimer > 0 || _attackCooldown > 0 || IsPlayerHidden)
        {
            return false;
        }
        if (Mode == ControlMode.Wasd && _moveKeyHeld)
        {
            return false;
        }
        Enemy? target = PickTarget(cursorX, cursorY);
        if (target == null
            || Distance(Player.X, Player.Y, target.X, target.Y) > AttackRange
            || !HasLineOfSight(Player.X, Player.Y, target.X, target.Y))
        {
            return false;
        }

        // In mouse mode shooting stops the walk.
        MoveTarget = null;
        _attackCooldown = AttackCooldown;
        // The damage is fixed when the arrow is fired, not when it lands.
        double damage = RageTimeRemaining > 0 ? ArrowDamage * RageDamageFactor : ArrowDamage;
        Arrows.Add(new Arrow(Player.X, Player.Y, ArrowSpeed, target, damage));
        return true;
    }

    // The enemy right under the cursor, else the nearest one within 48 px of it.
    private Enemy? PickTarget(double cursorX, double cursorY)
    {
        for (int i = 0; i < Enemies.Count; i++)
        {
            Hitbox box = Enemies[i].Hitbox;
            if (cursorX >= box.Left && cursorX <= box.Right
                && cursorY >= box.Top && cursorY <= box.Bottom)
            {
                return Enemies[i];
            }
        }
        Enemy? best = null;
        double bestDistance = CursorPickRadius;
        for (int i = 0; i < Enemies.Count; i++)
        {
            double distance = Distance(Enemies[i].X, Enemies[i].Y, cursorX, cursorY);
            if (distance <= bestDistance)
            {
                bestDistance = distance;
                best = Enemies[i];
            }
        }
        return best;
    }

    private bool HasLineOfSight(double fromX, double fromY, double toX, double toY)
    {
        int steps = (int)Math.Ceiling(Distance(fromX, fromY, toX, toY) / LineOfSightStep);
        for (int i = 0; i <= steps; i++)
        {
            double t = steps == 0 ? 0.0 : (double)i / steps;
            if (Map.GetTileAtPixel(fromX + (toX - fromX) * t, fromY + (toY - fromY) * t)
                == TileType.Wall)
            {
                return false;
            }
        }
        return true;
    }

    private static double Distance(double x0, double y0, double x1, double y1)
    {
        double dx = x1 - x0;
        double dy = y1 - y0;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    // ---- Boosts ------------------------------------------------------------

    /// <summary>
    /// Uses the boost in a slot. Dash and Flash aim at the cursor; when they
    /// can't go anywhere the boost is kept.
    /// </summary>
    public void UseBoost(int slot, double cursorX, double cursorY)
    {
        if (State != GameState.Playing || slot < 0 || slot >= BoostSlots)
        {
            return;
        }
        Boost? boost = _heldBoosts[slot];
        if (boost == null)
        {
            return;
        }
        switch (boost.Type)
        {
            case BoostType.Heal:
                Player.Heal((int)(Player.MaxHealth * HealFraction));
                break;
            // Using a timed boost again restarts its timer; it never stacks.
            case BoostType.Ghost:
                GhostTimeRemaining = BoostEffectDuration;
                break;
            case BoostType.Rage:
                RageTimeRemaining = BoostEffectDuration;
                break;
            case BoostType.Dash:
                if (!TryStartDash(cursorX, cursorY))
                {
                    return;
                }
                break;
            case BoostType.Flash:
                if (!TryFlash(cursorX, cursorY))
                {
                    return;
                }
                break;
        }
        _heldBoosts[slot] = null;
    }

    private bool TryStartDash(double cursorX, double cursorY)
    {
        double distance = Distance(Player.X, Player.Y, cursorX, cursorY);
        if (distance < DashMinCursorDistance)
        {
            return false;
        }
        _dashDirectionX = (cursorX - Player.X) / distance;
        _dashDirectionY = (cursorY - Player.Y) / distance;
        _dashTimer = DashDuration;
        CancelWalk();
        return true;
    }

    // Tries the farthest spot first, then steps back toward the player until the
    // hitbox fits. Walls in between don't matter.
    private bool TryFlash(double cursorX, double cursorY)
    {
        double startX = Player.X;
        double startY = Player.Y;
        double distance = Distance(startX, startY, cursorX, cursorY);
        if (distance <= FlashMinDistance)
        {
            return false;
        }
        double directionX = (cursorX - startX) / distance;
        double directionY = (cursorY - startY) / distance;
        for (double d = Math.Min(distance, FlashRange); d > FlashMinDistance; d -= FlashStep)
        {
            Player.SetPosition(startX + directionX * d, startY + directionY * d);
            if (IsInsideMap(Player.Hitbox) && !Map.CollidesWithSolid(Player.Hitbox))
            {
                CancelWalk();
                return true;
            }
        }
        Player.SetPosition(startX, startY);
        return false;
    }

    private bool IsInsideMap(Hitbox box)
    {
        return box.Left >= 0 && box.Top >= 0 && box.Right <= Map.Width && box.Bottom <= Map.Height;
    }
}
