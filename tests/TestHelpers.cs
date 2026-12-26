using System.Text;
using KiteGod.Core;
using Xunit;

namespace KiteGod.Tests;

/// <summary>Small maps and ready-to-play games shared by the tests.</summary>
public static class TestHelpers
{
    public static void AssertNear(double expected, double actual, double tolerance)
    {
        Assert.True(Math.Abs(expected - actual) <= tolerance,
            $"expected {expected} (+/- {tolerance}) but was {actual}");
    }

    /// <summary>Center of a tile row or column, in pixels.</summary>
    public static double TileCenter(int index) => index * 32 + 16;

    /// <summary>A hitbox centered on the middle of one tile.</summary>
    public static Hitbox BoxAtTileCenter(int row, int col, double width, double height)
    {
        return new Hitbox(TileCenter(col), TileCenter(row), width, height);
    }

    /// <summary>A ground map of this size with a wall border.</summary>
    public static string[] OpenRows(int cols, int rows)
    {
        string[] result = new string[rows];
        for (int r = 0; r < rows; r++)
        {
            StringBuilder line = new();
            for (int c = 0; c < cols; c++)
            {
                bool border = r == 0 || r == rows - 1 || c == 0 || c == cols - 1;
                line.Append(border ? '#' : '.');
            }
            result[r] = line.ToString();
        }
        return result;
    }

    /// <summary>A copy of the map with one tile replaced.</summary>
    public static string[] WithTile(string[] rows, int row, int col, char tile)
    {
        string[] result = (string[])rows.Clone();
        char[] line = result[row].ToCharArray();
        line[col] = tile;
        result[row] = new string(line);
        return result;
    }

    /// <summary>
    /// A game being played on this map with no enemies and the player at (x, y).
    /// Without enemies the first update counts the stage as cleared, so tests
    /// that need more than one update must add an enemy.
    /// </summary>
    public static Game StartGameOn(string[] rows, double x, double y)
    {
        Level level = new(GameMap.FromText(rows), 0, 0);
        Game game = new(new[] { level, level });
        game.StartGame();
        game.Player.SetPosition(x, y);
        return game;
    }

    /// <summary>Player at tile (2, 2) and one melee enemy on the same row.</summary>
    public static Game AttackGame(string[] rows, int enemyCol)
    {
        Game game = StartGameOn(rows, TileCenter(2), TileCenter(2));
        game.Enemies.Add(new Enemy.Melee(TileCenter(enemyCol), TileCenter(2), 160.0));
        return game;
    }

    /// <summary>
    /// A game with one enemy parked inside the top-left border wall, where it
    /// can't move, so the stage never counts as cleared.
    /// </summary>
    public static Game BoostGame(string[] rows, double x, double y)
    {
        Game game = StartGameOn(rows, x, y);
        game.Enemies.Add(new Enemy.Melee(16.0, 16.0, 160.0));
        return game;
    }

    /// <summary>Drops a boost under the player and runs one tiny tick to pick it up.</summary>
    public static Boost GiveBoost(Game game, BoostType type)
    {
        Boost boost = new(type, game.Player.X, game.Player.Y, 5.0);
        game.Boosts.Add(boost);
        game.Update(0.001, 0, 0);
        return boost;
    }

    /// <summary>Runs 1/60 s ticks with the player standing still.</summary>
    public static void RunFrames(Game game, int frames)
    {
        for (int i = 0; i < frames; i++)
        {
            game.Update(1.0 / 60.0, 0, 0);
        }
    }
}
