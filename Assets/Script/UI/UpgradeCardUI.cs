using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UpgradeCardUI : MonoBehaviour
{
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text descText;
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private TMP_Text costText;
    [SerializeField] private Button buyButton;
    [SerializeField] private TMP_Text buyButtonLabel;

    private UpgradeManager manager;
    private UpgradeData data;

    public void Bind(UpgradeManager upgradeManager, UpgradeData upgradeData)
    {
        manager = upgradeManager;
        data = upgradeData;

        if (buyButton != null)
        {
            buyButton.onClick.RemoveListener(HandleBuyClicked);
            buyButton.onClick.AddListener(HandleBuyClicked);
        }

        Refresh();
    }

    public void Refresh()
    {
        if (manager == null || data == null)
        {
            gameObject.SetActive(false);
            return;
        }

        gameObject.SetActive(true);

        int lv = manager.GetLevel(data);
        bool unlocked = manager.IsUnlocked(data);
        bool isMax = manager.IsMaxLevel(data);
        int cost = manager.GetNextCost(data);
        bool canBuy = manager.CanBuy(data);

        if (iconImage != null)
        {
            iconImage.sprite = data.icon;
            iconImage.enabled = data.icon != null;
        }
        if (titleText != null) titleText.text = data.title;
        if (descText != null) descText.text = data.description;
        if (levelText != null) levelText.text = $"Lv. {lv}/{data.maxLevel}";

        if (costText != null)
            costText.text = !unlocked ? "ล็อก" : (isMax ? "MAX" : $"{cost} GP");

        if (buyButton != null)
            buyButton.interactable = canBuy;

        if (buyButtonLabel != null)
        {
            if (!unlocked) buyButtonLabel.text = manager.GetLockReason(data);
            else if (isMax) buyButtonLabel.text = "เต็มแล้ว";
            else if (canBuy) buyButtonLabel.text = "ซื้อ";
            else buyButtonLabel.text = "แต้มไม่พอ";
        }
    }

    private void HandleBuyClicked()
    {
        if (manager != null && data != null)
            manager.TryBuy(data);
    }
}