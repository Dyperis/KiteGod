using KiteGod.Core;
using Xunit;
using static KiteGod.Tests.TestHelpers;

namespace KiteGod.Tests;

public class HitboxTests
{
    // Edges are derived from center +/- half-extents.
    [Fact]
    public void EdgesAreDerivedFromCenterAndHalfExtents()
    {
        Hitbox b = new Hitbox(10, 20, 30, 40);
        Assert.Equal(-5, b.Left);
        Assert.Equal(25, b.Right);
        Assert.Equal(0, b.Top);
        Assert.Equal(40, b.Bottom);
    }

    // Genuine intersection of positive area.
    [Fact]
    public void OverlapsWithPositiveArea()
    {
        Hitbox a = new Hitbox(0, 0, 10, 10);
        // Centers 8 apart with half-widths 5+5=10 => 2px of overlap.
        Hitbox b = new Hitbox(8, 0, 10, 10);
        Assert.True(a.Overlaps(b));
        Assert.True(b.Overlaps(a), "overlaps must be symmetric");
        Assert.True(a.Overlaps(a), "a box overlaps itself");
    }

    // Containment: small box fully inside big box still overlaps.
    [Fact]
    public void ContainmentCountsAsOverlap()
    {
        Hitbox big = new Hitbox(0, 0, 20, 20);
        Hitbox small = new Hitbox(1, 1, 2, 2);
        Assert.True(big.Overlaps(small));
        Assert.True(small.Overlaps(big));
    }

    [Fact]
    public void DisjointBoxesDoNotOverlap()
    {
        Hitbox a = new Hitbox(0, 0, 10, 10);
        Hitbox far = new Hitbox(50, 0, 10, 10);
        Assert.False(a.Overlaps(far));
    }

    // Touching along an edge or only at a corner must NOT count as overlapping.
    [Fact]
    public void TouchingIsNotOverlap()
    {
        Hitbox a = new Hitbox(0, 0, 10, 10); // right=5, bottom=5

        // Sharing a vertical edge (a.right == b.left).
        Hitbox right = new Hitbox(10, 0, 10, 10); // left=5
        Assert.False(a.Overlaps(right), "shared vertical edge");

        // Sharing a horizontal edge (a.bottom == c.top).
        Hitbox below = new Hitbox(0, 10, 10, 10); // top=5
        Assert.False(a.Overlaps(below), "shared horizontal edge");

        // Meeting only at a corner (a.right==d.left and a.bottom==d.top).
        Hitbox corner = new Hitbox(10, 10, 10, 10); // left=5, top=5
        Assert.False(a.Overlaps(corner), "shared corner");
    }

    // tileCols: exact-boundary right edge must not pull in the next column.
    [Fact]
    public void TileColsExactBoundary()
    {
        // left=64, right=96 with tileSize=32 => exactly column 2 only.
        Hitbox b = new Hitbox(80, 0, 32, 10);
        Assert.Equal(new int[] { 2 }, b.TileCols(32));
        // firstCol/lastCol agree with the array bounds.
        Assert.Equal(2, b.FirstCol(32));
        Assert.Equal(2, b.LastCol(32));
    }

    [Fact]
    public void TileColsStraddle()
    {
        // left=80, right=112 straddles columns 2 and 3.
        Hitbox s = new Hitbox(96, 0, 32, 10);
        Assert.Equal(new int[] { 2, 3 }, s.TileCols(32));
    }

    // tileRows: same boundary rule on the vertical axis.
    [Fact]
    public void TileRowsTwoRows()
    {
        // top=64, bottom=128 => rows 2 and 3; boundary 128 must NOT add row 4.
        Hitbox b = new Hitbox(0, 96, 10, 64);
        Assert.Equal(new int[] { 2, 3 }, b.TileRows(32));
    }

    [Fact]
    public void TileRowsExactBoundary()
    {
        // top=64, bottom=96 => exactly row 2.
        Hitbox one = new Hitbox(0, 80, 10, 32);
        Assert.Equal(new int[] { 2 }, one.TileRows(32));
    }

    // A box sitting strictly inside a single tile covers exactly that tile.
    [Fact]
    public void SingleTileInside()
    {
        // Entire box within col 3 / row 3 (x 96..128, y 96..128).
        Hitbox b = new Hitbox(104, 104, 8, 8);
        Assert.Equal(new int[] { 3 }, b.TileCols(32));
        Assert.Equal(new int[] { 3 }, b.TileRows(32));
    }

    [Fact]
    public void NegativeCoordinates()
    {
        Hitbox a = new Hitbox(0, 0, 10, 10);
        Assert.Equal(new int[]{-1, 0}, a.TileCols(32));
    }
}
