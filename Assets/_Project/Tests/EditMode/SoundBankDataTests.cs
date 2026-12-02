using NUnit.Framework;
using SushiPanic.Game.Feedback;
using UnityEditor;

namespace SushiPanic.Tests.EditMode
{
    /// <summary>The shipped sound bank has a clip for every moment of the feedback matrix.</summary>
    public sealed class SoundBankDataTests
    {
        private const string BankPath = "Assets/_Project/Settings/SoundBank.asset";

        [Test]
        public void ShippedBank_HasAClipForEveryCue()
        {
            var bank = AssetDatabase.LoadAssetAtPath<SoundBank>(BankPath);
            Assert.That(bank, Is.Not.Null, $"Missing {BankPath}. Rebuild the scene: Sushi Panic/Scene/Rebuild Main Scene.");

            Assert.That(bank.Validate(), Is.Empty);
        }
    }
}
