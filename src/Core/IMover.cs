namespace KiteGod.Core;

/// <summary>Anything a <see cref="PathFollower"/> can steer.</summary>
public interface IMover
{
    double X { get; }
    double Y { get; }
    Hitbox Hitbox { get; }

    /// <summary>One step straight toward the point. Returns false once it has arrived.</summary>
    bool MoveTowards(double targetX, double targetY, double dt);

    void SetPosition(double x, double y);
}
