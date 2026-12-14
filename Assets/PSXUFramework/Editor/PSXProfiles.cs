using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
namespace EB.PSXFramework.Editor
{
    // Creates standalone profiles; never changes the scene or existing profiles.
    internal static class PSXProfiles
    {
        [MenuItem("Tools/PSX Ultimate Framework/Create Profile/Authentic PSX")]
        private static void Authentic() => Create("Authentic PSX", 240, 5, 0.65f, 1f, PSXDitherPattern.Bayer4x4);
        [MenuItem("Tools/PSX Ultimate Framework/Create Profile/Modern Retro")]
        private static void Modern() => Create("Modern Retro", 480, 7, 0.25f, 0.7f, PSXDitherPattern.Bayer4x4);
        [MenuItem("Tools/PSX Ultimate Framework/Create Profile/Low Color")]
        private static void LowColor() => Create("Low Color", 180, 3, 1f, 1f, PSXDitherPattern.Bayer8x8);
        [MenuItem("Tools/PSX Ultimate Framework/Create Profile/Analog Horror")]
        private static void Horror() => Create("Analog Horror", 240, 5, .5f, 1f, PSXDitherPattern.Bayer4x4, 1);
        [MenuItem("Tools/PSX Ultimate Framework/Create Profile/CRT Arcade")]
        private static void Arcade() => Create("CRT Arcade", 240, 5, .4f, 1f, PSXDitherPattern.Bayer4x4, 2);
        [MenuItem("Tools/PSX Ultimate Framework/Create Profile/Silent Fog")]
        private static void Fog() => Create("Silent Fog", 320, 6, .35f, 1f, PSXDitherPattern.Bayer4x4, 3);
        [MenuItem("Tools/PSX Ultimate Framework/Create Profile/Clean VHS")]
        private static void CleanVHS() => Create("Clean VHS", 240, 5, 0, 0, PSXDitherPattern.Bayer4x4, 4);
        [MenuItem("Tools/PSX Ultimate Framework/Create Profile/Soft Film")]
        private static void SoftFilm() => Create("Soft Film", 240, 5, 0, 0, PSXDitherPattern.Bayer4x4, 5);
        private static T Add<T>(VolumeProfile profile) where T : VolumeComponent
        {
            var component=profile.Add<T>(true);
            AssetDatabase.AddObjectToAsset(component,profile);
            EditorUtility.SetDirty(component);
            return component;
        }
        private static void Create(string title, int pixels, int bits, float dither, float pixelation, PSXDitherPattern pattern, int style=0)
        {
            string path = EditorUtility.SaveFilePanelInProject("Create PSX Volume Profile", title, "asset", "Choose where to save the new profile.");
            if (string.IsNullOrEmpty(path)) return;
            path = AssetDatabase.GenerateUniqueAssetPath(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            if(style<4)
            {
                var effect = profile.Add<PSXRetroVolume>(true);
                effect.name = "Retro Screen";
                effect.intensity.value = 1f;
                effect.verticalPixels.value = pixels;
                effect.pixelation.value = pixelation;
                effect.colorBitsPrecision.value = bits;
                effect.colorBits.value = bits;
                // legacy compatibility
                effect.quantization.value = 1f;
                effect.dithering.value = dither;
                effect.ditherPattern.value = pattern;
                effect.ditherScale.value = 1;
                AssetDatabase.AddObjectToAsset(effect, profile);
                EditorUtility.SetDirty(effect);
            }
            if(style==1 || style==2)
            {
                var crt=Add<PSXCRTVolume>(profile);
                crt.intensity.value=1;
                crt.scanlines.value=.3f;
                crt.curvature.value=.05f;
            }
            if(style==1)
            {
                var vhs=Add<PSXVHSVolume>(profile);
                vhs.intensity.value=.65f;
            }
            if(style==3)
            {
                var fog=Add<PSXFogVolume>(profile);
                fog.intensity.value=1;
                fog.startDistance.value=3;
                fog.endDistance.value=22;
            }
            if(style==4)
            {
                var vhs=Add<PSXVHSVolume>(profile);
                vhs.intensity.value=.65f;
                vhs.glitch.value=0;
                vhs.tracking.value=.12f;
            }
            if(style==5)
            {
                var grain=Add<PSXGrainVolume>(profile);
                grain.intensity.value=.18f;
                grain.size.value=.7f;
                var vignette=Add<PSXVignetteVolume>(profile);
                vignette.intensity.value=.2f;
                var bleach=Add<PSXBleachVolume>(profile);
                bleach.intensity.value=.18f;
            }
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            Selection.activeObject = profile;
            EditorGUIUtility.PingObject(profile);
        }
    }
}
