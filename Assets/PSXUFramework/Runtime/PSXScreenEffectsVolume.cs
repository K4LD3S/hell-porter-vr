using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace EB.PSXFramework
{
    public enum PSXMosaicShape { Square = 0, Circular = 1 }

    [Serializable]
    public sealed class PSXMosaicShapeParameter : VolumeParameter<PSXMosaicShape>
    {
        public PSXMosaicShapeParameter(PSXMosaicShape value, bool overrideState = false) : base(value, overrideState) { }
    }

    [Serializable]
    public sealed class PSXTextureParameter : VolumeParameter<Texture>
    {
        public PSXTextureParameter(Texture value, bool overrideState = false) : base(value, overrideState) { }
    }

    [Serializable, VolumeComponentMenu("PSX Ultimate Framework/03 - Post Processing/Screen Effects")]
    [UnityEngine.Rendering.DisplayInfo(name = "PSX Screen Effects")]
    [SupportedOnRenderPipeline(typeof(UniversalRenderPipelineAsset))]
    public sealed class PSXScreenEffectsVolume : VolumeComponent, IPostProcessComponent
    {
        [Space(9), Header("Mosaic"), Space(4)]
        [Tooltip("Blend of the mosaic effect. Zero disables this effect.")]
        public ClampedFloatParameter mosaicIntensity = new ClampedFloatParameter(0f, 0f, 1f);
        [Tooltip("Approximate tile size in screen pixels.")]
        public ClampedIntParameter mosaicCellSize = new ClampedIntParameter(12, 2, 128);
        [Tooltip("Square tiles or circular dots.")]
        public PSXMosaicShapeParameter mosaicShape = new PSXMosaicShapeParameter(PSXMosaicShape.Square);
        [Tooltip("Gap between circular tiles, as a fraction of the tile radius.")]
        public ClampedFloatParameter mosaicGap = new ClampedFloatParameter(0.08f, 0f, 0.45f);
        [Tooltip("Color visible between circular mosaic tiles.")]
        public ColorParameter mosaicBackground = new ColorParameter(Color.black);

        [Space(9), Header("Wobble / Drunkenness"), Space(4)]
        [Tooltip("Strength of the animated screen distortion. Zero disables it.")]
        public ClampedFloatParameter wobbleIntensity = new ClampedFloatParameter(0f, 0f, 1f);
        [Tooltip("Animation speed.")]
        public ClampedFloatParameter wobbleSpeed = new ClampedFloatParameter(1.2f, 0f, 8f);
        [Tooltip("Number of waves across the screen.")]
        public ClampedFloatParameter wobbleFrequency = new ClampedFloatParameter(18f, 1f, 80f);

        [Space(9), Header("Pulsing Damage"), Space(4)]
        [Tooltip("Overall red damage overlay strength. Can be animated from gameplay code.")]
        public ClampedFloatParameter damageIntensity = new ClampedFloatParameter(0f, 0f, 1f);
        [Tooltip("Color of the damage overlay.")]
        public ColorParameter damageColor = new ColorParameter(new Color(0.78f, 0.025f, 0.025f, 1f));
        [Tooltip("When enabled, the damage overlay pulses continuously.")]
        public BoolParameter damageLoop = new BoolParameter(false);
        [Tooltip("Pulse cycles per second. Ignored when Loop is disabled.")]
        public ClampedFloatParameter damagePulseSpeed = new ClampedFloatParameter(1.5f, 0f, 8f);
        [Tooltip("Optional grayscale mask. White pixels receive more damage tint; leave empty for the built-in pixelated pattern.")]
        public PSXTextureParameter damageTexture = new PSXTextureParameter(null);
        [Tooltip("Blend from the built-in pixelated pattern to the assigned texture mask.")]
        public ClampedFloatParameter damageTextureBlend = new ClampedFloatParameter(1f, 0f, 1f);
        [Tooltip("Tiling applied to the optional damage mask.")]
        public ClampedFloatParameter damageTextureTiling = new ClampedFloatParameter(1f, 0.1f, 20f);
        [Tooltip("Resolution of the built-in pixelated damage pattern.")]
        public ClampedIntParameter damagePixelSize = new ClampedIntParameter(96, 16, 320);

        public bool IsActive() => active && (mosaicIntensity.value > 0.0001f || wobbleIntensity.value > 0.0001f || damageIntensity.value > 0.0001f);
        public bool IsTileCompatible() => false;
    }
}
