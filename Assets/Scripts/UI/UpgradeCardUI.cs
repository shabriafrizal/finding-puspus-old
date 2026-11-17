using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One clickable card inside the StageUpgradeUI panel. Setup() fills in the
/// texts/icon and rebinds the button to report the picked UpgradeData.
/// </summary>
public class UpgradeCardUI : MonoBehaviour
{
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text categoryText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private Image iconImage;
    [SerializeField] private Button button;

    private UpgradeData data;
    private Action<UpgradeData> onSelect;

    public void Setup(UpgradeData upgradeData, string categoryLabel, string description, Action<UpgradeData> onSelectedCallback)
    {
        data = upgradeData;
        onSelect = onSelectedCallback;

        if (data == null)
            return;

        if (titleText != null) titleText.text = data.upgradeName;
        if (categoryText != null) categoryText.text = categoryLabel;
        if (descriptionText != null) descriptionText.text = description;

        if (iconImage != null)
        {
            iconImage.sprite = data.icon;
            iconImage.enabled = data.icon != null;
        }

        if (button != null)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => onSelect?.Invoke(data));
        }
    }
}
