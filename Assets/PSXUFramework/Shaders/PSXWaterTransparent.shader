Shader "PSX Framework/Water/Transparent"
{
 Properties
 {
  [Space(9)] [Header(Environment Lighting)] [Space(4)] _EnvironmentLightInfluence("Environment Light Influence", Range(0,1)) = 1
  [Space(9)] [Header(Water Colors)] [Space(4)] [MainColor] _BaseColor("Shallow Tint (A = Alpha)", Color) = (.18,.65,.68,.75)
  _DepthColorStrength("Depth Color Strength", Range(0,1)) = .8
  _DeepColor("Deep Water Color", Color) = (.055,.29,.40,1)
  _DepthRange("Depth Range", Range(.05,30)) = 2.5
  [Space(9)] [Header(Procedural Ripples)] [Space(4)] _PatternStrength("Ripple Intensity", Range(0,1)) = .65
  _PatternScale("Ripple Scale", Range(.1,12)) = 1.2
  _PatternSpeed("Ripple Speed", Range(0,2)) = .18
  _PatternPixelSize("World Pixel Size", Range(0,.25)) = .035
  [Space(9)] [Header(Rain Ripples)] [Space(4)] _RainInfluence("Global Rain Influence", Range(0,1)) = 1
  _RainLocal("Local Rain Preview", Range(0,1)) = 0
  _RainStrength("Rain Ripple Intensity", Range(0,1)) = .65
  _RainColor("Rain Ripple Color", Color) = (.8,.95,1,1)
  _RainSpacing("Rain Spacing (world units)", Range(.15,2)) = .48
  _RainSpeed("Rain Ripple Speed", Range(.1,4)) = 1.3
  _RainWidth("Ring Width (world units)", Range(.005,.08)) = .025
  [Space(9)] [Header(Optional Texture)] [Space(4)] _TextureStrength("Texture Influence", Range(0,1)) = .65
  [MainTexture] _BaseMap("Water Texture", 2D) = "white" {}
  [Enum(Multiply,0,Color Blend,1)] _TextureMode("Texture Color Mode", Float) = 0
  _Flow("Texture Flow XY", Vector) = (.025,.012,0,0)
  [Space(9)] [Header(Waves)] [Space(4)] _WaveHeight("Wave Height", Range(0,1)) = .055
  _WaveSpeed("Wave Speed", Range(0,8)) = .45
  _WaveFrequency("Wave Frequency", Range(.01,8)) = 1.5
  [Space(9)] [Header(Foam Color)] [Space(4)] _FoamColor("Foam Color", Color) = (.8,.94,.92,1)
  [Space(9)] [Header(Crest Foam)] [Space(4)] _FoamStrength("Crest Intensity", Range(0,1)) = .16
  _FoamThreshold("Crest Threshold", Range(0,1)) = .82
  [Space(9)] [Header(Contact Foam)] [Space(4)] _ContactStrength("Contact Intensity", Range(0,1)) = .9
  _ContactWidth("Contact Width", Range(.01,2)) = .22
  _ContactSoftness("Contact Softness", Range(.01,1)) = .35
  _ContactBreakup("Contact Breakup", Range(0,1)) = .3
  [Space(9)] [Header(Foam Pattern)] [Space(4)] _FoamScale("Foam Texture Scale", Range(.1,20)) = 2
  [NoScaleOffset] _FoamMap("Foam Texture (R)", 2D) = "white" {}
  _FoamSpeed("Foam Drift Speed", Range(0,2)) = .08
  [Space(9)] [Header(Transparency)] [Space(4)] _Opacity("Surface Opacity", Range(0,1)) = .55
  [Space(9)] [Header(Depth Absorption)] [Space(4)] _DepthOpacity("Absorption Strength", Range(0,1)) = 1
  _AbsorptionDensity("Absorption Density", Range(0,4)) = 1.25
  _AbsorptionColor("Underwater Haze Color", Color) = (.035,.22,.28,1)
  [Space(9)] [Header(Planar Reflections)] [Space(4)] [Toggle] _EnableReflections("Enable Reflections", Float) = 0
  _ReflectionStrength("Reflection Strength", Range(0,1)) = .55
  _ReflectionDistortion("Reflection Distortion", Range(0,.05)) = .008
  _ReflectionFresnel("Fresnel Power", Range(.1,8)) = 2
  [HideInInspector] _PSXWaterReflectionTex("Planar Reflection Texture", 2D) = "black" {}
  [Space(9)] [Header(Lighting)] [Space(4)] [Toggle] _HardShadows("Binary Black Shadows", Float) = 0
  _HardShadowThreshold("Shadow Threshold", Range(0.05,0.95)) = 0.5
  [Space(9)] [Header(Lighting)] [Space(4)] [Enum(Unlit,0,Vertex Lit,1,Pixel Lit,2,Flat Lit,3)] _Lighting("Lighting Mode", Float) = 1
  _Ambient("Minimum Ambient", Range(0,1)) = .3
  [Space(9)] [Header(Retro Geometry)] [Space(4)] _Snap("Vertex Snapping", Range(0,1)) = .35
  _Grid("Virtual Resolution", Range(32,1080)) = 240
  _Affine("Affine Distortion", Range(0,1)) = .2
  [Toggle] _Point("Point Sampling", Float) = 1
  [Space(9)] [Header(Rendering)] [Space(4)] [Toggle] _Clip("Alpha Clipping", Float) = 0
  _Cutoff("Alpha Cutoff", Range(0,1)) = .5
  [Enum(UnityEngine.Rendering.CullMode)] _Cull("Face Culling", Float) = 2
  [Space(9)] [Header(Diagnostics)] [Space(4)] [Enum(Normal,0,Depth,1,Contact,2,Capture,3,Absorption,4)] _WaterDebug("Water Preview", Float) = 0
 }
 SubShader
 {
  // Water needs the depth of previously rendered opaque geometry, not its own.
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
  Cull [_Cull]
  Pass
  {
   Name "Forward" Tags { "LightMode"="UniversalForwardOnly" }
   ZTest LEqual
   ZWrite Off
   Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_fog
   #pragma multi_compile_instancing
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #pragma multi_compile_fragment _ _SHADOWS_SOFT
   #include "PSXWaterCommon.hlsl"
   ENDHLSL
  }
  Pass
  {
   Name "WaterFogDepth" Tags { "LightMode"="PSXWaterFogDepth" }
   ZTest LEqual
   ZWrite Off
   Blend Off
   ColorMask R
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex Vert
   #pragma fragment WaterFogDepthFragment
   #pragma multi_compile_instancing
   #include "PSXWaterCommon.hlsl"
   ENDHLSL
  }
 }
 CustomEditor "EB.PSXFramework.Editor.PSXMaterialInspector"
 CustomEditorForRenderPipeline "EB.PSXFramework.Editor.PSXMaterialInspector" "UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset"
 FallBack Off
}
