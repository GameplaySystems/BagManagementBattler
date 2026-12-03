using BagManagementBattler.Bag;
using BagManagementBattler.Combat;
using BagManagementBattler.Economy;
using BagManagementBattler.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace BagManagementBattler.Flow
{
    /// <summary>The scene's composition root: builds the plain C# owners, views and flow, and wires them.</summary>
    public sealed class GameSceneBootstrap : MonoBehaviour
    {
        private const float PreparationCanvasScale = 0.004f;
        private const float RowSpacing = 16f;
        private const float ButtonRowHeight = 100f;
        // ItemContainerView panel: 24 px bottom margin + 240 px panel + 32 px gap above it.
        private const float ContainerPanelHeight = 296f;

        public BagManager Manager { get; private set; }
        public GameFlowController Flow { get; private set; }
        public Vector2 BagWorldOrigin => bagWorldOrigin;
        public float CellSize => cellSize;

        [Header("Runtime Definitions")]
        [SerializeField] private BagGridDefinition gridDefinition;
        [SerializeField] private RunDefinition runDefinition;
        [SerializeField] private ShopDefinition shopDefinition;

        [Header("Bag Presentation")]
        [SerializeField] private Sprite gridCellSprite;
        [SerializeField] private Sprite itemBackground1x1;
        [SerializeField] private Sprite itemBackground1x2;
        [SerializeField] private Sprite itemBackground2x1;
        [SerializeField] private Vector2 bagWorldOrigin = new Vector2(-1.45f, -6f);
        [SerializeField] private float cellSize = 0.58f;
        [Tooltip("World position of the preparation canvas top centre (shop row, Battle button, then the container).")]
        [SerializeField] private Vector2 preparationCanvasPosition = new Vector2(0f, -6.12f);

        [Header("Battle")]
        [SerializeField] private BagProductionController productionController;
        [SerializeField] private UnitSpawner friendlySpawner;
        [SerializeField] private UnitSpawner enemySpawner;
        [SerializeField] private WaveRunner waveRunner;
        [SerializeField] private PlayerBase playerBase;

        [Header("Camera")]
        [SerializeField] private CameraDirector cameraDirector;

        private void Awake()
        {
            if (!ValidateReferences())
            {
                enabled = false;
                return;
            }

            BagGrid grid = new BagGrid(gridDefinition);
            ItemContainer container = new ItemContainer();
            BagManager manager = new BagManager(grid, container);
            Manager = manager;

            productionController.Initialize(grid);
            waveRunner.Initialize(enemySpawner);
            cameraDirector.SnapToPreparation();
            // The flow fills the bag with the run's starting items, so it is built before the views draw it.
            Flow = gameObject.AddComponent<GameFlowController>();
            Flow.Initialize(
                manager,
                productionController,
                waveRunner,
                friendlySpawner,
                enemySpawner,
                playerBase,
                runDefinition,
                shopDefinition,
                cameraDirector);

            // One item look for the bag, container, drag ghost and shop.
            ItemVisuals itemVisuals = new ItemVisuals(itemBackground1x1, itemBackground1x2, itemBackground2x1);
            GameObject bagObject = new GameObject("Bag Board");
            bagObject.transform.SetParent(transform, false);
            BagBoardView bagView = bagObject.AddComponent<BagBoardView>();
            bagView.Initialize(
                manager,
                bagWorldOrigin,
                cellSize,
                gridCellSprite,
                itemVisuals);

            BagProductionProgressView progressView =
                bagObject.AddComponent<BagProductionProgressView>();
            progressView.Initialize(productionController, bagView);

            GameObject containerObject = new GameObject("Item Container View");
            containerObject.transform.SetParent(transform, false);
            ItemContainerView containerView = containerObject.AddComponent<ItemContainerView>();
            // Canvas rows from the top: shop row (tag + 2 bag cells), expansion offer, Battle row, then the container panel.
            float bagCellCanvasPixels = cellSize / PreparationCanvasScale;
            float expansionRowTop = ShopView.RowTop - ShopView.RowHeight(bagCellCanvasPixels) - RowSpacing;
            float buttonRowTop = expansionRowTop - BagExpansionView.RowHeight - RowSpacing;
            RectTransform preparationCanvas = CreatePreparationCanvas(-buttonRowTop + ButtonRowHeight + ContainerPanelHeight);
            containerView.Initialize(
                container,
                itemVisuals,
                preparationCanvas,
                Camera.main);

            BagDragController dragController = gameObject.AddComponent<BagDragController>();
            dragController.Initialize(manager, bagView, containerView, Camera.main);
            // A battle start can cancel a drag and a new run refills the bag: redraw on every phase change.
            Flow.PhaseChanged += dragController.RefreshViews;

            GameObject flowViewObject = new GameObject("Game Flow View");
            flowViewObject.transform.SetParent(transform, false);
            flowViewObject.AddComponent<GameFlowView>().Initialize(Flow, preparationCanvas, buttonRowTop);
            flowViewObject.AddComponent<ShopView>().Initialize(
                Flow.Shop, Flow.Wallet, itemVisuals, preparationCanvas, bagCellCanvasPixels, buttonRowTop);
            // A purchase appends to the container.
            Flow.Shop.Changed += containerView.Refresh;
            flowViewObject.AddComponent<BagExpansionView>().Initialize(
                Flow.Expansions, Flow.Wallet, bagView, preparationCanvas, expansionRowTop);
        }

        // World-space canvas under the bag for the preparation UI and container: it leaves the screen with the
        // battle camera move. 900 canvas pixels wide at 0.004 world units each.
        private RectTransform CreatePreparationCanvas(float height)
        {
            GameObject canvasObject = new GameObject("Preparation Canvas", typeof(RectTransform));
            canvasObject.transform.SetParent(transform, false);
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = Camera.main;
            canvas.sortingLayerName = "UI";
            canvasObject.AddComponent<GraphicRaycaster>();
            RectTransform rect = (RectTransform)canvasObject.transform;
            rect.sizeDelta = new Vector2(ShopView.RowWidth, height);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.localScale = Vector3.one * PreparationCanvasScale;
            rect.position = preparationCanvasPosition;
            return rect;
        }

        private bool ValidateReferences()
        {
            bool valid = gridDefinition != null &&
                         runDefinition != null &&
                         shopDefinition != null &&
                         gridCellSprite != null &&
                         itemBackground1x1 != null &&
                         itemBackground1x2 != null &&
                         itemBackground2x1 != null &&
                         productionController != null &&
                         friendlySpawner != null &&
                         enemySpawner != null &&
                         waveRunner != null &&
                         playerBase != null &&
                         cameraDirector != null &&
                         Camera.main != null;

            if (!valid)
            {
                Debug.LogError("Game scene bootstrap is missing one or more required references.", this);
            }

            return valid;
        }
    }
}
