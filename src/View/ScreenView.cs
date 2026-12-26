using System;
using System.Globalization;
using Godot;
using KiteGod.Core;

namespace KiteGod.View;

/// <summary>
/// Draws everything that stays put on the window: HUD, title, how-to-play page,
/// stage banners and the pause menu.
/// </summary>
public partial class ScreenView : Control
{
    private static readonly string[] TitleLines =
    {
        "Kiting Trainer",
        "There are 3 stages, kill all enemies on each stages to pass",
        "WASD to move, or MOUSE mode: click to walk",
        "Aim with the mouse cursor on an enemy, A (MOUSE mode) / Space (WASD) to shoot",
        "1 / 2 / 3: use a power boost (walk over one to pick it up)",
        "N: skip to the next stage      Esc: pause",
        "Press Enter to start"
    };
    private static readonly int[] TitleSizes = { 48, 20, 18, 18, 18, 18, 26 };

    private static readonly string[] HowToPlayLines =
    {
        "How to play",
        "",
        "Welcome to Kiting Trainer - a game that helps you practise your kiting mechanics.",
        "There are 3 stages, kill all enemies on each stages to pass.",
        "",
        "WASD to move, or MOUSE mode: click to walk.",
        "Aim with the mouse cursor on an enemy; A (MOUSE mode) / Space (WASD) shoots.",
        "You can't shoot while moving.",
        "1 / 2 / 3: use a power boost (walk over one to pick it up).",
        "",
        "Water halves your speed, walls block movement, bushes hide you (no shooting while hidden).",
        "Power-ups spawn every 5s and despawn after 5s; you can hold up to 3 at a time.",
        "Flash: instant short teleport that can cross walls. Dash: 192 px dash, blocked by walls.",
        "Ghost: 5s +30% speed. Heal: restores 10% HP. Rage: 5s +20% arrow damage.",
        "",
        "Esc: pause (resume / restart / quit). N: skip to the next stage.",
        "",
        "Press Esc or H to go back to the title."
    };

    // The order matches GameView.ChoosePauseOption.
    private static readonly string[] PauseOptions =
    {
        "Resume (Esc)", "Restart level (L)", "Restart game (G)", "Quit (Q)"
    };

    private readonly Font _font = new SystemFont
    {
        FontNames = new[] { "Lucida Grande", "Helvetica Neue", "Arial", "sans-serif" },
        FontWeight = 700
    };
    private readonly BoostTextures _boosts = new();
    private readonly Rect2[] _pauseOptionRects = new Rect2[PauseOptions.Length];

    public Game Game { get; set; } = null!;
    public bool HowToPlayOpen { get; set; }

    /// <summary>Height above the controls bar; menus are centered in it.</summary>
    public float PlayAreaHeight { get; set; }

    /// <summary>Where the title's button was last drawn.</summary>
    public Rect2 HowToPlayButton { get; private set; }

    /// <summary>Index of the pause option at a window position, or -1.</summary>
    public int PauseOptionAt(Vector2 position)
    {
        for (int i = 0; i < _pauseOptionRects.Length; i++)
        {
            if (_pauseOptionRects[i].HasPoint(position))
            {
                return i;
            }
        }
        return -1;
    }

    public override void _Draw()
    {
        if (Game.State == GameState.Title)
        {
            if (HowToPlayOpen)
            {
                DrawHowToPlay();
            }
            else
            {
                DrawTitle();
            }
            return;
        }
        DrawHealthBar();
        DrawBoostSlots();
        DrawActiveEffects();
        if (Game.State is GameState.Playing or GameState.Paused)
        {
            DrawStageCounter();
        }
        DrawBanner();
        if (Game.State == GameState.Paused)
        {
            DrawPauseMenu();
        }
    }

    // ---- HUD ---------------------------------------------------------------

    private void DrawHealthBar()
    {
        Player player = Game.Player;
        Rect2 bar = new(12, 12, 200, 20);
        float fraction = (float)player.Health / player.MaxHealth;
        DrawRect(bar, Color.Color8(0, 0, 0, 190));
        // Green when full, turning red as health drops.
        Color fill = new(1f - fraction, (40f + 180f * fraction) / 255f, 60f / 255f);
        DrawRect(new Rect2(bar.Position, bar.Size.X * fraction, bar.Size.Y), fill);
        DrawRect(bar, Colors.White, filled: false, width: 1f);
        DrawCentered($"HP {player.Health} / {player.MaxHealth}", bar.GetCenter(), 13);
    }

    private const float SlotSize = 40f;
    private const float SlotGap = 8f;
    private static readonly Vector2 SlotsCorner = new(12, 40);

    private void DrawBoostSlots()
    {
        for (int slot = 0; slot < Game.BoostSlots; slot++)
        {
            Vector2 corner = SlotsCorner + new Vector2(slot * (SlotSize + SlotGap), 0);
            Rect2 box = new(corner, SlotSize, SlotSize);
            DrawRect(box, Color.Color8(0, 0, 0, 160));
            DrawRect(box, Colors.White, filled: false, width: 1f);
            Boost? boost = Game.GetHeldBoost(slot);
            if (boost != null)
            {
                DrawTextureRect(_boosts.Get(boost.Type), box.Grow(-2), false);
            }
            DrawText((slot + 1).ToString(), corner + new Vector2(3, SlotSize - 4), 11);
        }
    }

    private void DrawActiveEffects()
    {
        Vector2 line = SlotsCorner + new Vector2(Game.BoostSlots * (SlotSize + SlotGap), 14);
        if (Game.GhostTimeRemaining > 0)
        {
            DrawEffect(BoostType.Ghost, Game.GhostTimeRemaining, line);
            line.Y += 20;
        }
        if (Game.RageTimeRemaining > 0)
        {
            DrawEffect(BoostType.Rage, Game.RageTimeRemaining, line);
        }
    }

    private void DrawEffect(BoostType type, double secondsLeft, Vector2 baseline)
    {
        DrawTextureRect(_boosts.Get(type), new Rect2(baseline - new Vector2(0, 12), 14, 14), false);
        string seconds = secondsLeft.ToString("0.0", CultureInfo.InvariantCulture);
        DrawText($"{type} {seconds}s", baseline + new Vector2(18, 0), 13);
    }

    private void DrawStageCounter()
    {
        string label = $"Stage {Game.LevelNumber} / {Game.LevelCount}";
        float width = TextWidth(label, 16) + 20;
        Rect2 box = new((Size.X - width) / 2f, 12, width, _font.GetHeight(16) + 6);
        DrawRect(box, Color.Color8(0, 0, 0, 160));
        DrawCentered(label, box.GetCenter(), 16);
    }

    // ---- Menus -------------------------------------------------------------

    private void DrawTitle()
    {
        const float gap = 9f;
        const float gapUnderName = 23f;
        const float buttonHeight = 44f;
        const float buttonGap = 28f;

        float total = buttonGap + buttonHeight + buttonGap + gapUnderName - gap;
        for (int i = 0; i < TitleLines.Length; i++)
        {
            total += _font.GetHeight(TitleSizes[i]) + gap;
        }
        float y = (PlayAreaHeight - total) / 2f;
        for (int i = 0; i < TitleLines.Length; i++)
        {
            float height = _font.GetHeight(TitleSizes[i]);
            DrawCentered(TitleLines[i], new Vector2(Size.X / 2f, y + height / 2f), TitleSizes[i]);
            y += height + (i == 0 ? gapUnderName : gap);
        }

        const string label = "How to play (H)";
        float width = TextWidth(label, 19) + 48;
        HowToPlayButton = new Rect2((Size.X - width) / 2f, y + buttonGap, width, buttonHeight);
        DrawBox(HowToPlayButton, Color.Color8(35, 90, 45), 7);
        DrawCentered(label, HowToPlayButton.GetCenter(), 19);
    }

    private void DrawHowToPlay()
    {
        const float gap = 6f;
        float total = 0f;
        for (int i = 0; i < HowToPlayLines.Length; i++)
        {
            total += _font.GetHeight(i == 0 ? 34 : 17) + gap;
        }
        float y = (PlayAreaHeight - total) / 2f;
        for (int i = 0; i < HowToPlayLines.Length; i++)
        {
            int size = i == 0 ? 34 : 17;
            float height = _font.GetHeight(size);
            DrawCentered(HowToPlayLines[i], new Vector2(Size.X / 2f, y + height / 2f), size);
            y += height + gap;
        }
    }

    private string[] BannerLines()
    {
        return Game.State switch
        {
            GameState.LevelCleared => new[] { $"Level {Game.LevelNumber} cleared" },
            GameState.Defeat => new[]
            {
                $"You ran out of HP on stage {Game.LevelNumber}.",
                $"R: retry stage {Game.LevelNumber}   Enter: new game from stage 1"
            },
            GameState.Victory => new[]
            {
                $"You cleared all {Game.LevelCount} stages!",
                "Enter or R: play again from stage 1"
            },
            _ => Array.Empty<string>()
        };
    }

    private void DrawBanner()
    {
        string[] lines = BannerLines();
        if (lines.Length == 0)
        {
            return;
        }
        const int size = 28;
        const float gap = 8f;
        float width = 0f;
        for (int i = 0; i < lines.Length; i++)
        {
            width = Math.Max(width, TextWidth(lines[i], size));
        }
        float lineHeight = _font.GetHeight(size) + gap;
        Vector2 boxSize = new(width + 48, lineHeight * lines.Length - gap + 28);
        Vector2 center = new(Size.X / 2f, PlayAreaHeight / 2f);
        Rect2 box = new(center - boxSize / 2f, boxSize);
        DrawBox(box, Color.Color8(0, 0, 0, 200), 8);
        for (int i = 0; i < lines.Length; i++)
        {
            float y = box.Position.Y + 14 + i * lineHeight + (lineHeight - gap) / 2f;
            DrawCentered(lines[i], new Vector2(center.X, y), size);
        }
    }

    private void DrawPauseMenu()
    {
        const int size = 24;
        const float padding = 22f;
        const float rowHeight = 40f;
        const float rowGap = 10f;

        float rowWidth = 0f;
        for (int i = 0; i < PauseOptions.Length; i++)
        {
            rowWidth = Math.Max(rowWidth, TextWidth(PauseOptions[i], size));
        }
        rowWidth += 32;
        float titleHeight = _font.GetHeight(size);
        Vector2 boxSize = new(rowWidth + padding * 2,
            titleHeight + 14 + PauseOptions.Length * (rowHeight + rowGap) - rowGap + padding * 2);
        Vector2 center = new(Size.X / 2f, PlayAreaHeight / 2f);
        Rect2 box = new(center - boxSize / 2f, boxSize);
        DrawBox(box, Color.Color8(0, 0, 0, 215), 9);

        float y = box.Position.Y + padding;
        DrawCentered("Paused", new Vector2(center.X, y + titleHeight / 2f), size);
        y += titleHeight + 14;
        for (int i = 0; i < PauseOptions.Length; i++)
        {
            Rect2 row = new(center.X - rowWidth / 2f, y, rowWidth, rowHeight);
            _pauseOptionRects[i] = row;
            DrawBox(row, Color.Color8(45, 45, 55, 235), 5);
            DrawCentered(PauseOptions[i], row.GetCenter(), size);
            y += rowHeight + rowGap;
        }
    }

    // ---- Helpers -----------------------------------------------------------

    private float TextWidth(string text, int size)
    {
        return _font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X;
    }

    private void DrawText(string text, Vector2 baseline, int size)
    {
        DrawString(_font, baseline, text, HorizontalAlignment.Left, -1, size);
    }

    private void DrawCentered(string text, Vector2 center, int size)
    {
        float baseline = center.Y + (_font.GetAscent(size) - _font.GetDescent(size)) / 2f;
        DrawText(text, new Vector2(center.X - TextWidth(text, size) / 2f, baseline), size);
    }

    // Rounded box with a white outline.
    private void DrawBox(Rect2 box, Color color, int radius)
    {
        StyleBoxFlat style = new() { BgColor = color, BorderColor = Colors.White };
        style.SetCornerRadiusAll(radius);
        style.SetBorderWidthAll(1);
        DrawStyleBox(style, box);
    }
}
