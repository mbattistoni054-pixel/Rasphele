using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace PatronesAplicados
{
    [Serializable]
    public struct DebuffIconSlot
    {
        public GameObject slotRoot;
        public Image iconImage;
        public TextMeshProUGUI stackText;
    }

    public class DebuffHUDPanel : MonoBehaviour
    {
        [Header("Slots de Íconos de Maldiciones en el HUD")]
        [SerializeField] private DebuffIconSlot[] slots;

        private readonly Dictionary<DebuffData, int> _debuffToSlotIndex = new Dictionary<DebuffData, int>(4);
        private TooltipTrigger[] _slotTooltips;
        private int _nextFreeSlot;

        private void Awake()
        {
            _slotTooltips = new TooltipTrigger[slots.Length];

            for (int i = 0; i < slots.Length; i++)
            {
                slots[i].slotRoot.SetActive(false);

                TooltipTrigger tt = slots[i].slotRoot.GetComponent<TooltipTrigger>();
                if (tt == null) tt = slots[i].slotRoot.AddComponent<TooltipTrigger>();
                _slotTooltips[i] = tt;
            }
        }

        private void Start()
        {
            EventManager.Instance.StartListening<DebuffData, int>(GameEventKeys.PlayerDebuffApplied, OnDebuffApplied);
        }

        private void OnDestroy()
        {
            if (EventManager.Instance != null)
            {
                EventManager.Instance.StopListening<DebuffData, int>(GameEventKeys.PlayerDebuffApplied, OnDebuffApplied);
            }
        }

        private void OnDebuffApplied(DebuffData debuff, int stacks)
        {
            if (debuff == null) return;

            if (!_debuffToSlotIndex.TryGetValue(debuff, out int slotIndex))
            {
                if (_nextFreeSlot >= slots.Length) return;
                slotIndex = _nextFreeSlot++;
                _debuffToSlotIndex[debuff] = slotIndex;
            }

            DebuffIconSlot slot = slots[slotIndex];
            slot.slotRoot.SetActive(true);
            slot.iconImage.sprite = debuff.icon;

            if (slot.stackText != null)
            {
                slot.stackText.text = stacks > 1 ? $"x{stacks}" : string.Empty;
            }

            string title = stacks > 1 ? $"{debuff.debuffName} (x{stacks})" : debuff.debuffName;
            _slotTooltips[slotIndex].SetupTooltip(title, debuff.description);
        }
    }
}