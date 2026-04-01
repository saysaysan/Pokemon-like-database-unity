using System.Collections.Generic;

public static class TypeChart
{
    private static readonly Dictionary<(MonsterType attacker, MonsterType defender), float> effectivenessTable =
        new Dictionary<(MonsterType attacker, MonsterType defender), float>
    {
        // Fire
        { (MonsterType.Fire, MonsterType.Grass), 2f },
        { (MonsterType.Fire, MonsterType.Ice), 2f },
        { (MonsterType.Fire, MonsterType.Water), 0.5f },
        { (MonsterType.Fire, MonsterType.Fire), 0.5f },
        { (MonsterType.Fire, MonsterType.Rock), 0.5f },

        // Water
        { (MonsterType.Water, MonsterType.Fire), 2f },
        { (MonsterType.Water, MonsterType.Ground), 2f },
        { (MonsterType.Water, MonsterType.Rock), 2f },
        { (MonsterType.Water, MonsterType.Grass), 0.5f },
        { (MonsterType.Water, MonsterType.Water), 0.5f },

        // Grass
        { (MonsterType.Grass, MonsterType.Water), 2f },
        { (MonsterType.Grass, MonsterType.Ground), 2f },
        { (MonsterType.Grass, MonsterType.Rock), 2f },
        { (MonsterType.Grass, MonsterType.Fire), 0.5f },
        { (MonsterType.Grass, MonsterType.Grass), 0.5f },
        { (MonsterType.Grass, MonsterType.Flying), 0.5f },

        // Electric
        { (MonsterType.Electric, MonsterType.Water), 2f },
        { (MonsterType.Electric, MonsterType.Flying), 2f },
        { (MonsterType.Electric, MonsterType.Grass), 0.5f },
        { (MonsterType.Electric, MonsterType.Electric), 0.5f },
        { (MonsterType.Electric, MonsterType.Ground), 0f },

        // Ground
        { (MonsterType.Ground, MonsterType.Electric), 2f },
        { (MonsterType.Ground, MonsterType.Fire), 2f },
        { (MonsterType.Ground, MonsterType.Rock), 2f },
        { (MonsterType.Ground, MonsterType.Grass), 0.5f },
        { (MonsterType.Ground, MonsterType.Flying), 0f }
    };

    public static float GetEffectiveness(MonsterType attacker, MonsterType defender)
    {
        if (attacker == MonsterType.None || defender == MonsterType.None)
        {
            return 1f;
        }

        if (effectivenessTable.TryGetValue((attacker, defender), out float multiplier))
        {
            return multiplier;
        }

        return 1f;
    }
}
