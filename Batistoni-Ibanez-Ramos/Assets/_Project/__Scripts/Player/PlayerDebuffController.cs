using System.Collections.Generic;
using UnityEngine;

namespace PatronesAplicados
{
    public class PlayerDebuffController : MonoBehaviour
    {
        private readonly Dictionary<DebuffData, int> _activeDebuffs = new Dictionary<DebuffData, int>(4);

        public IReadOnlyDictionary<DebuffData, int> ActiveDebuffs => _activeDebuffs;

        public bool HasDebuff(DebuffData debuffData)
        {
            return debuffData != null && _activeDebuffs.ContainsKey(debuffData);
        }

        public void ApplyDebuff(DebuffData debuffData)
        {
            if (debuffData == null) return;

            int newStacks = _activeDebuffs.TryGetValue(debuffData, out int currentStacks)
                ? currentStacks + 1
                : 1;

            _activeDebuffs[debuffData] = newStacks;

            RecalculateDebuffs();

            EventManager.Instance.TriggerEvent(GameEventKeys.PlayerDebuffApplied, debuffData, newStacks);
        }

        public void ClearAllDebuffs()
        {
            _activeDebuffs.Clear();
            PlayerDebuffModifiers defaultMods = PlayerDebuffModifiers.Default;
            PlayerStatsRefactored.Instance.SetDebuffModifiers(defaultMods);
            EventManager.Instance.TriggerEvent(
                GameEventKeys.EnemyDifficultyBonusUpdated,
                defaultMods.EnemyHealthBonus,
                defaultMods.EnemyDamageBonus);
        }

        private void RecalculateDebuffs()
        {
            PlayerDebuffModifiers modifiers = PlayerDebuffModifiers.Default;

            foreach (KeyValuePair<DebuffData, int> kvp in _activeDebuffs)
            {
                if (PlayerDebuffStrategyRegistry.TryGetStrategy(kvp.Key.debuffType, out IPlayerDebuffStrategy strategy))
                {
                    strategy.Apply(ref modifiers, kvp.Key.percentageValue, kvp.Value);
                }
            }

            PlayerStatsRefactored.Instance.SetDebuffModifiers(modifiers);
            EventManager.Instance.TriggerEvent(
                GameEventKeys.EnemyDifficultyBonusUpdated,
                modifiers.EnemyHealthBonus,
                modifiers.EnemyDamageBonus);
        }
    }
}