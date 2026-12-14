using UnityEngine.Scripting.APIUpdating;
using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace EB.PSXFramework
{
    [MovedFrom("PSXFramework")]
    public enum PSXBloomQuality
    {
        Full = 0, Economy = 1
    }
    [MovedFrom("PSXFramework")]
    [Serializable] public sealed class PSXBloomQualityParameter : VolumeParameter<PSXBloomQuality>
    {
        public PSXBloomQualityParameter(PSXBloomQuality value, bool overrideState = false) : base(value, overrideState)
        {
        }
    }
    [Serializable, VolumeComponentMenu("PSX Ultimate Framework/03 - Post Processing/Retro Bloom")]
    [UnityEngine.Rendering.DisplayInfo(name = "PSX Retro Bloom")]
    [SupportedOnRenderPipeline(typeof(UniversalRenderPipelineAsset))]
    [MovedFrom("PSXFramework")]
    public sealed class PSXBloomVolume : VolumeComponent, IPostProcessComponent
    {
        [Space(9), Header("Glow"), Space(4)]
        [UnityEngine.Rendering.DisplayInfo(name = "Intensity", order = 0)]
        [Tooltip("Strength of the added glow.")]
        public ClampedFloatParameter intensity = new ClampedFloatParameter(0f,0f,3f);
        [UnityEngine.Rendering.DisplayInfo(name = "Threshold", order = 1)]
        [Tooltip("Brightness required to contribute to glow.")]
        public ClampedFloatParameter threshold = new ClampedFloatParameter(1f,0f,4f);
        [UnityEngine.Rendering.DisplayInfo(name = "Radius", order = 2)]
        [Tooltip("Sample distance in render pixels.")]
        public ClampedFloatParameter radius = new ClampedFloatParameter(4f,0.5f,24f);
        [Space(9), Header("Performance"), Space(4)]
        [UnityEngine.Rendering.DisplayInfo(name = "Quality", order = 3)]
        [Tooltip("Full uses 17 samples; Economy uses 9.")]
        public PSXBloomQualityParameter quality = new PSXBloomQualityParameter(PSXBloomQuality.Full);
        public bool IsActive() => active && intensity.value > .0001f;
        public bool IsTileCompatible() => false;
    }
}
