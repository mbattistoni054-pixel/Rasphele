using System.Collections.Generic;
using UnityEngine;

namespace PatronesAplicados
{
    public struct PlayerDebuffModifiers
    {
        public float SpeedMultiplier;
        public float DamageTakenMultiplier;
        public float WeaponDamageMultiplier;
        public float EnemyHealthBonus;
        public float EnemyDamageBonus;

        public static PlayerDebuffModifiers Default => new PlayerDebuffModifiers
        {
            SpeedMultiplier = 1f,
            DamageTakenMultiplier = 1f,
            WeaponDamageMultiplier = 1f,
            EnemyHealthBonus = 0f,
            EnemyDamageBonus = 0f
        };
    }

    public interface IPlayerDebuffStrategy
    {
        void Apply(ref PlayerDebuffModifiers modifiers, float percentageValue, int stackCount);
    }

    public sealed class MovementSlowDebuffStrategy : IPlayerDebuffStrategy
    {
        private const float MinSpeedMultiplier = 0.35f;

        public void Apply(ref PlayerDebuffModifiers modifiers, float percentageValue, int stackCount)
        {
            float factorPerStack = Mathf.Clamp01(1f - (percentageValue / 100f));
            modifiers.SpeedMultiplier *= Mathf.Pow(factorPerStack, stackCount);
            if (modifiers.SpeedMultiplier < MinSpeedMultiplier)
            {
                modifiers.SpeedMultiplier = MinSpeedMultiplier;
            }
        }
    }


    public sealed class DamageVulnerabilityDebuffStrategy : IPlayerDebuffStrategy
    {
        public void Apply(ref PlayerDebuffModifiers modifiers, float percentageValue, int stackCount)
        {
            float factorPerStack = 1f + (percentageValue / 100f);
            modifiers.DamageTakenMultiplier *= Mathf.Pow(factorPerStack, stackCount);
        }
    }

    public sealed class WeaponDamageReductionDebuffStrategy : IPlayerDebuffStrategy
    {
        private const float MinWeaponDamageMultiplier = 0.25f;

        public void Apply(ref PlayerDebuffModifiers modifiers, float percentageValue, int stackCount)
        {
            float factorPerStack = Mathf.Clamp01(1f - (percentageValue / 100f));
            modifiers.WeaponDamageMultiplier *= Mathf.Pow(factorPerStack, stackCount);
            if (modifiers.WeaponDamageMultiplier < MinWeaponDamageMultiplier)
            {
                modifiers.WeaponDamageMultiplier = MinWeaponDamageMultiplier;
            }
        }
    }

    public sealed class EnemyDifficultyBoostDebuffStrategy : IPlayerDebuffStrategy
    {
        public void Apply(ref PlayerDebuffModifiers modifiers, float percentageValue, int stackCount)
        {
            float additiveBonus = (percentageValue / 100f) * stackCount;
            modifiers.EnemyHealthBonus += additiveBonus;
            modifiers.EnemyDamageBonus += additiveBonus;
        }
    }

    public static class PlayerDebuffStrategyRegistry
    {
        private static readonly Dictionary<DebuffType, IPlayerDebuffStrategy> Strategies =
            new Dictionary<DebuffType, IPlayerDebuffStrategy>(4)
            {
                { DebuffType.MovementSlow, new MovementSlowDebuffStrategy() },
                { DebuffType.DamageVulnerability, new DamageVulnerabilityDebuffStrategy() },
                { DebuffType.WeaponDamageReduction, new WeaponDamageReductionDebuffStrategy() },
                { DebuffType.EnemyDifficultyBoost, new EnemyDifficultyBoostDebuffStrategy() }
            };

        public static void RegisterStrategy(DebuffType type, IPlayerDebuffStrategy strategy)
        {
            if (strategy == null) return;
            Strategies[type] = strategy;
        }

        public static bool TryGetStrategy(DebuffType type, out IPlayerDebuffStrategy strategy)
        {
            return Strategies.TryGetValue(type, out strategy);
        }
    }
}