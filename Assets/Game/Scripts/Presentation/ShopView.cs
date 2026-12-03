using System;
using BagManagementBattler.Bag;
using BagManagementBattler.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace BagManagementBattler.Presentation
{
    /// <summary>
    /// Plain shop row at the top of the preparation canvas. Each offer is drawn with <see cref="ItemVisuals"/>
    /// exactly like the bag item (footprint background + full art) at the bag's cell size, or all scaled by one
    /// factor when the row would not fit the width; a price tag as wide as the footprint sits above it. Clicking
    /// the item or its tag buys it. Unaffordable: red price; not buyable: dimmed item; bought: hidden.
    /// The reroll button lives beside the Battle button. Only submits requests to <see cref="Shop"/>.
    /// </summary>
    public sealed class ShopView : MonoBehaviour
    {
        public const float RowWidth = 900f;
        public const float Gap = 24f;
        public const float TagHeight = 40f;
        // shortcut: the row is sized for footprints up to 2 cells tall; grow it if a taller shop item is added.
        public const float MaxItemHeightInCells = 2f;
        public const float RowTop = -16f;
        private static readonly Color Affordable = Color.white;
        private static readonly Color Unaffordable = new Color(1f, 0.35f, 0.35f);

        private Shop shop;
        private Wallet wallet;
        private ItemVisuals visuals;
        private float bagCellPixels;
        private Button[] offerButtons;
        private CanvasGroup[] offerItemGroups;
        private RectTransform[] offerItems;
        private BagItemDefinition[] shownOffers;
        private Text[] offerPrices;
        private Button rerollButton;
        private Text rerollLabel;

        /// <summary>Canvas pixels per cell of the current offers (the bag's, unless the row had to shrink).</summary>
        public float CellPixels { get; private set; }

        public void Initialize(
            Shop configuredShop,
            Wallet configuredWallet,
            ItemVisuals itemVisuals,
            RectTransform preparationCanvas,
            float bagCellCanvasPixels,
            float buttonRowTop)
        {
            shop = configuredShop ?? throw new ArgumentNullException(nameof(configuredShop));
            wallet = configuredWallet ?? throw new ArgumentNullException(nameof(configuredWallet));
            visuals = itemVisuals ?? throw new ArgumentNullException(nameof(itemVisuals));
            if (preparationCanvas == null)
            {
                throw new ArgumentNullException(nameof(preparationCanvas));
            }

            if (bagCellCanvasPixels <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(bagCellCanvasPixels));
            }

            bagCellPixels = bagCellCanvasPixels;
            CellPixels = bagCellPixels;
            Build(preparationCanvas, buttonRowTop);
            shop.Changed += Refresh;
            wallet.Changed += Refresh;
            Refresh();
        }

        /// <summary>Row height in canvas pixels: price tag plus the tallest footprint at the bag's cell size.</summary>
        public static float RowHeight(float bagCellCanvasPixels) => TagHeight + MaxItemHeightInCells * bagCellCanvasPixels;

        /// <summary>
        /// Cell size for a row whose offers are <paramref name="totalWidthInCells"/> cells wide together: the bag's,
        /// or one smaller size for every offer when they would not fit <see cref="RowWidth"/> with the gaps.
        /// </summary>
        public static float CellPixelsFor(int totalWidthInCells, int offerCount, float bagCellCanvasPixels)
        {
            if (totalWidthInCells <= 0)
            {
                return bagCellCanvasPixels;
            }

            float available = RowWidth - Mathf.Max(0, offerCount - 1) * Gap;
            return Mathf.Min(bagCellCanvasPixels, available / totalWidthInCells);
        }

        private void OnDestroy()
        {
            if (shop != null)
            {
                shop.Changed -= Refresh;
                wallet.Changed -= Refresh;
            }
        }

        private void Refresh()
        {
            if (OffersChanged())
            {
                LayOutOffers();
            }

            for (int slot = 0; slot < offerButtons.Length; slot++)
            {
                BagItemDefinition offer = shop.Offers[slot];
                offerButtons[slot].gameObject.SetActive(offer != null);
                if (offer == null)
                {
                    continue;
                }

                bool buyable = shop.CanBuy(slot);
                offerButtons[slot].interactable = buyable;
                offerItemGroups[slot].alpha = buyable ? 1f : 0.5f;
                offerPrices[slot].text = $"{offer.BuyPrice}g";
                offerPrices[slot].color = wallet.CanAfford(offer.BuyPrice) ? Affordable : Unaffordable;
            }

            rerollButton.interactable = shop.CanReroll;
            rerollLabel.text = $"Reroll {shop.RerollCost}g";
            rerollLabel.color = wallet.CanAfford(shop.RerollCost) ? Color.black : Unaffordable;
        }

        // A purchase only empties a slot; new offers (open or reroll) replace them and re-lay the row.
        private bool OffersChanged()
        {
            for (int slot = 0; slot < shownOffers.Length; slot++)
            {
                if (shop.Offers[slot] != null && shop.Offers[slot] != shownOffers[slot])
                {
                    return true;
                }
            }

            return false;
        }

        private void LayOutOffers()
        {
            int totalWidth = 0;
            for (int slot = 0; slot < shownOffers.Length; slot++)
            {
                shownOffers[slot] = shop.Offers[slot];
                totalWidth += shownOffers[slot] != null ? ItemVisuals.FootprintSize(shownOffers[slot]).x : 0;
            }

            CellPixels = CellPixelsFor(totalWidth, shownOffers.Length, bagCellPixels);
            float x = -(totalWidth * CellPixels + (shownOffers.Length - 1) * Gap) * 0.5f;
            for (int slot = 0; slot < shownOffers.Length; slot++)
            {
                BagItemDefinition offer = shownOffers[slot];
                if (offer == null)
                {
                    continue;
                }

                Vector2 size = (Vector2)ItemVisuals.FootprintSize(offer) * CellPixels;
                RectTransform root = (RectTransform)offerButtons[slot].transform;
                root.anchoredPosition = new Vector2(x, RowTop);
                root.sizeDelta = new Vector2(size.x, TagHeight + size.y);
                ShowItem(slot, offer, size);
                x += size.x + Gap;
            }
        }

        private void ShowItem(int slot, BagItemDefinition offer, Vector2 size)
        {
            RectTransform item = offerItems[slot];
            for (int index = item.childCount - 1; index >= 0; index--)
            {
                GameObject child = item.GetChild(index).gameObject;
                child.SetActive(false);
                Destroy(child);
            }

            // Fresh child per offer so the background image is never added twice to one object.
            GameObject visualObject = new GameObject(offer.ItemTypeId, typeof(RectTransform));
            visualObject.transform.SetParent(item, false);
            RectTransform visual = (RectTransform)visualObject.transform;
            visual.anchorMin = visual.anchorMax = visual.pivot = new Vector2(0.5f, 1f);
            visual.sizeDelta = size;
            // The background stays a raycast target: a click on the item reaches the offer's button.
            visuals.BuildUi(visual, offer, CellPixels, true);
        }

        private void Build(RectTransform parent, float buttonRowTop)
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            int count = shop.Offers.Count;
            offerButtons = new Button[count];
            offerItemGroups = new CanvasGroup[count];
            offerItems = new RectTransform[count];
            shownOffers = new BagItemDefinition[count];
            offerPrices = new Text[count];

            for (int slot = 0; slot < count; slot++)
            {
                int captured = slot;
                // The offer root has no graphic: only its tag and item take clicks, which bubble up to the button.
                GameObject offerObject = new GameObject($"Shop Offer {slot}", typeof(RectTransform));
                offerObject.transform.SetParent(parent, false);
                RectTransform root = (RectTransform)offerObject.transform;
                root.anchorMin = root.anchorMax = new Vector2(0.5f, 1f);
                root.pivot = new Vector2(0f, 1f);

                RectTransform tag = CreateChild("Price Tag", root);
                tag.anchorMin = new Vector2(0f, 1f);
                tag.anchorMax = Vector2.one;
                tag.pivot = new Vector2(0.5f, 1f);
                tag.offsetMin = new Vector2(0f, -TagHeight);
                tag.offsetMax = Vector2.zero;
                Image tagImage = tag.gameObject.AddComponent<Image>();
                tagImage.color = new Color(0.1f, 0.08f, 0.05f, 0.85f);
                offerPrices[slot] = CreateLabel(tag, font);

                offerItems[slot] = CreateChild("Item", root);
                offerItems[slot].anchorMin = Vector2.zero;
                offerItems[slot].anchorMax = Vector2.one;
                offerItems[slot].offsetMin = Vector2.zero;
                offerItems[slot].offsetMax = new Vector2(0f, -TagHeight);
                offerItemGroups[slot] = offerItems[slot].gameObject.AddComponent<CanvasGroup>();

                Button button = offerObject.AddComponent<Button>();
                button.targetGraphic = tagImage;
                button.onClick.AddListener(() => shop.Buy(captured));
                offerButtons[slot] = button;
            }

            // Right of the Battle button (GameFlowView), so the offers have the whole row.
            RectTransform reroll = CreateChild("Shop Reroll", parent);
            reroll.anchorMin = reroll.anchorMax = reroll.pivot = new Vector2(0.5f, 1f);
            reroll.anchoredPosition = new Vector2(310f, buttonRowTop);
            reroll.sizeDelta = new Vector2(260f, 100f);
            Image rerollImage = reroll.gameObject.AddComponent<Image>();
            rerollImage.color = new Color(0.95f, 0.8f, 0.3f);
            rerollButton = reroll.gameObject.AddComponent<Button>();
            rerollButton.targetGraphic = rerollImage;
            rerollButton.onClick.AddListener(() => shop.Reroll());
            rerollLabel = CreateLabel(reroll, font);
            rerollLabel.fontSize = 40;
        }

        private static RectTransform CreateChild(string name, Transform parent)
        {
            GameObject child = new GameObject(name, typeof(RectTransform));
            child.transform.SetParent(parent, false);
            return (RectTransform)child.transform;
        }

        private static Text CreateLabel(Transform parent, Font font)
        {
            RectTransform rect = CreateChild("Label", parent);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            Text text = rect.gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = 30;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            return text;
        }
    }
}
