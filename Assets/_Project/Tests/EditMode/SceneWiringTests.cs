using System.Collections.Generic;
using NUnit.Framework;
using SushiPanic.Game.Furniture;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SushiPanic.Tests.EditMode
{
    /// <summary>
    /// Every reference the scene builder wires is really there. A missing one would otherwise only show up as a
    /// NullReferenceException once the game runs on a phone.
    /// </summary>
    public sealed class SceneWiringTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Main.unity";
        private const string ItemPrefabPath = "Assets/_Project/Prefabs/ItemView.prefab";
        private const string FurnitureCataloguePath = "Assets/_Project/Settings/FurnitureCatalogue.asset";
        private const string ProjectNamespace = "SushiPanic.";
        private const string TutorialKitNamespace = "TutorialKit.";

        // Fields a Unity base class declares, such as a Graphic's optional material.
        private const string EngineFieldPrefix = "m_";

        private Scene _scene;

        [OneTimeSetUp]
        public void OpenScene() => _scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

        [OneTimeTearDown]
        public void CloseScene() => EditorSceneManager.CloseScene(_scene, removeScene: true);

        [Test]
        public void MainScene_HasNoUnassignedReferences()
        {
            var missing = new List<string>();
            foreach (GameObject root in _scene.GetRootGameObjects())
            {
                CollectUnassigned(root, missing);
            }

            Assert.That(missing, Is.Empty);
        }

        [Test]
        public void ItemPrefab_HasNoUnassignedReferences()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ItemPrefabPath);
            Assert.That(prefab, Is.Not.Null, $"Missing {ItemPrefabPath}. Rebuild the scene.");

            var missing = new List<string>();
            CollectUnassigned(prefab, missing);
            Assert.That(missing, Is.Empty);
        }

        [Test]
        public void FurniturePrefabs_HaveNoUnassignedReferences()
        {
            var catalogue = AssetDatabase.LoadAssetAtPath<FurnitureCatalogue>(FurnitureCataloguePath);
            Assert.That(catalogue, Is.Not.Null, $"Missing {FurnitureCataloguePath}. Rebuild the scene.");

            var missing = new List<string>();
            for (int furniture = 0; furniture < catalogue.Count; furniture++)
            {
                FurnitureView prefab = catalogue.Prefab(furniture);
                Assert.That(prefab, Is.Not.Null, $"Piece {furniture} has no prefab. Rebuild the scene.");
                CollectUnassigned(prefab.gameObject, missing);
            }

            Assert.That(missing, Is.Empty);
        }

        // Only the project's own components and the Tutorial Kit's: engine components have optional references by design.
        private static void CollectUnassigned(GameObject root, ICollection<string> missing)
        {
            foreach (MonoBehaviour component in root.GetComponentsInChildren<MonoBehaviour>(includeInactive: true))
            {
                if (component == null || !IsChecked(component))
                {
                    continue;
                }

                SerializedProperty property = new SerializedObject(component).GetIterator();
                while (property.NextVisible(enterChildren: true))
                {
                    if (property.propertyType == SerializedPropertyType.ObjectReference &&
                        property.objectReferenceValue == null &&
                        !property.name.StartsWith(EngineFieldPrefix))
                    {
                        missing.Add($"{component.gameObject.name}/{component.GetType().Name}.{property.propertyPath}");
                    }
                }
            }
        }

        private static bool IsChecked(MonoBehaviour component)
        {
            string type = component.GetType().FullName;
            return type.StartsWith(ProjectNamespace) || type.StartsWith(TutorialKitNamespace);
        }
    }
}
