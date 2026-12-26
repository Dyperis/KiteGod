namespace KiteGod.Core;

/// <summary>One stage: a map and its enemies. Everyone who isn't melee is ranged.</summary>
public record Level(GameMap Map, int EnemyCount, int MeleeCount);
