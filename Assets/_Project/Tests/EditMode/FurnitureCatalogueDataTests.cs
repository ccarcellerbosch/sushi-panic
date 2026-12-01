using NUnit.Framework;
using SushiPanic.Domain.Catalogue;
using SushiPanic.Game.Furniture;
using SushiPanic.Game.Rules;
using SushiPanic.Tests.EditMode.Domain;
using UnityEditor;

namespace SushiPanic.Tests.EditMode
{
    /// <summary>The shipped furniture catalogue names and shows every piece the shipped shop sells.</summary>
    public sealed class FurnitureCatalogueDataTests
    {
        private const string FurniturePath = "Assets/_Project/Settings/FurnitureCatalogue.asset";
        private const string RulesPath = "Assets/_Project/Settings/RulesSettings.asset";

        private FurnitureCatalogue _furniture;
        private GameCatalogue _rules;

        [OneTimeSetUp]
        public void LoadShippedAssets()
        {
            _furniture = AssetDatabase.LoadAssetAtPath<FurnitureCatalogue>(FurniturePath);
            Assert.That(_furniture, Is.Not.Null, $"Missing {FurniturePath}. Rebuild the scene: Sushi Panic/Scene/Rebuild Main Scene.");
            _rules = AssetDatabase.LoadAssetAtPath<RulesSettings>(RulesPath).ToCatalogue();
        }

        [Test]
        public void ShippedCatalogue_MatchesTheShippedRules()
        {
            Assert.That(_furniture.Validate(_rules), Is.Empty);
        }

        [Test]
        public void ShopNames_FollowTheSpecTable()
        {
            Assert.That(_furniture.DisplayName(SpecCatalogue.Bamboo), Is.EqualTo("Potted Bamboo"));
            Assert.That(_furniture.DisplayName(SpecCatalogue.ManekiNeko), Is.EqualTo("Maneki-neko"));
        }

        [Test]
        public void AnyMismatchWithTheRules_IsReported()
        {
            GameCatalogue fewerPieces = SpecCatalogue.Create(furniture: new[] { SpecCatalogue.Furniture()[SpecCatalogue.Table] });

            Assert.That(_furniture.Validate(fewerPieces), Has.Some.Contains("in the rules"));
        }
    }
}
