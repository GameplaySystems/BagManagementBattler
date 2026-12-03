using System;
using BagManagementBattler.Bag;
using BagManagementBattler.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace BagManagementBattler.Presentation
{
    /// <summary>
    /// Plain expansion offer row under the shop row: one button with the piece's cell count and price, and the
    /// cells it would unlock tinted on the bag. Hidden when there is no offer (bought, battle, or bag full).
    /// Only submits requests to <see cref="BagExpansionShop"/>.
    /// </summary>
    public sealed class BagExpansionView : MonoBehaviour
    {
        public const float RowHeight = 72f;
        private static readonly Color Unaffordable = new Color(0.75f, 0.1f, 0.1f);

        private BagExpansionShop expansions;
        private Wallet wallet;
        private BagBoardView bagView;
        private Button button;
        private Text label;

        public void Initialize(
            BagExpansionShop configuredExpansions,
            Wallet configuredWallet,
            BagBoardView configuredBagView,
            RectTransform preparationCanvas,
            float rowTop)
        {
            expansions = configuredExpansions ?? throw new ArgumentNullException(nameof(configuredExpansions));
            wallet = configuredWallet ?? throw new ArgumentNullException(nameof(configuredWallet));
            bagView = configuredBagView != null ? configuredBagView : throw new ArgumentNullException(nameof(configuredBagView));
            if (preparationCanvas == null)
            {
                throw new ArgumentNullException(nameof(preparationCanvas));
            }

            Build(preparationCanvas, rowTop);
            expansions.Changed += Refresh;
            wallet.Changed += Refresh;
            Refresh();
        }

        private void OnDestroy()
        {
            if (expansions != null)
            {
                expansions.Changed -= Refresh;
                wallet.Changed -= Refresh;
            }
        }

        private void Refresh()
        {
            bagView.ShowExpansionPreview(expansions.Offer);
            button.gameObject.SetActive(expansions.Offer != null);
            if (expansions.Offer == null)
            {
                return;
            }

            int cells = expansions.Offer.Count;
            button.interactable = expansions.CanBuy;
            label.text = $"Expand bag +{cells} cell{(cells == 1 ? "" : "s")}  {expansions.Price}g";
            label.color = wallet.CanAfford(expansions.Price) ? Color.black : Unaffordable;
        }

        private void Build(RectTransform parent, float rowTop)
        {
            GameObject buttonObject = new GameObject("Bag Expansion Offer", typeof(RectTransform));
            buttonObject.transform.SetParent(parent, false);
            RectTransform rect = (RectTransform)buttonObject.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, rowTop);
            rect.sizeDelta = new Vector2(560f, RowHeight);
            Image image = buttonObject.AddComponent<Image>();
            image.color = new Color(0.95f, 0.8f, 0.3f);
            button = buttonObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => expansions.Buy());

            GameObject labelObject = new GameObject("Label", typeof(RectTransform));
            labelObject.transform.SetParent(rect, false);
            RectTransform labelRect = (RectTransform)labelObject.transform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
            label = labelObject.AddComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 36;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
        }
    }
}
