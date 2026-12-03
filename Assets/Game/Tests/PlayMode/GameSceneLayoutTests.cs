using System.Collections;
using BagManagementBattler.Flow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BagManagementBattler.Tests
{
    /// <summary>
    /// Design 1.3a layout rules checked against the values authored in GameScene (bag origin and cell size,
    /// preparation canvas position, both camera poses, background), for the 540×960 portrait aspect.
    /// </summary>
    public sealed class GameSceneLayoutTests
    {
        private const float PortraitAspect = 540f / 960f;
        // The road's lower edge in the battlefield art: pixel row 675 of 1024, counted from the top.
        private const float RoadBottomFromTop = 675f / 1024f;
        private const float RoadMargin = 0.2f;
        private const float BattleBottomBelowGrid = 0.2f;

        private GameSceneBootstrap bootstrap;
        private CameraDirector cameraDirector;
        private Rect grid;
        private Rect battleButton;
        private Rect container;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return SceneManager.LoadSceneAsync("GameScene", LoadSceneMode.Single);
            yield return null;
            bootstrap = Object.FindFirstObjectByType<GameSceneBootstrap>();
            cameraDirector = Camera.main.GetComponent<CameraDirector>();
            Assert.That(bootstrap, Is.Not.Null);
            Assert.That(cameraDirector, Is.Not.Null);

            float cell = bootstrap.CellSize;
            grid = new Rect(
                bootstrap.BagWorldOrigin,
                new Vector2(bootstrap.Manager.Grid.Width * cell, bootstrap.Manager.Grid.Height * cell));
            Canvas.ForceUpdateCanvases();
            battleButton = WorldRect("Battle Button");
            container = WorldRect("Item Container");
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Scene loadedScene = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Layout Test Cleanup"));
            if (loadedScene.IsValid() && loadedScene.isLoaded)
            {
                yield return SceneManager.UnloadSceneAsync(loadedScene);
            }
        }

        [Test]
        public void Grid_IsCentred_AndFillsMostOfThePreparationWidth()
        {
            Assert.That(grid.center.x, Is.EqualTo(0f).Within(0.01f), "grid centred on x = 0");
            Assert.That(PreparationView.center.x, Is.EqualTo(grid.center.x).Within(0.01f), "centred on screen in preparation");
            Assert.That(BattleView.center.x, Is.EqualTo(grid.center.x).Within(0.01f), "centred on screen in battle");
            float share = grid.width / PreparationView.width;
            Assert.That(share, Is.InRange(0.65f, 0.80f), "5 columns use 65–80% of the preparation width");
        }

        [Test]
        public void Grid_SitsBelowTheRoad_WithAMargin()
        {
            Bounds background = GameObject.Find("Cartoon battlefield with yellow dirt road")
                .GetComponent<SpriteRenderer>().bounds;
            float roadBottom = background.max.y - RoadBottomFromTop * background.size.y;
            Assert.That(grid.yMax, Is.LessThanOrEqualTo(roadBottom - RoadMargin));
        }

        [Test]
        public void BattleView_SitsJustBelowTheGrid_CoversTheRoad_AndLeavesTheSpawnJustOutside()
        {
            Rect battle = BattleView;
            Assert.That(battle.yMin, Is.EqualTo(grid.yMin - BattleBottomBelowGrid).Within(0.05f));

            Bounds tent = GameObject.Find("Friendly blue base tent sprite-1").GetComponent<SpriteRenderer>().bounds;
            Assert.That(battle.xMin, Is.LessThanOrEqualTo(tent.min.x), "the whole base is in view");

            float spawnX = GameObject.Find("Enemy Spawn Point").transform.position.x;
            Assert.That(spawnX, Is.GreaterThan(battle.xMax), "spawn is outside the right edge");
            Assert.That(spawnX - battle.xMax, Is.LessThan(0.3f), "and only just outside it");
        }

        [Test]
        public void PreparationUi_ThenContainer_SitBelowTheGrid_AndTheContainerIsOutsideTheBattleView()
        {
            Assert.That(battleButton.yMax, Is.LessThan(grid.yMin), "Battle button below the grid");
            Assert.That(container.yMax, Is.LessThan(battleButton.yMin), "container below the Battle button");
            Assert.That(container.Overlaps(BattleView), Is.False, "container is fully outside the battle view");
        }

        [Test]
        public void PreparationView_FramesGridUiAndContainer()
        {
            Rect view = PreparationView;
            AssertContains(view, grid, "grid");
            AssertContains(view, battleButton, "Battle button");
            AssertContains(view, container, "container");
            for (int slot = 0; slot < bootstrap.Flow.Shop.Offers.Count; slot++)
            {
                AssertContains(view, WorldRect($"Shop Offer {slot}"), $"shop offer {slot}");
            }

            AssertContains(view, WorldRect("Shop Reroll"), "reroll button");
            AssertContains(view, WorldRect("Bag Expansion Offer"), "expansion offer");
        }

        [Test]
        public void ExpansionOffer_SitsBetweenTheShopRowAndTheBattleButton()
        {
            Rect expansion = WorldRect("Bag Expansion Offer");
            for (int slot = 0; slot < bootstrap.Flow.Shop.Offers.Count; slot++)
            {
                Assert.That(expansion.yMax, Is.LessThan(WorldRect($"Shop Offer {slot}").yMin), $"below shop offer {slot}");
            }

            Assert.That(expansion.yMin, Is.GreaterThan(battleButton.yMax), "above the Battle button");
            Assert.That(expansion.center.x, Is.EqualTo(0f).Within(0.01f), "centred");
        }

        [Test]
        public void ShopRow_SitsBetweenTheGridAndTheBattleButton_AndRerollSitsBesideBattle()
        {
            for (int slot = 0; slot < bootstrap.Flow.Shop.Offers.Count; slot++)
            {
                Rect offer = WorldRect($"Shop Offer {slot}");
                Assert.That(offer.yMax, Is.LessThan(grid.yMin), $"offer {slot} below the grid");
                Assert.That(offer.yMin, Is.GreaterThan(battleButton.yMax), $"offer {slot} above the Battle button");
            }

            Rect reroll = WorldRect("Shop Reroll");
            Assert.That(reroll.Overlaps(battleButton), Is.False);
            Assert.That(reroll.xMin, Is.GreaterThan(battleButton.xMax), "reroll right of the Battle button");
            Assert.That(reroll.yMax, Is.EqualTo(battleButton.yMax).Within(0.001f), "one row");
        }

        [Test]
        [Ignore("Rule 6: waiting for the user's taller battlefield art; the views reach below the current image.")]
        public void BothViews_AreCoveredByBackground()
        {
            SpriteRenderer[] backgrounds = GameObject.Find("Cartoon battlefield with yellow dirt road")
                .GetComponentsInChildren<SpriteRenderer>();
            Bounds covered = backgrounds[0].bounds;
            foreach (SpriteRenderer renderer in backgrounds)
            {
                covered.Encapsulate(renderer.bounds);
            }

            Rect background = Rect.MinMaxRect(covered.min.x, covered.min.y, covered.max.x, covered.max.y);
            AssertContains(background, PreparationView, "preparation view");
            AssertContains(background, BattleView, "battle view");
        }

        private Rect PreparationView => View(cameraDirector.PreparationPosition, cameraDirector.PreparationSize);

        private Rect BattleView => View(cameraDirector.BattlePosition, cameraDirector.BattleSize);

        private static Rect View(Vector2 centre, float orthographicSize)
        {
            Vector2 size = new Vector2(2f * orthographicSize * PortraitAspect, 2f * orthographicSize);
            return new Rect(centre - size * 0.5f, size);
        }

        private static Rect WorldRect(string objectName)
        {
            GameObject found = GameObject.Find(objectName);
            Assert.That(found, Is.Not.Null, objectName);
            var corners = new Vector3[4];
            ((RectTransform)found.transform).GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }

        private static void AssertContains(Rect outer, Rect inner, string what)
        {
            Assert.That(
                inner.xMin >= outer.xMin && inner.xMax <= outer.xMax && inner.yMin >= outer.yMin && inner.yMax <= outer.yMax,
                Is.True,
                $"{what} {inner} lies inside {outer}");
        }
    }
}
