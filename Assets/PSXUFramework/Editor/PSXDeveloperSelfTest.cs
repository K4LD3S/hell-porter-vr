using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace EB.PSXFramework.Editor
{
    // Run inside Unity on transient objects. No scenes, pipeline assets or project settings are changed.
    internal static class PSXDeveloperSelfTest
    {
        static void Require(bool condition, string reason)
        {
            if (!condition) throw new InvalidOperationException(reason);
        }
        internal static string Run()
        {
            Material source = null, target = null;
            PSXFogVolume fog = null, destination = null;
            VolumeProfile profile = null, targetProfile = null;
            try
            {
                var shader = Shader.Find("PSX Framework/Surface");
                Require(shader != null, "Surface shader not found.");
                source = new Material(shader);
                target = new Material(shader);
                source.SetFloat("_Snap", .34f);
                source.SetColor("_BaseColor", new Color(.2f, .4f, .6f, 1));
                source.SetTextureScale("_BaseMap", new Vector2(2, 3));
                target.SetTexture("_BaseMap", Texture2D.whiteTexture);
                var materialPreset = PSXDeveloperPresets.Parse(JsonUtility.ToJson(PSXDeveloperPresets.Capture(source)));
                Require(PSXDeveloperPresets.Apply(target, materialPreset) > 0, "Material preset had no matching fields.");
                Require(Mathf.Abs(target.GetFloat("_Snap") - .34f) < .001f, "Material numeric round-trip failed.");
                Require(Mathf.Abs(target.GetColor("_BaseColor").g - .4f) < .001f, "Material color round-trip failed.");
                Require(target.GetTextureScale("_BaseMap") == new Vector2(2, 3), "Texture tiling round-trip failed.");
                Require(target.GetTexture("_BaseMap") == Texture2D.whiteTexture, "Existing texture reference was overwritten.");
                fog = ScriptableObject.CreateInstance<PSXFogVolume>();
                destination = ScriptableObject.CreateInstance<PSXFogVolume>();
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                targetProfile = ScriptableObject.CreateInstance<VolumeProfile>();
                profile.components.Add(fog);
                targetProfile.components.Add(destination);
                fog.intensity.Override(.63f);
                fog.startDistance.Override(7);
                fog.skyFog.overrideState = false;
                destination.skyFog.overrideState = true;
                var volumePreset = PSXDeveloperPresets.Parse(JsonUtility.ToJson(PSXDeveloperPresets.Capture(profile)));
                Require(!PSXDeveloperPresets.Compatible(target, volumePreset), "Incompatible material accepted.");
                Require(PSXDeveloperPresets.Apply(targetProfile, volumePreset) > 0, "Volume profile preset had no matching fields.");
                Require(Mathf.Abs(destination.intensity.value - .63f) < .001f && destination.intensity.overrideState, "Volume value/override round-trip failed.");
                Require(Mathf.Abs(destination.startDistance.value - 7) < .001f && !destination.skyFog.overrideState, "Volume fields or override states failed.");
                bool rejected = false;
                try { PSXDeveloperPresets.Parse("{\"schema\":999,\"kind\":\"Material\"}"); }
                catch (FormatException) { rejected = true; }
                Require(rejected, "Unsupported schema accepted.");
                return "Preset smoke test passed: material value/color/tiling, texture preservation, Volume values/overrides, incompatible target and unsupported schema. No GPU or build test.";
            }
            finally
            {
                if (source != null) Object.DestroyImmediate(source);
                if (target != null) Object.DestroyImmediate(target);
                if (profile != null) { profile.components.Clear(); Object.DestroyImmediate(profile); }
                if (targetProfile != null) { targetProfile.components.Clear(); Object.DestroyImmediate(targetProfile); }
                if (fog != null) Object.DestroyImmediate(fog);
                if (destination != null) Object.DestroyImmediate(destination);
            }
        }
    }
}
