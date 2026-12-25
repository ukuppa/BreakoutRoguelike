using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UpgradeDraftUI : MonoBehaviour
{
    [Serializable]
    public class UpgradeCardSlot
    {
        public Button button;
        public Image iconImage;
        public TMP_Text titleText;
        public TMP_Text descriptionText;
    }

    [Header("Draft Header (Optional)")]
    [SerializeField] private TMP_Text headerText;

    [Header("3 Upgrade Card Slots")]
    [SerializeField] private UpgradeCardSlot[] cards = new UpgradeCardSlot[3];

    public void ShowChoices(string headerMessage, UpgradeOption[] choices, Action<UpgradeOption> onSelected)
    {
        gameObject.SetActive(true);

        if (headerText != null)
        {
            headerText.text = headerMessage;
        }

        for (int i = 0; i < cards.Length; i++)
        {
            UpgradeCardSlot card = cards[i];
            if (card == null || card.button == null)
            {
                continue;
            }

            if (i < choices.Length)
            {
                UpgradeOption option = choices[i];
                card.button.gameObject.SetActive(true);

                if (card.iconImage != null)
                {
                    bool hasIcon = option.icon != null;
                    card.iconImage.enabled = hasIcon;
                    if (hasIcon)
                    {
                        card.iconImage.sprite = option.icon;
                        card.iconImage.preserveAspect = true;
                    }
                }

                if (card.titleText != null)
                {
                    card.titleText.text = option.title;
                }

                if (card.descriptionText != null)
                {
                    card.descriptionText.text = option.description;
                }

                card.button.onClick.RemoveAllListeners();
                card.button.onClick.AddListener(() =>
                {
                    Hide();
                    onSelected?.Invoke(option);
                });
            }
            else
            {
                card.button.gameObject.SetActive(false);
            }
        }
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }
}
