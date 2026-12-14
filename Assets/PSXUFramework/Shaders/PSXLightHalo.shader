Shader "PSX Framework/Lighting/Light Halo"
{
 Properties
 {
  [Space(9)] [Header(Appearance)] [Space(4)] [HDR] _BaseColor("Light Color", Color) = (1,.76,.42,1)
  _Opacity("Opacity", Range(0,1)) = .6
  _Intensity("Brightness", Range(0,8)) = 1
  [Space(9)] [Header(Shape)] [Space(4)] _Softness("Edge Softness", Range(.001,1)) = .65
  _PixelGrid("Shape Pixel Grid (0 = smooth)", Range(0,64)) = 0
  [MainTexture] _BaseMap("Optional Mask (R x A)", 2D) = "white" {}
  [HideInInspector] _PSXLightMultiplier("Animation Multiplier", Float) = 1
  [HideInInspector] _PSXProjectionFade("Projection Fade", Float) = 1
 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+20" "DisableBatching"="True" }
  Pass
  {
   Name "PSXLightHalo" Tags { "LightMode"="UniversalForwardOnly" }
   Blend SrcAlpha One
   Cull Off ZWrite Off ZTest LEqual ColorMask RGB
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
   CBUFFER_START(UnityPerMaterial)
    float4 _BaseColor,_BaseMap_ST; float _Opacity,_Softness,_PixelGrid,_PSXLightMultiplier,_PSXProjectionFade; float _Intensity;
   CBUFFER_END
   struct Attributes { float4 positionOS:POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
   struct Varyings { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
   Varyings Vert(Attributes a) {
    Varyings o=(Varyings)0; UNITY_SETUP_INSTANCE_ID(a); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    float3 centerVS=TransformWorldToView(TransformObjectToWorld(float3(0,0,0)));
    float2 size=float2(length(mul((float3x3)UNITY_MATRIX_M,float3(1,0,0))),length(mul((float3x3)UNITY_MATRIX_M,float3(0,1,0))));
    centerVS.xy+=a.positionOS.xy*size;
    o.positionCS=mul(UNITY_MATRIX_P,float4(centerVS,1)); o.uv=a.uv; return o;
   }
   half4 Frag(Varyings i):SV_Target {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float2 uv=i.uv;
    if(_PixelGrid>=1) { float n=max(1,round(_PixelGrid)); uv=(min(floor(saturate(uv)*n),n-1)+.5)/n; }
    float r=length(uv*2-1);
    float mask=1-smoothstep(1-max(.001,_Softness),1,r);
    half4 tex=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,TRANSFORM_TEX(uv,_BaseMap));
    float a=saturate(mask*tex.r*tex.a*_BaseColor.a*_Opacity*_PSXLightMultiplier*_PSXProjectionFade);
    return half4(_BaseColor.rgb*_Intensity,a);
   }
   ENDHLSL
  }
 }
 CustomEditor "EB.PSXFramework.Editor.PSXMaterialInspector"
 CustomEditorForRenderPipeline "EB.PSXFramework.Editor.PSXMaterialInspector" "UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset"
 FallBack Off
}
