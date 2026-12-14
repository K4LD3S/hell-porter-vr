using UnityEngine.Scripting.APIUpdating;
using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace EB.PSXFramework
{
    [Serializable, VolumeComponentMenu("PSX Ultimate Framework/03 - Post Processing/Vignette")]
    [UnityEngine.Rendering.DisplayInfo(name = "PSX Vignette")]
    [SupportedOnRenderPipeline(typeof(UniversalRenderPipelineAsset))]
    [MovedFrom("PSXFramework")]
    public sealed class PSXVignetteVolume : VolumeComponent, IPostProcessComponent
    {
        [Space(9), Header("Appearance"), Space(4)]
        [UnityEngine.Rendering.DisplayInfo(name = "Intensity", order = 0)]
        [Tooltip("Overall edge tint strength.")]
        public ClampedFloatParameter intensity = new ClampedFloatParameter(0f,0f,1f);
        [Space(9), Header("Shape"), Space(4)]
        [UnityEngine.Rendering.DisplayInfo(name = "Radius", order = 2)]
        [Tooltip("Size of the clear center.")]
        public ClampedFloatParameter radius = new ClampedFloatParameter(0.65f,0.05f,1.5f);
        [UnityEngine.Rendering.DisplayInfo(name = "Softness", order = 3)]
        [Tooltip("Width of the transition.")]
        public ClampedFloatParameter softness = new ClampedFloatParameter(0.35f,0.01f,1f);
        [UnityEngine.Rendering.DisplayInfo(name = "Color", order = 1)]
        [Tooltip("Edge tint.")]
        public ColorParameter color = new ColorParameter(Color.black);
        public bool IsActive() => active && intensity.value > .0001f;
        public bool IsTileCompatible() => false;
    }
}
