using BagManagementBattler.Bag;
using BagManagementBattler.Combat;
using BagManagementBattler.Presentation;
using UnityEngine;

namespace BagManagementBattler.Flow
{
    /// <summary>The scene's composition root: builds the plain C# owners, views and flow, and wires them.</summary>
    public sealed class GameSceneBootstrap : MonoBehaviour
    {
        public BagManager Manager { get; private set; }
        public GameFlowController Flow { get; private set; }

        [Header("Runtime Definitions")]
        [SerializeField] private BagGridDefinition gridDefinition;
        [SerializeField] private RunDefinition runDefinition;

        [Header("Bag Presentation")]
        [SerializeField] private Sprite gridCellSprite;
        [SerializeField] private Sprite itemBackground1x1;
        [SerializeField] private Sprite itemBackground1x2;
        [SerializeField] private Sprite itemBackground2x1;
        [SerializeField] private Vector2 bagWorldOrigin = new Vector2(-1.625f, -3.55f);
        [SerializeField] private float cellSize = 0.65f;

        [Header("Battle")]
        [SerializeField] private BagProductionController productionController;
        [SerializeField] private UnitSpawner friendlySpawner;
        [SerializeField] private UnitSpawner enemySpawner;
        [SerializeField] private WaveRunner waveRunner;
        [SerializeField] private PlayerBase playerBase;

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
            // The flow fills the bag with the run's starting items, so it is built before the views draw it.
            Flow = gameObject.AddComponent<GameFlowController>();
            Flow.Initialize(
                manager,
                productionController,
                waveRunner,
                friendlySpawner,
                enemySpawner,
                playerBase,
                runDefinition);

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
            containerView.Initialize(
                container,
                itemBackground1x1,
                itemBackground1x2,
                itemBackground2x1);

            BagDragController dragController = gameObject.AddComponent<BagDragController>();
            dragController.Initialize(manager, bagView, containerView, Camera.main);
            // A battle start can cancel a drag and a new run refills the bag: redraw on every phase change.
            Flow.PhaseChanged += dragController.RefreshViews;

            GameObject flowViewObject = new GameObject("Game Flow View");
            flowViewObject.transform.SetParent(transform, false);
            flowViewObject.AddComponent<GameFlowView>().Initialize(Flow);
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
                         Camera.main != null;

            if (!valid)
            {
                Debug.LogError("Game scene bootstrap is missing one or more required references.", this);
            }

            return valid;
        }
    }
}
