using UnityEngine.Scripting.APIUpdating;
using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace EB.PSXFramework {
 [MovedFrom("PSXFramework")]
 public enum PSXRGBMode { ClassicRGB, RedCyan, MagentaGreen }
 [MovedFrom("PSXFramework")]
 [Serializable] public sealed class PSXRGBModeParameter : VolumeParameter<PSXRGBMode> { public PSXRGBModeParameter(PSXRGBMode value, bool overrideState = false) : base(value, overrideState) {} }
 [Serializable, VolumeComponentMenu("PSX Ultimate Framework/03 - Post Processing/RGB Split")]
 [UnityEngine.Rendering.DisplayInfo(name = "PSX RGB Split")]
 [SupportedOnRenderPipeline(typeof(UniversalRenderPipelineAsset))]
 [MovedFrom("PSXFramework")]
 public sealed class PSXRGBSplitVolume : VolumeComponent, IPostProcessComponent {
  [Space(9), Header("Blend"), Space(4)]
  [UnityEngine.Rendering.DisplayInfo(name = "Intensity", order = 0)]
  [Tooltip("Blend with the separated channels.")]
  public ClampedFloatParameter intensity = new ClampedFloatParameter(0f,0f,1f);
  [Space(9), Header("Channel Separation"), Space(4)]
  [UnityEngine.Rendering.DisplayInfo(name = "Mode", order = 1)]
  [Tooltip("Classic RGB, Red Cyan or Magenta Green.")]
  public PSXRGBModeParameter mode = new PSXRGBModeParameter(PSXRGBMode.ClassicRGB);
  [UnityEngine.Rendering.DisplayInfo(name = "Offset", order = 2)]
  [Tooltip("Channel displacement in render pixels.")]
  public ClampedFloatParameter offset = new ClampedFloatParameter(3f,0f,32f);
  [UnityEngine.Rendering.DisplayInfo(name = "Angle", order = 3)]
  [Tooltip("Direction in degrees.")]
  public ClampedFloatParameter angle = new ClampedFloatParameter(0f,0f,360f);
  public bool IsActive() => active && intensity.value > .0001f;
  public bool IsTileCompatible() => false;
 }
}
