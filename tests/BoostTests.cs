using KiteGod.Core;
using Xunit;
using static KiteGod.Tests.TestHelpers;

namespace KiteGod.Tests;

public class BoostTests
{
    // ---- Boosts: pickup, slots, expiry and the five effects. ----
    // Expected values come from the decision log: max 3 held, 5 s on the
    // ground, Heal +10 HP capped at 100, Ghost x1.3 speed and Rage x1.2 damage
    // for 5 s (reusing resets the timer), Dash 192 px over 0.2 s stopping at
    // walls, Flash up to 128 px landing only where the hitbox fits.

    [Fact]
    public void WalkingOntoBoostPutsItInFirstSlot()
    {
        Game game = BoostGame(OpenRows(26, 9), TileCenter(4), TileCenter(4));
        Boost boost = GiveBoost(game, BoostType.Heal);
        Assert.Equal(boost, game.GetHeldBoost(0)); // the boost goes into slot 1
        Assert.False(game.Boosts.Contains(boost), "it is removed from the ground");
    }

    [Fact]
    public void FourthBoostStaysOnGroundWhenThreeHeld()
    {
        Game game = BoostGame(OpenRows(26, 9), TileCenter(4), TileCenter(4));
        GiveBoost(game, BoostType.Heal);
        GiveBoost(game, BoostType.Ghost);
        GiveBoost(game, BoostType.Rage);
        Boost fourth = GiveBoost(game, BoostType.Dash);
        Assert.True(game.Boosts.Contains(fourth), "a full hand leaves it on the ground");
        Assert.Equal(BoostType.Heal, game.GetHeldBoost(0)!.Type);
        Assert.Equal(BoostType.Ghost, game.GetHeldBoost(1)!.Type);
        Assert.Equal(BoostType.Rage, game.GetHeldBoost(2)!.Type);
    }

    [Fact]
    public void GroundBoostExpiresAfterFiveSeconds()
    {
        Game game = BoostGame(OpenRows(26, 9), TileCenter(4), TileCenter(4));
        Boost far = new Boost(BoostType.Heal, TileCenter(20), TileCenter(4), 5.0);
        game.Boosts.Add(far);
        for (int i = 0; i < 49; i++)
        {
            game.Update(0.1, 0, 0);
        }
        Assert.True(game.Boosts.Contains(far), "still there after 4.9 s");
        game.Update(0.2, 0, 0);
        Assert.False(game.Boosts.Contains(far), "gone after 5 s");
    }

    [Fact]
    public void UsingEmptySlotDoesNothing()
    {
        Game game = BoostGame(OpenRows(26, 9), TileCenter(4), TileCenter(4));
        game.Player.TakeDamage(30);
        game.UseBoost(0, 0.0, 0.0);
        Assert.Equal(70, game.Player.Health); // no boost, no effect
    }

    [Fact]
    public void UsedBoostEmptiesItsSlot()
    {
        Game game = BoostGame(OpenRows(26, 9), TileCenter(4), TileCenter(4));
        GiveBoost(game, BoostType.Heal);
        game.UseBoost(0, 0.0, 0.0);
        Assert.Null(game.GetHeldBoost(0)); // slot 1 is empty after use
    }

    [Fact]
    public void HealRestoresTenHealth()
    {
        Game game = BoostGame(OpenRows(26, 9), TileCenter(4), TileCenter(4));
        game.Player.TakeDamage(50);
        GiveBoost(game, BoostType.Heal);
        game.UseBoost(0, 0.0, 0.0);
        Assert.Equal(60, game.Player.Health); // 50 + 10 = 60
    }

    [Fact]
    public void HealNeverGoesAboveMax()
    {
        Game game = BoostGame(OpenRows(26, 9), TileCenter(4), TileCenter(4));
        game.Player.TakeDamage(5);
        GiveBoost(game, BoostType.Heal);
        game.UseBoost(0, 0.0, 0.0);
        Assert.Equal(100, game.Player.Health); // 95 + 10 is capped at 100
    }

    [Fact]
    public void GhostStartsFiveSecondTimer()
    {
        Game game = BoostGame(OpenRows(26, 9), TileCenter(4), TileCenter(4));
        GiveBoost(game, BoostType.Ghost);
        game.UseBoost(0, 0.0, 0.0);
        AssertNear(5.0, game.GhostTimeRemaining, 0.0001);
    }

    [Fact]
    public void GhostMakesPlayerThirtyPercentFaster()
    {
        Game normal = BoostGame(OpenRows(26, 9), TileCenter(4), TileCenter(4));
        Game ghost = BoostGame(OpenRows(26, 9), TileCenter(4), TileCenter(4));
        GiveBoost(ghost, BoostType.Ghost);
        ghost.UseBoost(0, 0.0, 0.0);
        double normalStart = normal.Player.X;
        double ghostStart = ghost.Player.X;
        normal.Update(0.1, 1, 0);
        ghost.Update(0.1, 1, 0);
        double normalDist = normal.Player.X - normalStart;
        double ghostDist = ghost.Player.X - ghostStart;
        AssertNear(25.0, normalDist, 0.001); // 250 px/s * 0.1 s
        AssertNear(normalDist * 1.3, ghostDist, 0.001); // Ghost moves 1.3x as far
    }

    [Fact]
    public void UsingGhostAgainResetsTimerInsteadOfStacking()
    {
        Game game = BoostGame(OpenRows(26, 9), TileCenter(4), TileCenter(4));
        GiveBoost(game, BoostType.Ghost);
        game.UseBoost(0, 0.0, 0.0);
        game.Update(2.0, 0, 0);
        AssertNear(3.0, game.GhostTimeRemaining, 0.01); // 5 - 2 = 3 s left
        GiveBoost(game, BoostType.Ghost);
        game.UseBoost(0, 0.0, 0.0);
        AssertNear(5.0, game.GhostTimeRemaining, 0.01); // reset to 5, not 3 + 5
    }

    [Fact]
    public void RageStartsFiveSecondTimer()
    {
        Game game = BoostGame(OpenRows(26, 9), TileCenter(4), TileCenter(4));
        GiveBoost(game, BoostType.Rage);
        game.UseBoost(0, 0.0, 0.0);
        AssertNear(5.0, game.RageTimeRemaining, 0.0001);
    }

    [Fact]
    public void RageArrowDealsTwentyPercentMoreDamage()
    {
        Game game = AttackGame(OpenRows(26, 5), 12);
        Enemy target = game.Enemies[0];
        GiveBoost(game, BoostType.Rage);
        game.UseBoost(0, 0.0, 0.0);
        Assert.True(game.TryAttack(target.X, target.Y));
        AssertNear(12.0, game.Arrows[0].Damage, 0.0001); // 10 * 1.2
    }

    [Fact]
    public void NormalArrowDealsTenDamage()
    {
        Game game = AttackGame(OpenRows(26, 5), 12);
        Enemy target = game.Enemies[0];
        Assert.True(game.TryAttack(target.X, target.Y));
        AssertNear(10.0, game.Arrows[0].Damage, 0.0001);
    }

    [Fact]
    public void DashMoves192PixelsOnOpenGround()
    {
        Game game = BoostGame(OpenRows(26, 9), TileCenter(4), TileCenter(4));
        double startX = game.Player.X;
        GiveBoost(game, BoostType.Dash);
        game.UseBoost(0, startX + 500.0, game.Player.Y);
        RunFrames(game, 20);   // 0.33 s, longer than the 0.2 s dash
        AssertNear(startX + 192.0, game.Player.X, 0.01); // 960 px/s * 0.2 s
    }

    [Fact]
    public void DashStopsAtWallAndNeverEndsInsideIt()
    {
        string[] rows = OpenRows(26, 9);
        for (int r = 1; r < 8; r++)
        {
            rows = WithTile(rows, r, 8, '#');   // wall at x 256..288, ~3 tiles ahead
        }
        Game game = BoostGame(rows, TileCenter(4), TileCenter(4));
        double startX = game.Player.X;
        GiveBoost(game, BoostType.Dash);
        game.UseBoost(0, startX + 500.0, game.Player.Y);
        RunFrames(game, 20);
        Player p = game.Player;
        Assert.True(p.X < startX + 192.0, "the wall cut the dash short");
        Assert.True(p.Hitbox.Right <= 256.0, "stopped before the wall");
        Assert.False(game.Map.CollidesWithSolid(p.Hitbox), "never inside the wall");
    }

    [Fact]
    public void DashWithCursorOnPlayerKeepsBoost()
    {
        Game game = BoostGame(OpenRows(26, 9), TileCenter(4), TileCenter(4));
        GiveBoost(game, BoostType.Dash);
        Player p = game.Player;
        game.UseBoost(0, p.X, p.Y);
        Assert.Equal(BoostType.Dash, game.GetHeldBoost(0)!.Type); // nothing to dash toward
    }

    [Fact]
    public void FlashTeleportsToCursorWithinRange()
    {
        Game game = BoostGame(OpenRows(26, 9), TileCenter(4), TileCenter(4));
        double startX = game.Player.X;
        GiveBoost(game, BoostType.Flash);
        game.UseBoost(0, startX + 100.0, game.Player.Y);
        AssertNear(startX + 100.0, game.Player.X, 0.0001); // cursor is within 128 px
    }

    [Fact]
    public void FlashIsLimitedTo128Pixels()
    {
        Game game = BoostGame(OpenRows(26, 9), TileCenter(4), TileCenter(4));
        double startX = game.Player.X;
        GiveBoost(game, BoostType.Flash);
        game.UseBoost(0, startX + 400.0, game.Player.Y);
        AssertNear(startX + 128.0, game.Player.X, 0.0001); // max 128 px
    }

    [Fact]
    public void FlashGoesOverAThinWall()
    {
        string[] rows = OpenRows(26, 9);
        for (int r = 1; r < 8; r++)
        {
            rows = WithTile(rows, r, 6, '#');   // 1-tile wall at x 192..224
        }
        Game game = BoostGame(rows, TileCenter(4), TileCenter(4));   // x = 144
        GiveBoost(game, BoostType.Flash);
        game.UseBoost(0, 144.0 + 128.0, game.Player.Y);
        Player p = game.Player;
        Assert.True(p.Hitbox.Left >= 224.0, "landed on the far side of the wall");
        Assert.False(game.Map.CollidesWithSolid(p.Hitbox), "not inside the wall");
    }

    [Fact]
    public void FlashIntoThickWallLandsOnValidSpot()
    {
        string[] rows = OpenRows(26, 9);
        for (int r = 1; r < 8; r++)
        {
            for (int c = 6; c < 12; c++)
            {
                rows = WithTile(rows, r, c, '#');   // wall x 192..384, wider than 128 px
            }
        }
        Game game = BoostGame(rows, TileCenter(3), TileCenter(4));   // x = 112
        GiveBoost(game, BoostType.Flash);
        game.UseBoost(0, 112.0 + 128.0, game.Player.Y);   // cursor in the wall
        Player p = game.Player;
        Assert.False(game.Map.CollidesWithSolid(p.Hitbox), "never inside a wall");
        Assert.True(p.Hitbox.Right <= 192.0, "stays on the near side");
        Assert.True(p.X > 112.0, "still moved toward the cursor");
    }

    [Fact]
    public void FlashNeverLeavesTheMap()
    {
        Game game = BoostGame(OpenRows(26, 9), TileCenter(2), TileCenter(4));
        GiveBoost(game, BoostType.Flash);
        game.UseBoost(0, -200.0, game.Player.Y);
        Hitbox hb = game.Player.Hitbox;
        Assert.True(hb.Left >= 0.0, "inside the map");
        Assert.False(game.Map.CollidesWithSolid(hb), "not inside the border wall");
    }

    [Fact]
    public void FlashWithNoValidSpotKeepsBoost()
    {
        string[] rows = new string[11];
        for (int r = 0; r < 11; r++)
        {
            rows[r] = "###########";
        }
        rows = WithTile(rows, 5, 5, '.');   // a single open tile, walls far past 128 px
        Game game = BoostGame(rows, TileCenter(5), TileCenter(5));
        double startX = game.Player.X;
        GiveBoost(game, BoostType.Flash);
        game.UseBoost(0, startX + 100.0, game.Player.Y);
        AssertNear(startX, game.Player.X, 0.0001); // player didn't move
        Assert.Equal(BoostType.Flash, game.GetHeldBoost(0)!.Type); // boost not used up
    }

    [Fact]
    public void BoostsDoNothingAfterDefeat()
    {
        Game game = BoostGame(OpenRows(26, 9), TileCenter(4), TileCenter(4));
        GiveBoost(game, BoostType.Heal);
        game.Player.TakeDamage(100);
        game.Update(0.01, 0, 0);   // death ends the run
        game.UseBoost(0, 0.0, 0.0);
        Assert.Equal(0, game.Player.Health); // no healing after losing
    }
}
