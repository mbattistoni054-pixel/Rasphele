using UnityEngine;
using UnityEngine.UI;
using TMPro;
using PatronesAplicados;

public class NEWItemRewardUI : MonoBehaviour
{
    public static NEWItemRewardUI Instance { get; private set; }

    private static readonly Color ExtraordinaryColor = new Color(1f, 0.5f, 0f);

    [Header("Pantalla en ScreenManager")]
    [Tooltip("Arrastra aquí el UIScreen del panel hijo del Cofre Común (Allow Escape Back = desmarcado).")]
    [SerializeField] private UIScreen rewardScreen;

    [Header("Elementos Visuales")]
    public Image itemIcon;
    public Image border;
    public TextMeshProUGUI itemNameText;
    public TextMeshProUGUI itemDescText;
    public TextMeshProUGUI tierText;

    private ItemData _currentItem;
    private PlayerInventory _playerInventory;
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

        rewardScreen.Free();
    }

    private void Start()
    {
        CachePlayerInventory();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void CachePlayerInventory()
    {
        if (_playerInventory != null) return;

        Transform playerTransform = GameManagerRefactored.Instance.Player;
        if (playerTransform != null)
        {
            _playerInventory = playerTransform.GetComponent<PlayerInventory>();
        }
    }

    public void ShowReward(ItemData item)
    {
        if (item == null) return;

        _currentItem = item;
        itemIcon.sprite = item.icon;
        itemNameText.text = item.itemName;
        itemDescText.text = item.description;

        switch (item.tier)
        {
            case ItemTier.Comun:
                SetTierVisuals("COMÚN", Color.cyan);
                break;
            case ItemTier.Raro:
                SetTierVisuals("RARO", Color.magenta);
                break;
            case ItemTier.Extraordinario:
                SetTierVisuals("EXTRAORDINARIO", ExtraordinaryColor);
                break;
        }

        if (!_isOpen)
        {
            _isOpen = true;
            ScreenManager.Instance.Push(rewardScreen);
        }
    }

    private void SetTierVisuals(string label, Color color)
    {
        tierText.text = label;
        tierText.color = color;
        border.color = color;
    }

    public void KeepItem()
    {
        if (_currentItem == null) return;

        CachePlayerInventory();
        _playerInventory.AddItem(_currentItem);
        ClosePanel();
    }

    public void SellItem()
    {
        if (_currentItem == null) return;

        PlayerStatsRefactored.Instance.AddMoney(25);
        ClosePanel();
    }

    private void ClosePanel()
    {
        _currentItem = null;
        _isOpen = false;

        TooltipManager.Instance.HideTooltip();
        ScreenManager.Instance.Pop();
    }
}