using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SushiPanic.Domain.Core;

namespace SushiPanic.Tests.EditMode
{
    /// <summary>
    /// Guards the layering rules from the spec (§13) so they cannot erode silently.
    /// </summary>
    public sealed class ArchitectureTests
    {
        private static readonly Assembly DomainAssembly = typeof(IRandom).Assembly;

        [Test]
        public void Domain_DoesNotReferenceUnity()
        {
            string[] unityReferences = DomainAssembly.GetReferencedAssemblies()
                .Select(reference => reference.Name)
                .Where(name => name.StartsWith("UnityEngine") || name.StartsWith("UnityEditor") || name.StartsWith("Unity."))
                .ToArray();

            Assert.That(unityReferences, Is.Empty,
                "SushiPanic.Domain must stay pure C#. Found: " + string.Join(", ", unityReferences));
        }

        [Test]
        public void Domain_DoesNotReferenceOtherGameAssemblies()
        {
            string[] gameReferences = DomainAssembly.GetReferencedAssemblies()
                .Select(reference => reference.Name)
                .Where(name => name.StartsWith("SushiPanic."))
                .ToArray();

            Assert.That(gameReferences, Is.Empty,
                "SushiPanic.Domain is the innermost layer. Found: " + string.Join(", ", gameReferences));
        }
    }
}
