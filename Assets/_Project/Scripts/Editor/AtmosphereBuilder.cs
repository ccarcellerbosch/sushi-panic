using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SushiPanic.Editor
{
    /// <summary>
    /// The night around the diorama (spec §11): post-processing (bloom on the paper lanterns, a warm grade, a navy
    /// vignette) and a navy gradient behind everything. Built from code like the rest of the scene; the numbers live here.
    /// </summary>
    internal static class AtmosphereBuilder
    {
        private const string VolumeProfilePath = "Assets/_Project/Settings/NightVolumeProfile.asset";

        // Only what glows passes the threshold: the lanterns and the embers, not the lit cream walls.
        private const float BloomThreshold = 1.05f;
        private const float BloomIntensity = 1.5f;
        private const float BloomScatter = 0.65f;

        private const float VignetteIntensity = 0.28f;

        // The mockup's golden cast: a warm filter and a little more saturation.
        private static readonly Color WarmFilter = new Color32(255, 242, 224, 255);
        private const float Saturation = 12f;
        private static readonly Color VignetteColor = new Color(0.02f, 0.03f, 0.09f);

        private static readonly Color BackdropTop = new Color32(44, 48, 92, 255);
        private static readonly Color BackdropMiddle = new Color32(24, 30, 58, 255);
        private static readonly Color BackdropBottom = new Color32(10, 13, 28, 255);

        // Far enough to sit behind the whole diorama, inside the far clip plane.
        private const float BackdropDistanceShare = 0.9f;

        // Wide enough for any screen shape and any pan within the camera's bounds.
        private const float BackdropOverscan = 3f;

        public static void CreateVolume()
        {
            var profile = EditorAssets.GetOrCreateAsset<VolumeProfile>(VolumeProfilePath);

            var bloom = Override<Bloom>(profile);
            bloom.threshold.Override(BloomThreshold);
            bloom.intensity.Override(BloomIntensity);
            bloom.scatter.Override(BloomScatter);
            bloom.highQualityFiltering.Override(false);

            // A quarter-resolution start and few passes keep it cheap on a phone.
            bloom.downscale.Override(BloomDownscaleMode.Quarter);
            bloom.maxIterations.Override(4);

            var grading = Override<ColorAdjustments>(profile);
            grading.colorFilter.Override(WarmFilter);
            grading.saturation.Override(Saturation);

            var vignette = Override<Vignette>(profile);
            vignette.intensity.Override(VignetteIntensity);
            vignette.smoothness.Override(0.5f);
            vignette.color.Override(VignetteColor);

            EditorUtility.SetDirty(profile);

            var volume = new GameObject("Night Volume").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        /// <summary>A navy gradient that follows the camera, behind everything (spec §11: "a dark navy gradient").</summary>
        public static void CreateBackdrop(Camera camera, float maxOrthographicSize, GreyboxPalette palette)
        {
            Mesh mesh = GreyboxMeshes.VerticalGradient("GB_NightBackdrop", BackdropTop, BackdropMiddle, BackdropBottom);
            var backdrop = new GameObject("Night Backdrop");
            backdrop.transform.SetParent(camera.transform, false);
            backdrop.transform.localPosition = new Vector3(0f, 0f, camera.farClipPlane * BackdropDistanceShare);
            float height = maxOrthographicSize * 2f * BackdropOverscan;
            backdrop.transform.localScale = new Vector3(height, height, 1f);
            backdrop.AddComponent<MeshFilter>().sharedMesh = mesh;

            var renderer = backdrop.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = palette.Backdrop;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        // A profile component must also be saved inside the profile asset, or it is lost on reload.
        private static T Override<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (profile.TryGet(out T component))
            {
                return component;
            }

            component = profile.Add<T>(overrides: false);
            component.name = typeof(T).Name;
            component.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(component, profile);
            return component;
        }
    }
}
