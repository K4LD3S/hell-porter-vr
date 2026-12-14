Shader "PSX Framework/Lighting/Light Beam"
{
 Properties
 {
  [Space(9)] [Header(Appearance)] [Space(4)] [HDR] _BaseColor("Light Color", Color) = (1,.76,.42,1)
  _Intensity("Brightness", Range(0,8)) = 1
  _Opacity("Opacity", Range(0,1)) = .18
  [Space(9)] [Header(Beam Shape)] [Space(4)] _StartFade("Start Fade", Range(.001,.5)) = .035
  _EndFade("End Fade", Range(.001,1)) = .55
  _EdgeSoftness("Side Edge Fade", Range(0,6)) = 1.5
  _Bands("Length Steps (0 = smooth)", Range(0,64)) = 0
  [HideInInspector] _PSXLightMultiplier("Animation Multiplier", Float) = 1
 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+10" }
  Pass
  {
   Name "LightBeam" Tags { "LightMode"="UniversalForwardOnly" }
   Blend SrcAlpha One
   Cull Off ZWrite Off ZTest LEqual ColorMask RGB
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
    float4 _BaseColor; float _Intensity,_Opacity,_StartFade,_EndFade,_EdgeSoftness,_Bands,_PSXLightMultiplier;
   CBUFFER_END
   struct Attributes { float4 positionOS:POSITION; float3 normalOS:NORMAL; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
   struct Varyings { float4 positionCS:SV_POSITION; float3 world:TEXCOORD0; float3 normal:TEXCOORD1; float2 uv:TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
   Varyings Vert(Attributes a) {
    Varyings o=(Varyings)0; UNITY_SETUP_INSTANCE_ID(a); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.world=TransformObjectToWorld(a.positionOS.xyz); o.positionCS=TransformWorldToHClip(o.world); o.normal=TransformObjectToWorldNormal(a.normalOS); o.uv=a.uv; return o;
   }
   half4 Frag(Varyings i):SV_Target {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float t=saturate(i.uv.y);
    float axial=smoothstep(0,max(.001,_StartFade),t)*(1-smoothstep(1-max(.001,_EndFade),1,t));
    if(_Bands>=1) { float n=max(1,round(_Bands)); axial=floor(saturate(axial)*n+.5)/n; }
    float facing=abs(dot(normalize(i.normal),GetWorldSpaceNormalizeViewDir(i.world)));
    float side=pow(max(.0001,facing),max(0,_EdgeSoftness));
    return half4(_BaseColor.rgb*_Intensity,saturate(_BaseColor.a*_Opacity*axial*side*_PSXLightMultiplier));
   }
   ENDHLSL
  }
 }
 CustomEditor "EB.PSXFramework.Editor.PSXMaterialInspector"
 CustomEditorForRenderPipeline "EB.PSXFramework.Editor.PSXMaterialInspector" "UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset"
 FallBack Off
}
