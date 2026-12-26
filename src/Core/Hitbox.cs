using System;

namespace KiteGod.Core;

/// <summary>
/// A center-based box in map pixels. The center follows a moving entity; the
/// size never changes.
/// </summary>
public class Hitbox
{
    public double CenterX { get; private set; }
    public double CenterY { get; private set; }
    public double Width { get; }
    public double Height { get; }

    public Hitbox(double centerX, double centerY, double width, double height)
    {
        CenterX = centerX;
        CenterY = centerY;
        Width = width;
        Height = height;
    }

    public double Left => CenterX - Width / 2.0;
    public double Right => CenterX + Width / 2.0;
    public double Top => CenterY - Height / 2.0;
    public double Bottom => CenterY + Height / 2.0;

    public void SetCenter(double x, double y)
    {
        CenterX = x;
        CenterY = y;
    }

    /// <summary>True when the boxes share some area. Touching edges don't count.</summary>
    public bool Overlaps(Hitbox other)
    {
        return Left < other.Right && Right > other.Left
            && Top < other.Bottom && Bottom > other.Top;
    }

    // Tile coverage. A right/bottom edge exactly on a tile boundary does not
    // reach into the next tile.
    public int FirstCol(int tileSize) => (int)Math.Floor(Left / tileSize);
    public int LastCol(int tileSize) => (int)Math.Ceiling(Right / tileSize) - 1;
    public int FirstRow(int tileSize) => (int)Math.Floor(Top / tileSize);
    public int LastRow(int tileSize) => (int)Math.Ceiling(Bottom / tileSize) - 1;

    public int[] TileCols(int tileSize) => RangeInclusive(FirstCol(tileSize), LastCol(tileSize));
    public int[] TileRows(int tileSize) => RangeInclusive(FirstRow(tileSize), LastRow(tileSize));

    private static int[] RangeInclusive(int low, int high)
    {
        if (low > high)
        {
            return Array.Empty<int>();
        }
        int[] result = new int[high - low + 1];
        for (int i = 0; i < result.Length; i++)
        {
            result[i] = low + i;
        }
        return result;
    }
}
