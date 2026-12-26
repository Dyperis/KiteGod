using Godot;
using KiteGod.Core;

namespace KiteGod.View;

/// <summary>Draws the tiles. Godot keeps the drawing, so it only redraws on a new map.</summary>
public partial class MapView : Node2D
{
    private readonly Texture2D _ground = GD.Load<Texture2D>("res://assets/Ground.png");
    private readonly Texture2D _wall = GD.Load<Texture2D>("res://assets/Wall.png");
    private readonly Texture2D _river = GD.Load<Texture2D>("res://assets/Water.png");
    private readonly Texture2D _bush = GD.Load<Texture2D>("res://assets/Bush.png");
    private GameMap? _map;

    public void Show(GameMap map)
    {
        if (_map != map)
        {
            _map = map;
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        if (_map == null)
        {
            return;
        }
        for (int r = 0; r < _map.Rows; r++)
        {
            for (int c = 0; c < _map.Cols; c++)
            {
                Texture2D texture = _map.GetTile(r, c) switch
                {
                    TileType.Wall => _wall,
                    TileType.River => _river,
                    TileType.Bush => _bush,
                    _ => _ground
                };
                DrawTexture(texture, new Vector2(c, r) * GameMap.TileSize);
            }
        }
    }
}
