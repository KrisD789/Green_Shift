using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ShopPanelUI : MonoBehaviour
{
    [Header("การอ้างอิง")]
    [SerializeField] private UpgradeManager upgradeManager;
    [SerializeField] private GameObject summaryContent;
    [SerializeField] private GameObject shopContent;
    [SerializeField] private TMP_Text greenPointsText;

    [Header("สร้างการ์ดอัตโนมัติ")]
    [SerializeField] private Transform cardContainer;
    [SerializeField] private UpgradeCardUI cardPrefab;
    [Tooltip("ติ๊กถ้าต้องการซ่อนการ์ดที่ยังไม่ปลดล็อกแทนการแสดงเป็นปุ่มล็อก")]
    [SerializeField] private bool hideLockedUpgrades = false;

    private readonly List<UpgradeCardUI> spawnedCards = new List<UpgradeCardUI>();

    private void OnEnable()
    {
        if (upgradeManager != null) upgradeManager.OnUpgradesChanged += HandleUpgradesChanged;
        ShowSummaryView();
    }

    private void OnDisable()
    {
        if (upgradeManager != null) upgradeManager.OnUpgradesChanged -= HandleUpgradesChanged;
    }

    private void HandleUpgradesChanged()
    {
        if (shopContent != null && shopContent.activeSelf)
            RefreshUI();
    }

    public void ShowSummaryView()
    {
        if (summaryContent != null) summaryContent.SetActive(true);
        if (shopContent != null) shopContent.SetActive(false);
    }

    public void ShowShopView()
    {
        if (summaryContent != null) summaryContent.SetActive(false);
        if (shopContent != null) shopContent.SetActive(true);
        RefreshUI();
    }

    public void RefreshUI()
    {
        if (upgradeManager == null) return;

        if (greenPointsText != null)
            greenPointsText.text = $"Green Points: {upgradeManager.CurrentGreenPoints} GP";

        RebuildCards();
    }

    private void RebuildCards()
    {
        for (int i = 0; i < spawnedCards.Count; i++)
        {
            if (spawnedCards[i] != null)
                Destroy(spawnedCards[i].gameObject);
        }
        spawnedCards.Clear();

        if (cardPrefab == null || cardContainer == null || upgradeManager.Catalog == null) return;

        var catalog = upgradeManager.Catalog;
        for (int i = 0; i < catalog.Count; i++)
        {
            UpgradeData data = catalog[i];
            if (data == null) continue;
            if (hideLockedUpgrades && !upgradeManager.IsUnlocked(data)) continue;

            UpgradeCardUI card = Instantiate(cardPrefab, cardContainer);
            card.Bind(upgradeManager, data);
            spawnedCards.Add(card);
        }
    }
}