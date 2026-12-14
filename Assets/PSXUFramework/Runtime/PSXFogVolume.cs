using UnityEngine.Scripting.APIUpdating;
using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace EB.PSXFramework
{
    [Serializable, VolumeComponentMenu("PSX Ultimate Framework/02 - Environment/Distance Fog")]
    [UnityEngine.Rendering.DisplayInfo(name = "PSX Distance Fog")]
    [SupportedOnRenderPipeline(typeof(UniversalRenderPipelineAsset))]
    [MovedFrom("PSXFramework")]
    public sealed class PSXFogVolume : VolumeComponent, IPostProcessComponent
    {
        [Space(9), Header("Distance"), Space(4)]
        [UnityEngine.Rendering.DisplayInfo(name = "Intensity", order = 0)]
        [Tooltip("Master fog blend; zero disables normal fog.")]
        public ClampedFloatParameter intensity = new ClampedFloatParameter(0,0,1);
        [UnityEngine.Rendering.DisplayInfo(name = "Fog Color", order = 1)]
        [Tooltip("Color of distant geometry and optional sky.")]
        public ColorParameter fogColor = new ColorParameter(new Color(.55f,.57f,.55f,1));
        [UnityEngine.Rendering.DisplayInfo(name = "Start Distance", order = 2)]
        [Tooltip("World units from camera where fog begins.")]
        public MinFloatParameter startDistance = new MinFloatParameter(3,0);
        [UnityEngine.Rendering.DisplayInfo(name = "End Distance", order = 3)]
        [Tooltip("World units where distance fog reaches maximum.")]
        public MinFloatParameter endDistance = new MinFloatParameter(30,0);
        [Space(9), Header("Height"), Space(4)]
        [UnityEngine.Rendering.DisplayInfo(name = "Height Influence", order = 4)]
        [Tooltip("Zero disables height modulation.")]
        public ClampedFloatParameter heightInfluence = new ClampedFloatParameter(0,0,1);
        [UnityEngine.Rendering.DisplayInfo(name = "Fog Height", order = 5)]
        [Tooltip("World Y reference height.")]
        public FloatParameter fogHeight = new FloatParameter(3);
        [UnityEngine.Rendering.DisplayInfo(name = "Height Falloff", order = 6)]
        [Tooltip("Vertical transition in world units.")]
        public MinFloatParameter heightFalloff = new MinFloatParameter(4,.01f);
        [UnityEngine.Rendering.DisplayInfo(name = "Dither", order = 8)]
        [Tooltip("Noise added to fog transition.")]
        public ClampedFloatParameter dither = new ClampedFloatParameter(0,0,1);
        [Space(9), Header("Sky and Finish"), Space(4)]
        [UnityEngine.Rendering.DisplayInfo(name = "Sky Fog", order = 7)]
        [Tooltip("Fog on background only.")]
        public ClampedFloatParameter skyFog = new ClampedFloatParameter(1,0,1);
        [Tooltip("Preserve full distant fog when Sky Fog is one, despite height and noise. Zero restores the original modulation.")]
        [UnityEngine.Rendering.DisplayInfo(name = "Horizon Match", order = 21)]
        public ClampedFloatParameter horizonMatch = new ClampedFloatParameter(1,0,1);
        [Space(9), Header("Diagnostics"), Space(4)]
        [UnityEngine.Rendering.DisplayInfo(name = "Depth Preview", order = 9)]
        [Tooltip("Grayscale depth; turn off for normal rendering.")]
        public BoolParameter depthPreview = new BoolParameter(false);
        [Space(9), Header("Advanced Distribution"), Space(4)]
        [UnityEngine.Rendering.DisplayInfo(name = "Exponential Blend", order = 10)]
        [Tooltip("Zero preserves the original linear ramp. One uses a normalized exponential ramp between Start and End.")]
        public ClampedFloatParameter exponentialBlend = new ClampedFloatParameter(0,0,1);
        [UnityEngine.Rendering.DisplayInfo(name = "Exponential Density", order = 11)]
        [Tooltip("Shape of the normalized exponential distance fog curve.")]
        public ClampedFloatParameter exponentialDensity = new ClampedFloatParameter(3,.01f,12);
        [Space(9), Header("Ground Fog"), Space(4)]
        [UnityEngine.Rendering.DisplayInfo(name = "Ground Fog Density", order = 12)]
        [Tooltip("Optical density per world unit inside the low-lying layer; zero disables it.")]
        public ClampedFloatParameter groundDensity = new ClampedFloatParameter(0,0,4);
        [UnityEngine.Rendering.DisplayInfo(name = "Ground Fog Top", order = 13)]
        [Tooltip("World Y coordinate of the top of the ground fog layer.")]
        public FloatParameter groundTop = new FloatParameter(1.5f);
        [UnityEngine.Rendering.DisplayInfo(name = "Ground Fog Thickness", order = 14)]
        [Tooltip("World-space thickness of the ground fog transition.")]
        public MinFloatParameter groundThickness = new MinFloatParameter(2,.01f);
        [UnityEngine.Rendering.DisplayInfo(name = "Ground Fog Color", order = 15)]
        [Tooltip("Tint of the ground fog layer.")]
        public ColorParameter groundColor = new ColorParameter(new Color(.55f,.6f,.57f,1));
        [Space(9), Header("Animated Noise and Local Zones"), Space(4)]
        [UnityEngine.Rendering.DisplayInfo(name = "Noise Strength", order = 16)]
        [Tooltip("Amount of animated fog noise modulation.")]
        public ClampedFloatParameter noiseStrength = new ClampedFloatParameter(0,0,1);
        [UnityEngine.Rendering.DisplayInfo(name = "Noise Scale", order = 17)]
        [Tooltip("Spatial frequency of the animated fog noise.")]
        public MinFloatParameter noiseScale = new MinFloatParameter(.35f,.001f);
        [UnityEngine.Rendering.DisplayInfo(name = "Noise Speed", order = 18)]
        [Tooltip("Animation speed of fog noise.")]
        public FloatParameter noiseSpeed = new FloatParameter(.2f);
        [UnityEngine.Rendering.DisplayInfo(name = "Local Fog Influence", order = 19)]
        [Tooltip("Local zones render even when distance fog intensity is zero. Override to zero to hide them for this camera.")]
        public ClampedFloatParameter localInfluence = new ClampedFloatParameter(1,0,1);
        [UnityEngine.Rendering.DisplayInfo(name = "Advanced Max Distance", order = 20)]
        [Tooltip("Maximum ray length for ground and local fog, including sky pixels.")]
        public MinFloatParameter advancedDistance = new MinFloatParameter(80,1);
        public bool IsActive() => active && (intensity.value > .0001f || depthPreview.value);
        public bool IsTileCompatible() => false;
    }
}
