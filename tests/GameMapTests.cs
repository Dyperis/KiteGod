using KiteGod.Core;
using Xunit;
using static KiteGod.Tests.TestHelpers;

namespace KiteGod.Tests;

public class GameMapTests
{
    // ---- GameMap: fromText loads each shipped map at its 44 x 24 size. ----

    [Fact]
    public void FromTextLoadsMap01As44By24()
    {
        GameMap map = GameMap.FromText(Maps.Map01);
        Assert.Equal(24, map.Rows); // MAP_01 row count
        Assert.Equal(44, map.Cols); // MAP_01 column count
    }

    [Fact]
    public void FromTextLoadsMap02As44By24()
    {
        GameMap map = GameMap.FromText(Maps.Map02);
        Assert.Equal(24, map.Rows); // MAP_02 row count
        Assert.Equal(44, map.Cols); // MAP_02 column count
    }

    [Fact]
    public void FromTextLoadsMap03As44By24()
    {
        GameMap map = GameMap.FromText(Maps.Map03);
        Assert.Equal(24, map.Rows); // MAP_03 row count
        Assert.Equal(44, map.Cols); // MAP_03 column count
    }

    // ---- GameMap: malformed text input is rejected. ----

    [Fact]
    public void FromTextThrowsOnUnevenRows()
    {
        string[] rows = { "......", "....." };
        Assert.Throws<ArgumentException>(() => GameMap.FromText(rows)); // a short row must not silently produce a jagged grid
    }

    [Fact]
    public void FromTextThrowsOnUnknownCharacter()
    {
        string[] rows = { "..X.." };
        Assert.Throws<ArgumentException>(() => GameMap.FromText(rows)); // only ., #, ~ and B are valid tile characters
    }

    // ---- GameMap: off-map pixel lookups return null. ----

    [Fact]
    public void GetTileAtPixelReturnsNullOutsideMap()
    {
        GameMap map = GameMap.FromText(Maps.Map01);
        Assert.Null(map.GetTileAtPixel(-1, 100)); // left of the map
        Assert.Null(map.GetTileAtPixel(100, -1)); // above the map
        Assert.Null(map.GetTileAtPixel(map.Width, 100)); // right of the map
        Assert.Null(map.GetTileAtPixel(100, map.Height)); // below the map
    }

    // ---- GameMap.CollidesWithSolid. ----

    [Fact]
    public void CollidesWithSolidIsFalseOnOpenGround()
    {
        GameMap map = GameMap.FromText(new string[] { "......", "......" });
        // Box centered inside tile (row 1, col 3): fully on ground, no wall near.
        Hitbox box = new Hitbox(3 * GameMap.TileSize + GameMap.TileSize / 2.0,
                GameMap.TileSize + GameMap.TileSize / 2.0, 24, 30);
        Assert.False(map.CollidesWithSolid(box));
    }

    [Fact]
    public void CollidesWithSolidIsTrueWhenBoxEntersWallByOnePixel()
    {
        GameMap map = GameMap.FromText(new string[] { ".....", "..#..", "....." });
        // The wall at (row 1, col 2) spans x 64..96, y 32..64. A 24x30 box
        // centered at (53, 48) has right=65, top=33, bottom=63: it pokes 1 px
        // into the wall, so the overlap has positive area and must collide.
        Hitbox box = new Hitbox(53, 48, 24, 30);
        Assert.True(map.CollidesWithSolid(box), "a 1 px penetration of a wall tile counts as a collision");
    }

    [Fact]
    public void CollidesWithSolidIsFalseWhenBoxHangsOffTheMapEdge()
    {
        GameMap map = GameMap.FromText(new string[] { ".....", ".....", "....." });
        // Ground-only map, tile edge 32, width 5*32=160. Off-map cells are not
        // solids, so leaving the grid must not report a wall collision.
        Hitbox halfOut = new Hitbox(map.Width + 5, 48, 24, 30);
        Assert.False(map.CollidesWithSolid(halfOut), "half of the box off the right edge");
        Hitbox fullyOut = new Hitbox(map.Width + 40, 48, 24, 30);
        Assert.False(map.CollidesWithSolid(fullyOut), "the whole box off the right edge");
    }
}
