using UnityEngine.Scripting.APIUpdating;
using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace EB.PSXFramework
{
    [Serializable, VolumeComponentMenu("PSX Ultimate Framework/03 - Post Processing/Bleach Bypass")]
    [UnityEngine.Rendering.DisplayInfo(name = "PSX Bleach Bypass")]
    [SupportedOnRenderPipeline(typeof(UniversalRenderPipelineAsset))]
    [MovedFrom("PSXFramework")]
    public sealed class PSXBleachVolume : VolumeComponent, IPostProcessComponent
    {
        [Space(9), Header("Blend"), Space(4)]
        [UnityEngine.Rendering.DisplayInfo(name = "Intensity", order = 0)]
        [Tooltip("Blend with the original image.")]
        public ClampedFloatParameter intensity = new ClampedFloatParameter(0f,0f,1f);
        [Space(9), Header("Color Treatment"), Space(4)]
        [UnityEngine.Rendering.DisplayInfo(name = "Contrast", order = 1)]
        [Tooltip("Contrast multiplier.")]
        public ClampedFloatParameter contrast = new ClampedFloatParameter(1.2f,0.5f,3f);
        [UnityEngine.Rendering.DisplayInfo(name = "Desaturation", order = 2)]
        [Tooltip("Amount of color removed.")]
        public ClampedFloatParameter desaturation = new ClampedFloatParameter(0.8f,0f,1f);
        public bool IsActive() => active && intensity.value > .0001f;
        public bool IsTileCompatible() => false;
    }
}
