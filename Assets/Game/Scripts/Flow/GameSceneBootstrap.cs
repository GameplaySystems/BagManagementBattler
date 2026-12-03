using BagManagementBattler.Bag;
using BagManagementBattler.Combat;
using BagManagementBattler.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace BagManagementBattler.Flow
{
    /// <summary>The scene's composition root: builds the plain C# owners, views and flow, and wires them.</summary>
    public sealed class GameSceneBootstrap : MonoBehaviour
    {
        public BagManager Manager { get; private set; }
        public GameFlowController Flow { get; private set; }
        public Vector2 BagWorldOrigin => bagWorldOrigin;
        public float CellSize => cellSize;

        [Header("Runtime Definitions")]
        [SerializeField] private BagGridDefinition gridDefinition;
        [SerializeField] private RunDefinition runDefinition;

        [Header("Bag Presentation")]
        [SerializeField] private Sprite gridCellSprite;
        [SerializeField] private Sprite itemBackground1x1;
        [SerializeField] private Sprite itemBackground1x2;
        [SerializeField] private Sprite itemBackground2x1;
        [SerializeField] private Vector2 bagWorldOrigin = new Vector2(-1.45f, -6f);
        [SerializeField] private float cellSize = 0.58f;
        [Tooltip("World position of the preparation canvas top centre (Battle button, then the container).")]
        [SerializeField] private Vector2 preparationCanvasPosition = new Vector2(0f, -6.25f);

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
                cameraDirector);

            GameObject bagObject = new GameObject("Bag Board");
            bagObject.transform.SetParent(transform, false);
            BagBoardView bagView = bagObject.AddComponent<BagBoardView>();
            bagView.Initialize(
                manager,
                bagWorldOrigin,
                cellSize,
                gridCellSprite,
                itemBackground1x1,
                itemBackground1x2,
                itemBackground2x1);

            BagProductionProgressView progressView =
                bagObject.AddComponent<BagProductionProgressView>();
            progressView.Initialize(productionController, bagView);

            GameObject containerObject = new GameObject("Item Container View");
            containerObject.transform.SetParent(transform, false);
            ItemContainerView containerView = containerObject.AddComponent<ItemContainerView>();
            RectTransform preparationCanvas = CreatePreparationCanvas();
            containerView.Initialize(
                container,
                itemBackground1x1,
                itemBackground1x2,
                itemBackground2x1,
                preparationCanvas,
                Camera.main);

            BagDragController dragController = gameObject.AddComponent<BagDragController>();
            dragController.Initialize(manager, bagView, containerView, Camera.main);
            // A battle start can cancel a drag and a new run refills the bag: redraw on every phase change.
            Flow.PhaseChanged += dragController.RefreshViews;

            GameObject flowViewObject = new GameObject("Game Flow View");
            flowViewObject.transform.SetParent(transform, false);
            flowViewObject.AddComponent<GameFlowView>().Initialize(Flow, preparationCanvas);
        }

        // World-space canvas under the bag for the preparation UI and container: it leaves the screen with the
        // battle camera move. 900 x 420 canvas pixels at 0.004 world units each.
        private RectTransform CreatePreparationCanvas()
        {
            GameObject canvasObject = new GameObject("Preparation Canvas", typeof(RectTransform));
            canvasObject.transform.SetParent(transform, false);
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = Camera.main;
            canvas.sortingLayerName = "UI";
            canvasObject.AddComponent<GraphicRaycaster>();
            RectTransform rect = (RectTransform)canvasObject.transform;
            rect.sizeDelta = new Vector2(900f, 420f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.localScale = Vector3.one * 0.004f;
            rect.position = preparationCanvasPosition;
            return rect;
        }

        private bool ValidateReferences()
        {
            bool valid = gridDefinition != null &&
                         runDefinition != null &&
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
