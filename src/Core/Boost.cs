namespace KiteGod.Core;

public enum BoostType
{
    Heal,
    Ghost,
    Rage,
    Dash,
    Flash
}

/// <summary>A power boost: its kind, where it lies, and how long it stays on the ground.</summary>
public class Boost
{
    private double _timeRemaining;

    public BoostType Type { get; }
    public double X { get; private set; }
    public double Y { get; private set; }
    public Hitbox Hitbox { get; }

    public Boost(BoostType type, double x, double y, double lifetime)
    {
        Type = type;
        X = x;
        Y = y;
        Hitbox = new Hitbox(x, y, 24.0, 24.0);
        _timeRemaining = lifetime;
    }

    public void SetPosition(double x, double y)
    {
        X = x;
        Y = y;
        Hitbox.SetCenter(x, y);
    }

    /// <summary>Counts down its time on the ground. Returns true once it has expired.</summary>
    public bool Tick(double dt)
    {
        _timeRemaining -= dt;
        return _timeRemaining <= 0;
    }
}
