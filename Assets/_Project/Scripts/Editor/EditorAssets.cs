using System.IO;
using UnityEditor;
using UnityEngine;

namespace SushiPanic.Editor
{
    /// <summary>Small AssetDatabase helpers shared by the editor tools.</summary>
    internal static class EditorAssets
    {
        /// <summary>Creates every missing folder of an <c>Assets/...</c> path through the AssetDatabase.</summary>
        public static void EnsureFolder(string path)
        {
            path = path.Replace('\\', '/');
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        /// <summary>Loads a ScriptableObject, creating it with default values if it does not exist yet.</summary>
        public static T GetOrCreateAsset<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
            {
                return asset;
            }

            EnsureFolder(Path.GetDirectoryName(path));
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
