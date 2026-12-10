using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PatronesAplicados
{
    public class CursedChestStructure : MonoBehaviour
    {
        [Header("Maldiciones Posibles")]
        [Tooltip("Arrastra aquí tus ScriptableObjects de DebuffData.")]
        [SerializeField] private List<DebuffData> possibleDebuffs = new List<DebuffData>();

        [Header("Rareza Común")]
        [SerializeField] private bool allowCommon = false;
        [Range(0f, 100f)]
        [SerializeField] private float commonChance = 0f;

        [Header("Rareza Rara")]
        [SerializeField] private bool allowRare = true;
        [Range(0f, 100f)]
        [SerializeField] private float rareChance = 65f;

        [Header("Rareza Extraordinaria")]
        [SerializeField] private bool allowExtraordinary = true;
        [Range(0f, 100f)]
        [SerializeField] private float extraordinaryChance = 35f;

        private bool _isPlayerNear;
        private PlayerDebuffController _nearbyPlayerDebuffs;

        private readonly List<DebuffData> _unappliedBuffer = new List<DebuffData>(4);

        private void OnEnable()
        {
            _isPlayerNear = false;
            _nearbyPlayerDebuffs = null;
        }

        private void Update()
        {
            if (PauseManager.IsPaused) return;

            if (_isPlayerNear && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            {
                OpenCursedChest();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;

            _isPlayerNear = true;
            _nearbyPlayerDebuffs = other.GetComponentInParent<PlayerDebuffController>();

            EventManager.Instance.TriggerEvent(
                GameEventKeys.ShowInteractText,
                "Press E\nCofre Maldito (GRATIS)\nObjeto + Maldición Permanente");
        }

        private void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag("Player")) return;

            _isPlayerNear = false;
            _nearbyPlayerDebuffs = null;
            EventManager.Instance.TriggerEvent(GameEventKeys.ShowInteractText, string.Empty);
        }

        private void OpenCursedChest()
        {
            ItemTier rolledTier = RollEnabledTier();

            ItemData rewardedItem = ItemManager.Instance.GetRandomItem(rolledTier);
            if (rewardedItem != null)
            {
                NEWItemRewardUI.Instance.ShowReward(rewardedItem);
            }

            DebuffData chosenDebuff = PickDebuffForPlayer();
            if (chosenDebuff != null && _nearbyPlayerDebuffs != null)
            {
                _nearbyPlayerDebuffs.ApplyDebuff(chosenDebuff);
            }

            _isPlayerNear = false;
            _nearbyPlayerDebuffs = null;
            EventManager.Instance.TriggerEvent(GameEventKeys.ShowInteractText, string.Empty);
            gameObject.SetActive(false);
        }

        private ItemTier RollEnabledTier()
        {
            float wCommon = allowCommon ? Mathf.Max(0f, commonChance) : 0f;
            float wRare = allowRare ? Mathf.Max(0f, rareChance) : 0f;
            float wExtraordinary = allowExtraordinary ? Mathf.Max(0f, extraordinaryChance) : 0f;

            float totalWeight = wCommon + wRare + wExtraordinary;

            if (totalWeight > 0f)
            {
                float roll = Random.Range(0f, totalWeight);

                if (roll < wCommon) return ItemTier.Comun;
                roll -= wCommon;

                if (roll < wRare) return ItemTier.Raro;
                return ItemTier.Extraordinario;
            }

            if (allowExtraordinary) return ItemTier.Extraordinario;
            if (allowRare) return ItemTier.Raro;
            if (allowCommon) return ItemTier.Comun;

            return ItemTier.Raro;
        }

        private DebuffData PickDebuffForPlayer()
        {
            if (possibleDebuffs == null || possibleDebuffs.Count == 0) return null;

            _unappliedBuffer.Clear();

            if (_nearbyPlayerDebuffs != null)
            {
                for (int i = 0; i < possibleDebuffs.Count; i++)
                {
                    DebuffData candidate = possibleDebuffs[i];
                    if (candidate != null && !_nearbyPlayerDebuffs.HasDebuff(candidate))
                    {
                        _unappliedBuffer.Add(candidate);
                    }
                }
            }

            if (_unappliedBuffer.Count > 0)
            {
                return _unappliedBuffer[Random.Range(0, _unappliedBuffer.Count)];
            }

            return possibleDebuffs[Random.Range(0, possibleDebuffs.Count)];
        }
    }
}