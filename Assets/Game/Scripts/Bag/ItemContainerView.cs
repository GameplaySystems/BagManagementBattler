using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace BagManagementBattler.Bag
{
    public sealed class ItemContainerView : MonoBehaviour
    {
        private const float ContainerCellPixels = 96f;
        private const float DragCellPixels = 130f;
        private static readonly Color PanelColor = new Color(0.05f, 0.08f, 0.14f, 0.88f);

        private ItemContainer container;
        private ItemVisuals visuals;
        private RectTransform panel;
        private RectTransform content;
        private readonly List<ContainerSlotView> slots = new List<ContainerSlotView>();
        private RectTransform dragGhost;
        private CanvasGroup dragGhostCanvasGroup;
        private Camera worldCamera;

        public void Initialize(
            ItemContainer container,
            ItemVisuals visuals,
            RectTransform worldParent,
            Camera worldCamera)
        {
            if (worldParent == null)
            {
                throw new ArgumentNullException(nameof(worldParent));
            }

            this.worldCamera = worldCamera != null ? worldCamera : throw new ArgumentNullException(nameof(worldCamera));
            this.container = container ?? throw new ArgumentNullException(nameof(container));
            this.visuals = visuals ?? throw new ArgumentNullException(nameof(visuals));
            CreateEventSystemIfNeeded();
            BuildPanel(worldParent);
            BuildGhostCanvas();
            Refresh();
        }

        public bool Contains(Vector2 screenPosition)
        {
            return RectTransformUtility.RectangleContainsScreenPoint(panel, screenPosition, worldCamera);
        }

        public bool TryGetItem(Vector2 screenPosition, out BagItemInstance item)
        {
            foreach (ContainerSlotView slot in slots)
            {
                if (RectTransformUtility.RectangleContainsScreenPoint(slot.RectTransform, screenPosition, worldCamera))
                {
                    item = slot.Item;
                    return true;
                }
            }

            item = null;
            return false;
        }

        public void Refresh()
        {
            slots.Clear();
            for (int index = content.childCount - 1; index >= 0; index--)
            {
                GameObject child = content.GetChild(index).gameObject;
                child.SetActive(false);
                Destroy(child);
            }

            foreach (BagItemInstance item in container.Items)
            {
                CreateSlot(item);
            }
        }

        public void ShowGhost(BagItemInstance item, Vector2 screenPosition)
        {
            ClearChildren(dragGhost);
            dragGhost.sizeDelta = (Vector2)ItemVisuals.FootprintSize(item.Definition) * DragCellPixels;
            visuals.BuildUi(dragGhost, item.Definition, DragCellPixels, false);
            dragGhostCanvasGroup.alpha = 1f;
            dragGhost.position = screenPosition;
            dragGhost.gameObject.SetActive(true);
        }

        public void MoveGhost(Vector2 screenPosition, bool validDestination)
        {
            dragGhost.position = screenPosition;
            dragGhostCanvasGroup.alpha = validDestination ? 1f : 0.65f;
        }

        public void HideGhost()
        {
            dragGhost.gameObject.SetActive(false);
        }

        // The container panel lives in the world-space preparation canvas, so it moves with the camera.
        private void BuildPanel(RectTransform worldParent)
        {
            GameObject panelObject = CreateUiObject("Item Container", worldParent);
            panel = panelObject.GetComponent<RectTransform>();
            panel.anchorMin = new Vector2(0f, 0f);
            panel.anchorMax = new Vector2(1f, 0f);
            panel.pivot = new Vector2(0.5f, 0f);
            panel.offsetMin = new Vector2(24f, 24f);
            panel.offsetMax = new Vector2(-24f, 264f);
            Image panelImage = panelObject.AddComponent<Image>();
            panelImage.color = PanelColor;

            GameObject viewportObject = CreateUiObject("Viewport", panel);
            RectTransform viewport = viewportObject.GetComponent<RectTransform>();
            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            viewport.offsetMin = new Vector2(20f, 20f);
            viewport.offsetMax = new Vector2(-20f, -20f);
            Image viewportImage = viewportObject.AddComponent<Image>();
            viewportImage.color = Color.white;
            Mask mask = viewportObject.AddComponent<Mask>();
            mask.showMaskGraphic = false;

            GameObject contentObject = CreateUiObject("Slots", viewport);
            content = contentObject.GetComponent<RectTransform>();
            content.anchorMin = new Vector2(0f, 0.5f);
            content.anchorMax = new Vector2(0f, 0.5f);
            content.pivot = new Vector2(0f, 0.5f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;
            HorizontalLayoutGroup layout = contentObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 18f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            ContentSizeFitter fitter = contentObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            ScrollRect scrollRect = panelObject.AddComponent<ScrollRect>();
            scrollRect.viewport = viewport;
            scrollRect.content = content;
            scrollRect.horizontal = true;
            scrollRect.vertical = false;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = 35f;
        }

        // The drag ghost follows the pointer in screen space, above the bag and the world-space canvas.
        private void BuildGhostCanvas()
        {
            GameObject canvasObject = new GameObject("Bag Interface Canvas");
            canvasObject.transform.SetParent(transform, false);
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1000f, 2000f);
            scaler.matchWidthOrHeight = 0.5f;

            GameObject ghostObject = CreateUiObject("Drag Ghost", canvasObject.transform);
            dragGhost = ghostObject.GetComponent<RectTransform>();
            dragGhost.anchorMin = new Vector2(0.5f, 0.5f);
            dragGhost.anchorMax = new Vector2(0.5f, 0.5f);
            dragGhost.pivot = new Vector2(0.5f, 0.5f);
            dragGhostCanvasGroup = ghostObject.AddComponent<CanvasGroup>();
            dragGhostCanvasGroup.blocksRaycasts = false;
            dragGhostCanvasGroup.interactable = false;
            dragGhost.gameObject.SetActive(false);
        }

        private void CreateSlot(BagItemInstance item)
        {
            GameObject slotObject = CreateUiObject(item.Definition.ItemTypeId, content);
            RectTransform slotRect = slotObject.GetComponent<RectTransform>();
            Vector2 slotSize = (Vector2)ItemVisuals.FootprintSize(item.Definition) * ContainerCellPixels;
            slotRect.sizeDelta = slotSize;
            LayoutElement slotLayout = slotObject.AddComponent<LayoutElement>();
            slotLayout.minWidth = slotSize.x;
            slotLayout.minHeight = slotSize.y;
            slotLayout.preferredWidth = slotSize.x;
            slotLayout.preferredHeight = slotSize.y;
            visuals.BuildUi(slotRect, item.Definition, ContainerCellPixels, true);

            ContainerSlotView slot = slotObject.AddComponent<ContainerSlotView>();
            slot.Bind(item);
            slots.Add(slot);
        }

        private static void ClearChildren(RectTransform root)
        {
            for (int index = root.childCount - 1; index >= 0; index--)
            {
                GameObject child = root.GetChild(index).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
        }

        private static GameObject CreateUiObject(string name, Transform parent)
        {
            GameObject result = new GameObject(name, typeof(RectTransform));
            result.transform.SetParent(parent, false);
            return result;
        }

        private static void CreateEventSystemIfNeeded()
        {
            if (EventSystem.current != null)
            {
                return;
            }

            GameObject eventSystemObject = new GameObject("EventSystem");
            eventSystemObject.AddComponent<EventSystem>();
            InputSystemUIInputModule inputModule = eventSystemObject.AddComponent<InputSystemUIInputModule>();
            inputModule.AssignDefaultActions();
        }
    }
}
