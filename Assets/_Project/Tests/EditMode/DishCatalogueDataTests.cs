using NUnit.Framework;
using SushiPanic.Domain.Board;
using SushiPanic.Domain.Catalogue;
using SushiPanic.Game.Dishes;
using SushiPanic.Game.Rules;
using SushiPanic.Tests.EditMode.Domain;
using UnityEditor;
using UnityEngine;

namespace SushiPanic.Tests.EditMode
{
    /// <summary>The shipped dish catalogue names and shows every dish the shipped rules can make.</summary>
    public sealed class DishCatalogueDataTests
    {
        private const string DishesPath = "Assets/_Project/Settings/DishCatalogue.asset";
        private const string RulesPath = "Assets/_Project/Settings/RulesSettings.asset";

        private DishCatalogue _dishes;
        private GameCatalogue _rules;

        [OneTimeSetUp]
        public void LoadShippedAssets()
        {
            _dishes = AssetDatabase.LoadAssetAtPath<DishCatalogue>(DishesPath);
            Assert.That(_dishes, Is.Not.Null, $"Missing {DishesPath}. Rebuild the scene: Sushi Panic/Scene/Rebuild Main Scene.");
            _rules = AssetDatabase.LoadAssetAtPath<RulesSettings>(RulesPath).ToCatalogue();
        }

        [Test]
        public void ShippedCatalogue_MatchesTheShippedRules()
        {
            Assert.That(_dishes.Validate(_rules), Is.Empty);
        }

        [Test]
        public void DishNames_FollowTheSpecTable()
        {
            Assert.That(_dishes.DishName(new Item(SpecCatalogue.Sushi, 3)), Is.EqualTo("Salmon Maki"));
            Assert.That(_dishes.DishName(new Item(SpecCatalogue.Noodle, 15)), Is.EqualTo("Golden Ramen Pot"));
            Assert.That(_dishes.IngredientName("ramen_egg"), Is.EqualTo("Ramen Egg"));
        }

        [Test]
        public void ACatalogueWithoutLooks_IsReported()
        {
            var bare = ScriptableObject.CreateInstance<DishCatalogue>();
            try
            {
                Assert.That(bare.Validate(SpecCatalogue.Create()), Has.Some.Contains("mesh").And.Some.Contains("material"));
            }
            finally
            {
                Object.DestroyImmediate(bare);
            }
        }

        [Test]
        public void AnUnknownIngredient_Throws()
        {
            Assert.That(() => _dishes.IngredientName("wasabi"), Throws.InstanceOf<System.Collections.Generic.KeyNotFoundException>());
        }
    }
}
