using Godot;
using KiteGod.Core;

namespace KiteGod.View;

/// <summary>The picture of each boost, shared by the map and the HUD.</summary>
public class BoostTextures
{
    private readonly Texture2D _heal = GD.Load<Texture2D>("res://assets/Heal.png");
    private readonly Texture2D _ghost = GD.Load<Texture2D>("res://assets/Ghost.png");
    private readonly Texture2D _rage = GD.Load<Texture2D>("res://assets/Rage.png");
    private readonly Texture2D _dash = GD.Load<Texture2D>("res://assets/Dash.png");
    private readonly Texture2D _flash = GD.Load<Texture2D>("res://assets/Flash.png");

    public Texture2D Get(BoostType type)
    {
        return type switch
        {
            BoostType.Heal => _heal,
            BoostType.Ghost => _ghost,
            BoostType.Rage => _rage,
            BoostType.Dash => _dash,
            _ => _flash
        };
    }
}
