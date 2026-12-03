using System;
using System.Collections.Generic;
using BagManagementBattler.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace BagManagementBattler.Bag
{
    /// <summary>One art layer of an item: sprite, offset from the footprint centre and scale, both in cells.</summary>
    public readonly struct ItemVisualPart
    {
        public ItemVisualPart(Sprite sprite, Vector2 positionInCells, float scaleInCells)
        {
            Sprite = sprite;
            PositionInCells = positionInCells;
            ScaleInCells = scaleInCells;
        }

        public Sprite Sprite { get; }
        public Vector2 PositionInCells { get; }
        public float ScaleInCells { get; }
    }

    /// <summary>
    /// How an item looks, shared by the bag, the container, the drag ghost and the shop: the footprint-shaped
    /// background tinted with the item colour, then the art layers back to front (a soldier's body and head, or the
    /// item's visual parts).
    /// </summary>
    public sealed class ItemVisuals
    {
        private readonly Sprite background1x1;
        private readonly Sprite background1x2;
        private readonly Sprite background2x1;

        public ItemVisuals(Sprite background1x1, Sprite background1x2, Sprite background2x1)
        {
            this.background1x1 = background1x1 != null ? background1x1 : throw new ArgumentNullException(nameof(background1x1));
            this.background1x2 = background1x2;
            this.background2x1 = background2x1;
        }

        public static Vector2Int FootprintSize(BagItemDefinition item)
        {
            IReadOnlyList<Vector2Int> footprint = item.Footprint;
            Vector2Int min = footprint[0];
            Vector2Int max = footprint[0];
            for (int index = 1; index < footprint.Count; index++)
            {
                min = Vector2Int.Min(min, footprint[index]);
                max = Vector2Int.Max(max, footprint[index]);
            }

            return max - min + Vector2Int.one;
        }

        public Sprite Background(BagItemDefinition item)
        {
            Vector2Int size = FootprintSize(item);
            if (size == new Vector2Int(1, 2) && background1x2 != null)
            {
                return background1x2;
            }

            if (size == new Vector2Int(2, 1) && background2x1 != null)
            {
                return background2x1;
            }

            return background1x1;
        }

        /// <summary>The art layers back to front; missing sprites are skipped.</summary>
        public static List<ItemVisualPart> Parts(BagItemDefinition item)
        {
            var parts = new List<ItemVisualPart>();
            if (item.Role == BagItemRole.Soldier && item.UnitDefinition != null)
            {
                UnitDefinition unit = item.UnitDefinition;
                AddIfPresent(parts, unit.BodySprite, UnitVisualLayout.BodyPositionInCells, UnitVisualLayout.ScaleInCells);
                AddIfPresent(parts, unit.HeadSprite, UnitVisualLayout.HeadPositionInCells, UnitVisualLayout.ScaleInCells);
            }
            else
            {
                foreach (BagItemVisualPart part in item.VisualParts)
                {
                    AddIfPresent(parts, part.Sprite, part.LocalPositionInCells, part.ScaleInCells);
                }
            }

            return parts;
        }

        /// <summary>
        /// Draws the item as UI under <paramref name="root"/>, which should be footprint size × <paramref name="cellPixels"/>.
        /// Returns the background image (on the root itself when <paramref name="backgroundOnRoot"/>).
        /// </summary>
        public Image BuildUi(RectTransform root, BagItemDefinition item, float cellPixels, bool backgroundOnRoot)
        {
            Image background;
            if (backgroundOnRoot)
            {
                background = root.gameObject.AddComponent<Image>();
            }
            else
            {
                RectTransform backgroundRect = CreateUiObject("Background", root);
                Stretch(backgroundRect, Vector2.zero, Vector2.one);
                background = backgroundRect.gameObject.AddComponent<Image>();
                background.raycastTarget = false;
            }

            background.sprite = Background(item);
            background.type = Image.Type.Simple;
            background.preserveAspect = false;
            background.color = item.ItemColor;

            List<ItemVisualPart> parts = Parts(item);
            for (int index = 0; index < parts.Count; index++)
            {
                Sprite sprite = parts[index].Sprite;
                RectTransform partRect = CreateUiObject($"Visual {index}", root);
                partRect.anchorMin = partRect.anchorMax = new Vector2(0.5f, 0.5f);
                partRect.pivot = new Vector2(sprite.pivot.x / sprite.rect.width, sprite.pivot.y / sprite.rect.height);
                partRect.anchoredPosition = parts[index].PositionInCells * cellPixels;
                partRect.sizeDelta = (Vector2)sprite.bounds.size * parts[index].ScaleInCells * cellPixels;
                AddImage(partRect, sprite);
            }

            if (parts.Count == 0 && item.IconSprite != null)
            {
                RectTransform iconRect = CreateUiObject("Icon", root);
                Stretch(iconRect, new Vector2(0.12f, 0.12f), new Vector2(0.88f, 0.88f));
                AddImage(iconRect, item.IconSprite);
            }

            return background;
        }

        private static void AddIfPresent(List<ItemVisualPart> parts, Sprite sprite, Vector2 positionInCells, float scaleInCells)
        {
            if (sprite != null)
            {
                parts.Add(new ItemVisualPart(sprite, positionInCells, scaleInCells));
            }
        }

        private static void AddImage(RectTransform rect, Sprite sprite)
        {
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
        }

        private static void Stretch(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static RectTransform CreateUiObject(string name, Transform parent)
        {
            GameObject result = new GameObject(name, typeof(RectTransform));
            result.transform.SetParent(parent, false);
            return (RectTransform)result.transform;
        }
    }
}
