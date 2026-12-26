using System;
using Godot;
using KiteGod.Core;

namespace KiteGod.View;

/// <summary>
/// Draws everything that lives on the map, in map pixels. The node itself is
/// scaled and centered to fit the window.
/// </summary>
public partial class WorldView : Node2D
{
    // Characters and projectiles are drawn at twice their picture size.
    private const float SpriteScale = 2f;

    private readonly Texture2D _playerIdle = GD.Load<Texture2D>("res://assets/MainCharacter.png");
    private readonly Texture2D[] _playerWalk =
        LoadFrames("MainCharacter_walk", Core.Player.WalkFrameCount);
    private readonly Texture2D[] _melee = LoadFrames("meleeGhostChaser_", 3);
    private readonly Texture2D[] _ranged = LoadFrames("rangedGhostShooter_", 2);
    private readonly Texture2D _arrow = GD.Load<Texture2D>("res://assets/PlayerArrow.png");
    private readonly Texture2D _iceBall = GD.Load<Texture2D>("res://assets/EnemyIceBall.png");
    private readonly BoostTextures _boosts = new();
    private MapView _mapView = null!;

    public Game Game { get; set; } = null!;

    private static Texture2D[] LoadFrames(string name, int count)
    {
        Texture2D[] frames = new Texture2D[count];
        for (int i = 0; i < count; i++)
        {
            frames[i] = GD.Load<Texture2D>($"res://assets/{name}{i}.png");
        }
        return frames;
    }

    public override void _Ready()
    {
        _mapView = GetNode<MapView>("Map");
    }

    /// <summary>Scales the whole map to fit the area and centers it.</summary>
    public void FitInto(Vector2 area)
    {
        float scale = Math.Max(0.01f, Math.Min(area.X / Game.Map.Width, area.Y / Game.Map.Height));
        Scale = new Vector2(scale, scale);
        Position = (area - new Vector2(Game.Map.Width, Game.Map.Height) * scale) / 2f;
    }

    /// <summary>Turns a window position into map pixels.</summary>
    public Vector2 ToMap(Vector2 windowPosition) => (windowPosition - Position) / Scale;

    public void Refresh()
    {
        _mapView.Show(Game.Map);
        QueueRedraw();
    }

    public override void _Draw()
    {
        DrawPlayer();
        for (int i = 0; i < Game.Enemies.Count; i++)
        {
            DrawEnemy(Game.Enemies[i]);
        }
        for (int i = 0; i < Game.Arrows.Count; i++)
        {
            Arrow arrow = Game.Arrows[i];
            float angle = (float)Math.Atan2(arrow.Target.Y - arrow.Y, arrow.Target.X - arrow.X);
            DrawSprite(_arrow, arrow.X, arrow.Y, SpriteScale, angle: angle);
        }
        for (int i = 0; i < Game.IceBalls.Count; i++)
        {
            DrawSprite(_iceBall, Game.IceBalls[i].X, Game.IceBalls[i].Y, SpriteScale);
        }
        for (int i = 0; i < Game.Boosts.Count; i++)
        {
            Boost boost = Game.Boosts[i];
            DrawSprite(_boosts.Get(boost.Type), boost.X, boost.Y, 1f);
        }
        if (Game.MoveTarget.HasValue)
        {
            DrawMoveGuide(Game.MoveTarget.Value);
        }
    }

    private void DrawPlayer()
    {
        Player player = Game.Player;
        Texture2D frame = player.IsMoving ? _playerWalk[player.WalkFrame] : _playerIdle;
        DrawSprite(frame, player.X, player.Y, SpriteScale, player.FacesLeft,
            alpha: Game.IsPlayerHidden ? 0.5f : 1f);
    }

    private void DrawEnemy(Enemy enemy)
    {
        Texture2D[] frames = enemy is Enemy.Melee ? _melee : _ranged;
        DrawSprite(frames[enemy.Frame], enemy.X, enemy.Y, SpriteScale, enemy.FacesLeft);

        const float barHeight = 4f;
        float width = (float)enemy.Hitbox.Width;
        Vector2 corner = new((float)enemy.X - width / 2f, (float)enemy.Hitbox.Top - barHeight - 3f);
        corner = corner.Round();
        float filled = Mathf.Round(width * enemy.Health / enemy.MaxHealth);
        DrawRect(new Rect2(corner, width, barHeight), Color.Color8(0, 0, 0, 200));
        DrawRect(new Rect2(corner, filled, barHeight), Color.Color8(220, 40, 40));
    }

    // Draws a picture centered on a map position.
    private void DrawSprite(Texture2D texture, double x, double y, float scale,
        bool flip = false, float angle = 0f, float alpha = 1f)
    {
        Vector2 center = new((float)x, (float)y);
        if (angle == 0f)
        {
            center = center.Round();
        }
        DrawSetTransform(center, angle, new Vector2(flip ? -scale : scale, scale));
        DrawTexture(texture, -texture.GetSize() / 2f, new Color(1f, 1f, 1f, alpha));
        DrawSetTransform(Vector2.Zero);
    }

    // Dashed line from the player to the clicked spot.
    private void DrawMoveGuide(Point target)
    {
        Vector2 from = new((float)Game.Player.X, (float)Game.Player.Y);
        Vector2 to = new((float)target.X, (float)target.Y);
        DrawDashedLine(from, to, Color.Color8(255, 255, 255, 200), 2f, 6f);
        DrawCircle(to, 6f, Colors.White);
        DrawCircle(to, 5f, Color.Color8(255, 80, 80));
    }
}
