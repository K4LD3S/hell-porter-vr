using UnityEngine.Scripting.APIUpdating;
using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace EB.PSXFramework
{
    [Serializable, VolumeComponentMenu("PSX Ultimate Framework/05 - VHS and Tape/VHS Signal")]
    [UnityEngine.Rendering.DisplayInfo(name = "PSX VHS Signal")]
    [SupportedOnRenderPipeline(typeof(UniversalRenderPipelineAsset))]
    [MovedFrom("PSXFramework")]
    public sealed class PSXVHSVolume : VolumeComponent, IPostProcessComponent
    {
        [Space(9), Header("General"), Space(4)]
        [UnityEngine.Rendering.DisplayInfo(name = "Intensity", order = 0)]
        [Tooltip("Master blend.")]
        public ClampedFloatParameter intensity = new ClampedFloatParameter(0f,0f,1f);
        [Space(9), Header("Signal Distortion"), Space(4)]
        [UnityEngine.Rendering.DisplayInfo(name = "Horizontal Jitter", order = 2)]
        [Tooltip("Horizontal instability.")]
        public ClampedFloatParameter horizontalJitter = new ClampedFloatParameter(0.25f,0f,1f);
        [Space(9), Header("Tracking"), Space(4)]
        [UnityEngine.Rendering.DisplayInfo(name = "Tracking", order = 4)]
        [Tooltip("Interference band strength.")]
        public ClampedFloatParameter tracking = new ClampedFloatParameter(0.2f,0f,1f);
        [UnityEngine.Rendering.DisplayInfo(name = "Tracking Speed", order = 5)]
        [Tooltip("Band movement speed.")]
        public ClampedFloatParameter trackingSpeed = new ClampedFloatParameter(0.35f,0f,3f);
        [UnityEngine.Rendering.DisplayInfo(name = "Tracking Width", order = 6)]
        [Tooltip("Band thickness as a fraction of screen height.")]
        public ClampedFloatParameter trackingWidth = new ClampedFloatParameter(0.08f,0.01f,0.3f);
        [Space(9), Header("Color Degradation"), Space(4)]
        [UnityEngine.Rendering.DisplayInfo(name = "Chroma Bleed", order = 7)]
        [Tooltip("Color smearing.")]
        public ClampedFloatParameter chromaBleed = new ClampedFloatParameter(0.35f,0f,1f);
        [UnityEngine.Rendering.DisplayInfo(name = "Chroma Offset", order = 8)]
        [Tooltip("Color displacement in pixels.")]
        public ClampedFloatParameter chromaOffset = new ClampedFloatParameter(3f,0f,24f);
        [UnityEngine.Rendering.DisplayInfo(name = "Desaturation", order = 9)]
        [Tooltip("Color loss.")]
        public ClampedFloatParameter desaturation = new ClampedFloatParameter(0.15f,0f,1f);
        [Space(9), Header("Tape Defects"), Space(4)]
        [UnityEngine.Rendering.DisplayInfo(name = "Tape Noise", order = 10)]
        [Tooltip("Electronic noise.")]
        public ClampedFloatParameter tapeNoise = new ClampedFloatParameter(0.2f,0f,1f);
        [UnityEngine.Rendering.DisplayInfo(name = "Dropouts", order = 11)]
        [Tooltip("Horizontal tape defects.")]
        public ClampedFloatParameter dropouts = new ClampedFloatParameter(0.08f,0f,1f);
        [UnityEngine.Rendering.DisplayInfo(name = "Glitch", order = 3)]
        [Tooltip("Random displaced strips.")]
        public ClampedFloatParameter glitch = new ClampedFloatParameter(0.05f,0f,1f);
        [UnityEngine.Rendering.DisplayInfo(name = "Signal Flicker", order = 12)]
        [Tooltip("Brightness instability.")]
        public ClampedFloatParameter signalFlicker = new ClampedFloatParameter(0.05f,0f,1f);
        [UnityEngine.Rendering.DisplayInfo(name = "Speed", order = 1)]
        [Tooltip("Overall animation speed; zero freezes animation.")]
        public ClampedFloatParameter speed = new ClampedFloatParameter(1f,0f,4f);
        public bool IsActive() => active && intensity.value > .0001f;
        public bool IsTileCompatible() => false;
    }
}
