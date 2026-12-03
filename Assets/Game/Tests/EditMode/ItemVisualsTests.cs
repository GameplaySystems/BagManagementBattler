using System.Collections.Generic;
using BagManagementBattler.Bag;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BagManagementBattler.Tests
{
    public sealed class ItemVisualsTests
    {
        private const string Configs = "Assets/Game/Configs/";

        [Test]
        public void Soldier_IsDrawnWithBodyThenHead()
        {
            BagItemDefinition soldier = AssetDatabase.LoadAssetAtPath<BagItemDefinition>(Configs + "BlueSoldier.asset");

            List<ItemVisualPart> parts = ItemVisuals.Parts(soldier);

            Assert.That(parts.Count, Is.EqualTo(2));
            Assert.That(parts[0].Sprite, Is.SameAs(soldier.UnitDefinition.BodySprite));
            Assert.That(parts[1].Sprite, Is.SameAs(soldier.UnitDefinition.HeadSprite));
        }

        [Test]
        public void Background_FollowsTheFootprintShape()
        {
            Sprite square = CreateSprite("1x1");
            Sprite tall = CreateSprite("1x2");
            Sprite wide = CreateSprite("2x1");
            var visuals = new ItemVisuals(square, tall, wide);
            foreach (string asset in new[] { "BlueSoldier", "BasicCrowbar", "BasicRifle", "CrowbarLevel2" })
            {
                BagItemDefinition item = AssetDatabase.LoadAssetAtPath<BagItemDefinition>(Configs + asset + ".asset");
                Vector2Int size = ItemVisuals.FootprintSize(item);
                Sprite expected = size == new Vector2Int(1, 2) ? tall : size == new Vector2Int(2, 1) ? wide : square;
                Assert.That(visuals.Background(item), Is.SameAs(expected), asset);
                Assert.That(ItemVisuals.Parts(item).Count > 0 || item.IconSprite != null, Is.True, $"{asset} has art");
            }

            foreach (Sprite sprite in new[] { square, tall, wide })
            {
                Object.DestroyImmediate(sprite.texture);
                Object.DestroyImmediate(sprite);
            }
        }

        private static Sprite CreateSprite(string name)
        {
            var texture = new Texture2D(2, 2);
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, 2f, 2f), Vector2.one * 0.5f);
            sprite.name = name;
            return sprite;
        }
    }
}
