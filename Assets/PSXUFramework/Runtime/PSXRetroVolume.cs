using UnityEngine.Scripting.APIUpdating;
using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace EB.PSXFramework
{
    [MovedFrom("PSXFramework")]
    public enum PSXDitherPattern { Bayer4x4 = 0, Bayer2x2 = 1, Bayer8x8 = 2, Noise = 3 }

    [Serializable]
    [MovedFrom("PSXFramework")]
    public sealed class PSXDitherPatternParameter : VolumeParameter<PSXDitherPattern>
    {
        public PSXDitherPatternParameter(PSXDitherPattern value, bool overrideState = false)
            : base(value, overrideState) { }
    }

    [MovedFrom("PSXFramework")]
    public enum PSXPixelMode { Resolution, PixelScale }
    [MovedFrom("PSXFramework")]
    [Serializable] public sealed class PSXPixelModeParameter : VolumeParameter<PSXPixelMode>
    { public PSXPixelModeParameter(PSXPixelMode value, bool overrideState = false) : base(value, overrideState) {} }

    [Serializable, VolumeComponentMenu("PSX Ultimate Framework/01 - Retro Screen")]
    [UnityEngine.Rendering.DisplayInfo(name = "PSX Retro Screen")]
    [SupportedOnRenderPipeline(typeof(UniversalRenderPipelineAsset))]
    [MovedFrom("PSXFramework")]
    public sealed class PSXRetroVolume : VolumeComponent, IPostProcessComponent
    {
        [Space(9), Header("General"), Space(4)]
        [UnityEngine.Rendering.DisplayInfo(name = "Global Intensity", order = 0)]
        [Tooltip("Master effect blend; zero disables Retro Screen.")]
        public ClampedFloatParameter intensity = new ClampedFloatParameter(0f, 0f, 1f);
        [UnityEngine.Rendering.DisplayInfo(name = "Mode", order = 2)]
        [Tooltip("Fixed vertical resolution or fractional pixel blocks.")]
        public PSXPixelModeParameter pixelMode = new PSXPixelModeParameter(PSXPixelMode.Resolution);
        [HideInInspector] public ClampedIntParameter pixelScale = new ClampedIntParameter(0, 0, 64);
        [UnityEngine.Rendering.DisplayInfo(name = "Pixel Scale (0 = off)", order = 4)]
        [Tooltip("Integer N uses blocks of N+1 pixels; fractions blend adjacent grids.")]
        public ClampedFloatParameter pixelScalePrecision = new ClampedFloatParameter(0f, 0f, 64f);
        [UnityEngine.Rendering.DisplayInfo(name = "Resolution (vertical)", order = 3)]
        [Tooltip("Zero uses native render resolution; does not change URP Render Scale.")]
        public ClampedFloatParameter verticalPixels = new ClampedFloatParameter(240f, 0f, 2160f);
        [Space(9), Header("Pixelation"), Space(4)]
        [UnityEngine.Rendering.DisplayInfo(name = "Pixelation Intensity", order = 1)]
        [Tooltip("Blend between original and virtual pixels.")]
        public ClampedFloatParameter pixelation = new ClampedFloatParameter(1f, 0f, 1f);
        [Tooltip("Five bits per RGB channel approximates RGB555.")]
        [HideInInspector] public ClampedIntParameter colorBits = new ClampedIntParameter(5, 1, 8);
        [UnityEngine.Rendering.DisplayInfo(name = "Color Bits", order = 6)]
        [Tooltip("Fractional values blend adjacent bit depths. Five bits approximates RGB555.")]
        public ClampedFloatParameter colorBitsPrecision = new ClampedFloatParameter(5f, 1f, 8f);
        [Space(9), Header("Color Reduction"), Space(4)]
        [UnityEngine.Rendering.DisplayInfo(name = "Color Intensity", order = 5)]
        [Tooltip("Zero keeps original colors and disables color dithering.")]
        public ClampedFloatParameter quantization = new ClampedFloatParameter(1f, 0f, 1f);
        [Space(9), Header("Dithering"), Space(4)]
        [UnityEngine.Rendering.DisplayInfo(name = "Dither Intensity", order = 7)]
        [Tooltip("Dither strength before quantization.")]
        public ClampedFloatParameter dithering = new ClampedFloatParameter(0.65f, 0f, 1f);
        [UnityEngine.Rendering.DisplayInfo(name = "Dither Pattern", order = 8)]
        [Tooltip("Ordered Bayer patterns or static noise.")]
        public PSXDitherPatternParameter ditherPattern = new PSXDitherPatternParameter(PSXDitherPattern.Bayer4x4);
        [UnityEngine.Rendering.DisplayInfo(name = "Dither Scale", order = 9)]
        [Tooltip("Size of the pattern in virtual pixels.")]
        public ClampedIntParameter ditherScale = new ClampedIntParameter(1, 1, 4);

        // Keep the original serialized parameter names for Alpha 0.3 profiles.
        [SerializeField, HideInInspector] private int precisionSchema;
        protected override void OnEnable()
        {
            if (precisionSchema == 0)
            {
                pixelScalePrecision.value = pixelScale.value;
                pixelScalePrecision.overrideState = pixelScale.overrideState;
                colorBitsPrecision.value = colorBits.value;
                colorBitsPrecision.overrideState = colorBits.overrideState;
                precisionSchema = 1;
            }
            base.OnEnable();
        }

        public bool IsActive() => active && intensity.value > 0.0001f &&
            ((pixelation.value > 0.0001f && (pixelMode.value == PSXPixelMode.Resolution ? verticalPixels.value > 0.5f : pixelScalePrecision.value > 0.0001f)) || quantization.value > 0.0001f);
        public bool IsTileCompatible() => false;
    }
}
