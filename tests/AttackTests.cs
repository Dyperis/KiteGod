using KiteGod.Core;
using Xunit;
using static KiteGod.Tests.TestHelpers;

namespace KiteGod.Tests;

public class AttackTests
{
    // ---- Attack: firing rules in Game.TryAttack. ----
    // Expected values come from the decision log: range 600 px, cooldown 1.0 s,
    // no shot while hidden, while moving (WASD), without a clear line of sight,
    // or with no enemy at/near the cursor (48 px).

    [Fact]
    public void AttackFiresAtEnemyInRangeWithClearLine()
    {
        Game game = AttackGame(OpenRows(26, 5), 12);   // 320 px away
        Enemy target = game.Enemies[0];
        Assert.True(game.TryAttack(target.X, target.Y), "enemy 320 px away with nothing in between can be shot");
        Assert.Single(game.Arrows); // one arrow is fired
    }

    [Fact]
    public void AttackAimsAtEnemyNearCursor()
    {
        Game game = AttackGame(OpenRows(26, 5), 12);
        Enemy target = game.Enemies[0];
        // cursor 40 px from the enemy's center: inside the 48 px pickup radius.
        Assert.True(game.TryAttack(target.X, target.Y + 40.0), "an enemy within 48 px of the cursor is picked as the target");
    }

    [Fact]
    public void AttackWithNoEnemyNearCursorFails()
    {
        Game game = AttackGame(OpenRows(26, 5), 12);
        Enemy target = game.Enemies[0];
        Assert.False(game.TryAttack(target.X - 200.0, target.Y), "cursor 200 px from every enemy picks no target");
        Assert.Empty(game.Arrows); // no arrow is fired
    }

    [Fact]
    public void SecondShotWithinCooldownFails()
    {
        Game game = AttackGame(OpenRows(26, 5), 12);
        Enemy target = game.Enemies[0];
        Assert.True(game.TryAttack(target.X, target.Y));
        Assert.False(game.TryAttack(target.X, target.Y), "a second shot right away is blocked by the 1 s cooldown");
        Assert.Single(game.Arrows); // still only one arrow
    }

    [Fact]
    public void ShotAllowedAgainAfterCooldown()
    {
        Game game = AttackGame(OpenRows(26, 5), 12);
        Enemy target = game.Enemies[0];
        Assert.True(game.TryAttack(target.X, target.Y));
        game.Update(1.0, 0, 0);   // 1 s passes, player stands still
        Assert.True(game.TryAttack(target.X, target.Y), "after 1 s the cooldown is over");
    }

    [Fact]
    public void AttackOutOfRangeFails()
    {
        Game game = AttackGame(OpenRows(26, 5), 22);   // 640 px away
        Enemy target = game.Enemies[0];
        Assert.False(game.TryAttack(target.X, target.Y), "an enemy 640 px away is outside the 600 px range");
    }

    [Fact]
    public void AttackJustInsideRangeWorks()
    {
        Game game = AttackGame(OpenRows(26, 5), 20);   // 576 px away
        Enemy target = game.Enemies[0];
        Assert.True(game.TryAttack(target.X, target.Y), "an enemy 576 px away is inside the 600 px range");
    }

    [Fact]
    public void WallBetweenPlayerAndEnemyBlocksShot()
    {
        string[] rows = OpenRows(26, 5);
        for (int r = 1; r < 4; r++)
        {
            rows = WithTile(rows, r, 7, '#');   // wall column between them
        }
        Game game = AttackGame(rows, 12);
        Enemy target = game.Enemies[0];
        Assert.False(game.TryAttack(target.X, target.Y), "a wall on the line to the target blocks the shot");
    }

    [Fact]
    public void CannotAttackWhileHiddenInBush()
    {
        string[] rows = WithTile(OpenRows(26, 5), 2, 2, 'B');   // bush under player
        Game game = AttackGame(rows, 12);
        game.Update(0.01, 0, 0);   // hidden is decided during update
        Enemy target = game.Enemies[0];
        Assert.False(game.TryAttack(target.X, target.Y), "the player can't attack from inside a bush");
    }

    [Fact]
    public void CannotAttackWhileMovingWithWasd()
    {
        Game game = AttackGame(OpenRows(26, 5), 12);
        game.Update(0.01, 1, 0);   // a move key is held this tick
        Enemy target = game.Enemies[0];
        Assert.False(game.TryAttack(target.X, target.Y), "no shot while a WASD key is held");
    }

    [Fact]
    public void CanAttackAfterStoppingWasd()
    {
        Game game = AttackGame(OpenRows(26, 5), 12);
        game.Update(0.01, 1, 0);
        game.Update(0.01, 0, 0);   // keys released
        Enemy target = game.Enemies[0];
        Assert.True(game.TryAttack(target.X, target.Y), "standing still again allows the shot");
    }

    [Fact]
    public void CannotAttackOnTitleScreen()
    {
        Game game = new Game();   // still on the title screen
        Assert.False(game.TryAttack(100.0, 100.0), "no attacking before the game starts");
    }
}
