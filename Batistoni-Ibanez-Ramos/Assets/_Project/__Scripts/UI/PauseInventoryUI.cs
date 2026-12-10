using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using PatronesAplicados;
using PatronesAplicados.RealImplementation;

[System.Serializable]
public struct PauseWeaponPanel
{
    public GameObject panelObject;
    public Image weaponIcon;
    public Image[] fireSlots;
    public Image[] impactSlots;
    public Image[] bgFire;
    public Image[] bgImpact;
}

public class PauseInventoryUI : MonoBehaviour
{
    [Header("Configuración de Ítems (Abajo)")]
    public Transform itemsContainer;
    public GameObject itemPrefab;

    [Header("Configuración de Armas (Arriba)")]
    public PauseWeaponPanel[] weaponPanels;

    private readonly List<UpgradeData> _fireUpgradesBuffer = new List<UpgradeData>(8);
    private readonly List<UpgradeData> _impactUpgradesBuffer = new List<UpgradeData>(8);

    private UIScreen _pauseScreen;

    private void Start()
    {
        if (TryGetComponent(out MenuPause menuPause))
        {
            _pauseScreen = menuPause.PauseScreen;
            _pauseScreen.OnActivated += RefreshAll;
        }
    }

    private void OnDestroy()
    {
        if (_pauseScreen != null)
        {
            _pauseScreen.OnActivated -= RefreshAll;
        }
    }

    public void RefreshAll()
    {
        RefreshItems();
        RefreshWeapons();
    }

    private void RefreshItems()
    {
        for (int i = itemsContainer.childCount - 1; i >= 0; i--)
        {
            Destroy(itemsContainer.GetChild(i).gameObject);
        }

        Transform player = GameManagerRefactored.Instance.Player;
        if (player == null) return;

        PlayerInventory inv = player.GetComponent<PlayerInventory>();

        foreach (var kvp in inv.collectedItems)
        {
            ItemData itemData = kvp.Key;
            if (itemData == null) continue;
            int cantidad = kvp.Value;

            GameObject iconObj = Instantiate(itemPrefab, itemsContainer);

            if (iconObj.TryGetComponent(out Image img))
            {
                img.sprite = itemData.icon;
                img.raycastTarget = true;
            }

            TextMeshProUGUI cantText = iconObj.GetComponentInChildren<TextMeshProUGUI>();
            if (cantText != null) cantText.text = "x" + cantidad;

            AddTooltip(iconObj, itemData.itemName, itemData.description);
        }
    }

    private void RefreshWeapons()
    {
        Transform player = GameManagerRefactored.Instance.Player;
        if (player == null) return;

        WeaponBaseRealRefactored[] playerWeapons = player.GetComponentsInChildren<WeaponBaseRealRefactored>();

        for (int i = 0; i < weaponPanels.Length; i++)
        {
            if (i < playerWeapons.Length && playerWeapons[i] != null)
            {
                weaponPanels[i].panelObject.SetActive(true);
                WeaponBaseRealRefactored weapon = playerWeapons[i];
                int captureIndex = i;

                for (int j = 0; j < weaponPanels[captureIndex].bgFire.Length; j++)
                {
                    weaponPanels[captureIndex].bgFire[j].gameObject.SetActive(j < weapon.data.maxFiringUpgrades);
                }

                for (int j = 0; j < weaponPanels[captureIndex].bgImpact.Length; j++)
                {
                    weaponPanels[captureIndex].bgImpact[j].gameObject.SetActive(j < weapon.data.maxImpactUpgrades);
                }

                weaponPanels[captureIndex].weaponIcon.sprite = weapon.data.weaponIcon;

                float finalDamage = weapon.CurrentBaseDamage;
                EventManager.Instance.TriggerEvent<System.Action<PlayerStatsRefactored>>(GameEventKeys.RequestCurrentStats, stats =>
                {
                    if (stats != null) finalDamage *= stats.GetTotalWeaponDamageMultiplier();
                });

                string statsText = $"Daño: {finalDamage:F1}\nTipo: {weapon.CurrentDamageType}\nProb. Crítico: {weapon.CurrentEffects.critChance}%";
                AddTooltip(weaponPanels[captureIndex].weaponIcon.gameObject, weapon.data.weaponName, statsText);

                EventManager.Instance.TriggerEvent<WeaponBaseRealRefactored, System.Action<WeaponUpgradeProfile>>(GameEventKeys.RequestUpgradeProfile, weapon, profile =>
                {
                    if (profile == null) return;

                    _fireUpgradesBuffer.Clear();
                    _impactUpgradesBuffer.Clear();

                    foreach (var kvp in profile.levels)
                    {
                        if (kvp.Key == null) continue;
                        if (kvp.Key.category == UpgradeCategory.Firing) _fireUpgradesBuffer.Add(kvp.Key);
                        else if (kvp.Key.category == UpgradeCategory.Impact) _impactUpgradesBuffer.Add(kvp.Key);
                    }

                    FillUpgradeSlots(weaponPanels[captureIndex].fireSlots, _fireUpgradesBuffer, profile);
                    FillUpgradeSlots(weaponPanels[captureIndex].impactSlots, _impactUpgradesBuffer, profile);
                });
            }
            else
            {
                weaponPanels[i].panelObject.SetActive(false);
            }
        }
    }

    private void FillUpgradeSlots(Image[] slots, List<UpgradeData> upgradesData, WeaponUpgradeProfile profile)
    {
        for (int f = 0; f < slots.Length; f++)
        {
            if (f < upgradesData.Count)
            {
                UpgradeData data = upgradesData[f];
                int currentLevel = profile.levels[data];

                slots[f].gameObject.SetActive(true);
                slots[f].sprite = data.icon;
                slots[f].color = Color.white;

                string desc = "Mejora al máximo";
                if (data.levelDescriptions != null && currentLevel - 1 >= 0 && currentLevel - 1 < data.levelDescriptions.Length)
                {
                    desc = data.levelDescriptions[currentLevel - 1];
                }

                AddTooltip(slots[f].gameObject, $"{data.baseName} (Lvl {currentLevel})", desc);
            }
            else
            {
                slots[f].gameObject.SetActive(false);
            }
        }
    }

    private void AddTooltip(GameObject obj, string title, string description)
    {
        if (!obj.TryGetComponent(out TooltipTrigger tt))
        {
            tt = obj.AddComponent<TooltipTrigger>();
        }

        tt.SetupTooltip(title, description);
    }
}