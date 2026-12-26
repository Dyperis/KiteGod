using KiteGod.Core;
using Xunit;
using static KiteGod.Tests.TestHelpers;

namespace KiteGod.Tests;

public class MovementTests
{
    // ---- River: a RIVER tile under the player's center halves the speed. ----

    [Fact]
    public void PlayerMovesFullDistanceOnGround()
    {
        Game game = StartGameOn(new string[] { "......", "......", "......",
                "......", "......", "......" }, 96.0, 96.0);
        // baseSpeed 250 px/s * dt 0.1 = 25 px on plain ground.
        game.Update(0.1, 1, 0);
        AssertNear(96.0 + 25.0, game.Player.X, 0.001); // ground keeps the full base speed
    }

    [Fact]
    public void PlayerMovesHalfDistanceOnRiver()
    {
        Game game = StartGameOn(new string[] { "......", "......", "......",
                "..~...", "......", "......" }, 80.0, 112.0);
        // Center (80, 112) sits in tile (row 3, col 2): x 64..96, y 96..128,
        // which is the '~'. Same dt and direction as the ground test, so the
        // expected distance is half: 250 * 0.1 * 0.5 = 12.5 px.
        game.Update(0.1, 1, 0);
        AssertNear(80.0 + 12.5, game.Player.X, 0.001); // a river tile halves the per-tick move
    }

    [Fact]
    public void RiverMoveIsHalfOfGroundMoveForSameDt()
    {
        Game onGround = StartGameOn(new string[] { "......", "......", "......",
                "......", "......", "......" }, 96.0, 96.0);
        Game onRiver = StartGameOn(new string[] { "......", "......", "......",
                "..~...", "......", "......" }, 80.0, 112.0);
        onGround.Update(0.1, 1, 0);
        onRiver.Update(0.1, 1, 0);
        double groundDist = onGround.Player.X - 96.0;
        double riverDist = onRiver.Player.X - 80.0;
        AssertNear(groundDist / 2.0, riverDist, 0.001); // the river covers half the distance the ground covers in the same dt
    }
}
