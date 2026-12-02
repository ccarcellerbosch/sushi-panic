#if UNITY_ANDROID
using System.IO;
using UnityEditor.Android;

namespace SushiPanic.Editor
{
    /// <summary>
    /// Adds the VIBRATE permission to the generated Android manifest, which the haptics need (spec §13). Unity only
    /// adds it by itself when code calls <c>Handheld.Vibrate</c>, which the game doesn't.
    /// </summary>
    internal sealed class AndroidVibratePermission : IPostGenerateGradleAndroidProject
    {
        private const string Permission = "android.permission.VIBRATE";

        public int callbackOrder => 0;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string manifestPath = Path.Combine(path, "src", "main", "AndroidManifest.xml");
            string manifest = File.ReadAllText(manifestPath);
            if (manifest.Contains(Permission))
            {
                return;
            }

            manifest = manifest.Replace("<application", $"<uses-permission android:name=\"{Permission}\" />\n  <application");
            File.WriteAllText(manifestPath, manifest);
        }
    }
}
#endif
