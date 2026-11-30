using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SushiPanic.Domain.Core;
using SushiPanic.Feel;
using SushiPanic.Game;

namespace SushiPanic.Tests.EditMode
{
    /// <summary>
    /// Guards the layering rules from the spec (§13) so they cannot erode silently.
    /// </summary>
    public sealed class ArchitectureTests
    {
        private static readonly Assembly DomainAssembly = typeof(IRandom).Assembly;
        private static readonly Assembly FeelAssembly = typeof(Spring).Assembly;
        private static readonly Assembly GameAssembly = typeof(GameBootstrap).Assembly;

        [Test]
        public void Domain_DoesNotReferenceUnity()
        {
            string[] unityReferences = ReferencedNames(DomainAssembly)
                .Where(name => name.StartsWith("UnityEngine") || name.StartsWith("UnityEditor") || name.StartsWith("Unity."))
                .ToArray();

            Assert.That(unityReferences, Is.Empty,
                "SushiPanic.Domain must stay pure C#. Found: " + string.Join(", ", unityReferences));
        }

        [Test]
        public void Domain_DoesNotReferenceOtherGameAssemblies()
        {
            string[] gameReferences = ReferencedNames(DomainAssembly).Where(name => name.StartsWith("SushiPanic.")).ToArray();

            Assert.That(gameReferences, Is.Empty,
                "SushiPanic.Domain is the innermost layer. Found: " + string.Join(", ", gameReferences));
        }

        [Test]
        public void Feel_DoesNotKnowAboutTheGame()
        {
            string[] gameReferences = ReferencedNames(FeelAssembly).Where(name => name.StartsWith("SushiPanic.")).ToArray();

            Assert.That(gameReferences, Is.Empty,
                "SushiPanic.Feel must stay reusable and game-agnostic. Found: " + string.Join(", ", gameReferences));
        }

        [Test]
        public void RuntimeCode_DoesNotDependOnTheEditor()
        {
            Assembly[] runtimeAssemblies = { DomainAssembly, FeelAssembly, GameAssembly };
            string[] editorReferences = runtimeAssemblies
                .SelectMany(ReferencedNames)
                .Where(name => name.StartsWith("UnityEditor") || name == "SushiPanic.Editor")
                .ToArray();

            Assert.That(editorReferences, Is.Empty,
                "Runtime assemblies must build without the editor. Found: " + string.Join(", ", editorReferences));
        }

        private static string[] ReferencedNames(Assembly assembly) =>
            assembly.GetReferencedAssemblies().Select(reference => reference.Name).ToArray();
    }
}
