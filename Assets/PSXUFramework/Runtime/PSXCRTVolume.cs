using UnityEngine.Scripting.APIUpdating;
using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace EB.PSXFramework
{
    [Serializable, VolumeComponentMenu("PSX Ultimate Framework/04 - CRT and Analog/CRT Display")]
    [UnityEngine.Rendering.DisplayInfo(name = "PSX CRT Display")]
    [SupportedOnRenderPipeline(typeof(UniversalRenderPipelineAsset))]
    [MovedFrom("PSXFramework")]
    public sealed class PSXCRTVolume : VolumeComponent, IPostProcessComponent
    {
        [Space(9), Header("Display"), Space(4)]
        [UnityEngine.Rendering.DisplayInfo(name = "Intensity", order = 0)]
        [Tooltip("Master blend.")]
        public ClampedFloatParameter intensity = new ClampedFloatParameter(0f,0f,1f);
        [Space(9), Header("Scanlines"), Space(4)]
        [UnityEngine.Rendering.DisplayInfo(name = "Scanlines", order = 3)]
        [Tooltip("Dark horizontal line intensity.")]
        public ClampedFloatParameter scanlines = new ClampedFloatParameter(.35f,0f,1f);
        [UnityEngine.Rendering.DisplayInfo(name = "Line Count", order = 4)]
        [Tooltip("Number of scanline periods.")]
        public ClampedFloatParameter lineCount = new ClampedFloatParameter(240f,60f,1080f);
        [UnityEngine.Rendering.DisplayInfo(name = "Curvature", order = 2)]
        [Tooltip("Screen barrel distortion.")]
        public ClampedFloatParameter curvature = new ClampedFloatParameter(.08f,0f,.35f);
        [Space(9), Header("Phosphor Mask"), Space(4)]
        [UnityEngine.Rendering.DisplayInfo(name = "Phosphor Mask", order = 5)]
        [Tooltip("RGB mask strength.")]
        public ClampedFloatParameter phosphorMask = new ClampedFloatParameter(.2f,0f,1f);
        [UnityEngine.Rendering.DisplayInfo(name = "Mask Pitch", order = 6)]
        [Tooltip("Mask spacing in render pixels.")]
        public ClampedFloatParameter maskPitch = new ClampedFloatParameter(3f,3f,12f);
        [Space(9), Header("Signal"), Space(4)]
        [UnityEngine.Rendering.DisplayInfo(name = "Chromatic Aberration", order = 7)]
        [Tooltip("Radial channel separation.")]
        public ClampedFloatParameter chromaticAberration = new ClampedFloatParameter(0f,0f,8f);
        [UnityEngine.Rendering.DisplayInfo(name = "Flicker", order = 8)]
        [Tooltip("Animated brightness variation.")]
        public ClampedFloatParameter flicker = new ClampedFloatParameter(0f,0f,.2f);
        [UnityEngine.Rendering.DisplayInfo(name = "Brightness", order = 1)]
        [Tooltip("Brightness compensation.")]
        public ClampedFloatParameter brightness = new ClampedFloatParameter(1f,.5f,2f);
        public bool IsActive() => active && intensity.value > .0001f;
        public bool IsTileCompatible() => false;
    }
}
