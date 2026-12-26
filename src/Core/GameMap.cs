using System;

namespace KiteGod.Core;

/// <summary>The tile grid of one stage, plus the collision questions asked of it.</summary>
public class GameMap
{
    public const int TileSize = 32;

    private readonly TileType[,] _tiles;

    public int Rows { get; }
    public int Cols { get; }
    public int Width => Cols * TileSize;
    public int Height => Rows * TileSize;

    private GameMap(TileType[,] tiles)
    {
        _tiles = tiles;
        Rows = tiles.GetLength(0);
        Cols = tiles.GetLength(1);
    }

    /// <summary>Builds a map from text rows: . ground, # wall, ~ river, B bush.</summary>
    public static GameMap FromText(string[] rows)
    {
        int cols = rows.Length > 0 ? rows[0].Length : 0;
        TileType[,] tiles = new TileType[rows.Length, cols];
        for (int r = 0; r < rows.Length; r++)
        {
            if (rows[r].Length != cols)
            {
                throw new ArgumentException($"Row {r} has length {rows[r].Length}, expected {cols}");
            }
            for (int c = 0; c < cols; c++)
            {
                tiles[r, c] = CharToTile(rows[r][c]);
            }
        }
        return new GameMap(tiles);
    }

    private static TileType CharToTile(char ch)
    {
        return ch switch
        {
            '.' => TileType.Ground,
            '#' => TileType.Wall,
            '~' => TileType.River,
            'B' => TileType.Bush,
            _ => throw new ArgumentException($"Unknown tile character: '{ch}'")
        };
    }

    public bool InBounds(int row, int col)
    {
        return row >= 0 && row < Rows && col >= 0 && col < Cols;
    }

    public TileType GetTile(int row, int col) => _tiles[row, col];

    /// <summary>The tile under a map pixel, or null outside the map.</summary>
    public TileType? GetTileAtPixel(double x, double y)
    {
        int row = (int)Math.Floor(y / TileSize);
        int col = (int)Math.Floor(x / TileSize);
        return InBounds(row, col) ? _tiles[row, col] : null;
    }

    /// <summary>True when the box overlaps a wall tile. Outside the map is not a wall.</summary>
    public bool CollidesWithSolid(Hitbox box)
    {
        // Every tile in this range shares area with the box, so a wall in it is a hit.
        int firstCol = Math.Max(0, box.FirstCol(TileSize));
        int lastCol = Math.Min(Cols - 1, box.LastCol(TileSize));
        int firstRow = Math.Max(0, box.FirstRow(TileSize));
        int lastRow = Math.Min(Rows - 1, box.LastRow(TileSize));
        for (int r = firstRow; r <= lastRow; r++)
        {
            for (int c = firstCol; c <= lastCol; c++)
            {
                if (_tiles[r, c] == TileType.Wall)
                {
                    return true;
                }
            }
        }
        return false;
    }
}
