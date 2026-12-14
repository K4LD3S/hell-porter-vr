using UnityEngine.Scripting.APIUpdating;
using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace EB.PSXFramework
{
    [Serializable, VolumeComponentMenu("PSX Ultimate Framework/03 - Post Processing/Film Grain")]
    [UnityEngine.Rendering.DisplayInfo(name = "PSX Film Grain")]
    [SupportedOnRenderPipeline(typeof(UniversalRenderPipelineAsset))]
    [MovedFrom("PSXFramework")]
    public sealed class PSXGrainVolume : VolumeComponent, IPostProcessComponent
    {
        [Space(9), Header("Appearance"), Space(4)]
        [UnityEngine.Rendering.DisplayInfo(name = "Intensity", order = 0)]
        [Tooltip("Noise strength.")]
        public ClampedFloatParameter intensity = new ClampedFloatParameter(0f,0f,1f);
        [UnityEngine.Rendering.DisplayInfo(name = "Size", order = 1)]
        [Tooltip("Native render pixels; below one approximates subpixel grain.")]
        public ClampedFloatParameter size = new ClampedFloatParameter(1f,0.1f,4f);
        [Space(9), Header("Animation"), Space(4)]
        [UnityEngine.Rendering.DisplayInfo(name = "Speed", order = 2)]
        [Tooltip("Noise animation rate; zero freezes it.")]
        public ClampedFloatParameter speed = new ClampedFloatParameter(12f,0f,60f);
        public bool IsActive() => active && intensity.value > .0001f;
        public bool IsTileCompatible() => false;
    }
}
