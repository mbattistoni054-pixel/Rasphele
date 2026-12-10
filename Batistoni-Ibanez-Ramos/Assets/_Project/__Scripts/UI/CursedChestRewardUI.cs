using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace PatronesAplicados
{
    public class CursedChestRewardUI : MonoBehaviour
    {
        public static CursedChestRewardUI Instance { get; private set; }

        private static readonly Color ExtraordinaryColor = new Color(1f, 0.5f, 0f);

        [Header("Contenedor Principal")]
        [SerializeField] private GameObject panel;

        [Header("Objeto Obtenido")]
        [SerializeField] private Image itemIcon;
        [SerializeField] private TextMeshProUGUI itemNameText;

        [Header("Maldición (Debuff)")]
        [SerializeField] private Image debuffIcon;
        [SerializeField] private TextMeshProUGUI debuffNameText;

        private TooltipTrigger _itemTooltip;
        private TooltipTrigger _debuffTooltip;

        private ItemData _currentItem;
        private DebuffData _currentDebuff;
        private PlayerInventory _playerInventory;
        private PlayerDebuffController _playerDebuffs;
        private bool _isOpen;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            itemIcon.raycastTarget = true;
            if (!itemIcon.TryGetComponent(out _itemTooltip))
            {
                _itemTooltip = itemIcon.gameObject.AddComponent<TooltipTrigger>();
            }

            debuffIcon.raycastTarget = true;
            if (!debuffIcon.TryGetComponent(out _debuffTooltip))
            {
                _debuffTooltip = debuffIcon.gameObject.AddComponent<TooltipTrigger>();
            }

            panel.SetActive(false);
        }

        private void Start()
        {
            CachePlayerComponents();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void CachePlayerComponents()
        {
            if (_playerInventory != null && _playerDebuffs != null) return;

            Transform playerTransform = GameManagerRefactored.Instance.Player;
            if (playerTransform == null) return;

            _playerInventory = playerTransform.GetComponent<PlayerInventory>();
            _playerDebuffs = playerTransform.GetComponent<PlayerDebuffController>();
        }
        public void ShowReward(ItemData item, DebuffData debuff)
        {
            if (item == null && debuff == null) return;

            _currentItem = item;
            _currentDebuff = debuff;

            if (item != null)
            {
                itemIcon.sprite = item.icon;
                itemNameText.text = item.itemName;
                itemNameText.color = GetTierColor(item.tier);
                _itemTooltip.SetupTooltip(item.itemName, item.description);
            }

            if (debuff != null)
            {
                debuffIcon.sprite = debuff.icon;
                debuffNameText.text = debuff.debuffName;
                _debuffTooltip.SetupTooltip(debuff.debuffName, debuff.description);
            }

            panel.SetActive(true);

            if (!_isOpen)
            {
                _isOpen = true;
                EventManager.Instance.TriggerEvent(GameEventKeys.PauseRequested);
            }
        }
        public void AcceptReward()
        {
            if (!_isOpen) return;

            CachePlayerComponents();

            if (_currentItem != null)
            {
                _playerInventory.AddItem(_currentItem);
            }

            if (_currentDebuff != null)
            {
                _playerDebuffs.ApplyDebuff(_currentDebuff);
            }

            ClosePanel();
        }

        private void ClosePanel()
        {
            _currentItem = null;
            _currentDebuff = null;
            _isOpen = false;

            TooltipManager.Instance.HideTooltip();
            panel.SetActive(false);

            EventManager.Instance.TriggerEvent(GameEventKeys.ResumeRequested);
        }

        private static Color GetTierColor(ItemTier tier)
        {
            switch (tier)
            {
                case ItemTier.Comun: return Color.cyan;
                case ItemTier.Raro: return Color.magenta;
                case ItemTier.Extraordinario: return ExtraordinaryColor;
                default: return Color.white;
            }
        }
    }
}