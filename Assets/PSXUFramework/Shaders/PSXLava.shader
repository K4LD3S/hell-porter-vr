Shader "PSX Framework/Liquids/Lava"
{
 Properties
 {
  [Space(9)] [Header(Colors)] [Space(4)] [HDR] _HotColor("Hot Lava Color", Color)=(1.8,.32,.025,1)
  _CrustColor("Dark Crust Color", Color)=(.12,.035,.02,1)
  _Glow("Glow Multiplier", Range(0,4))=1.5
  [Space(9)] [Header(Flow Pattern)] [Space(4)] _Flow("Flow XZ", Vector)=(.12,.05,0,0)
  _PatternScale("Pattern Scale", Range(.1,10))=1.8
  _Crust("Crust Coverage", Range(0,1))=.58
  _CrustSoftness("Crust Softness", Range(.01,.5))=.12
  _PixelSize("World Pixel Size", Range(0,.4))=.055
  [Space(9)] [Header(Waves)] [Space(4)] _WaveHeight("Wave Height", Range(0,1))=.025
  _WaveSpeed("Wave Speed", Range(0,8))=.25
  _WaveFrequency("Wave Frequency", Range(.01,8))=1.2
  [Space(9)] [Header(Rendering)] [Space(4)] [Enum(UnityEngine.Rendering.CullMode)] _Cull("Face Culling", Float)=2
 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
  Cull [_Cull] ZWrite On ZTest LEqual
  HLSLINCLUDE
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  #include "PSXShadowCaster.hlsl"
  CBUFFER_START(UnityPerMaterial)
   float4 _HotColor,_CrustColor,_Flow;
   float _Glow,_PatternScale,_Crust,_CrustSoftness,_PixelSize,_WaveHeight,_WaveSpeed,_WaveFrequency,_Cull;
  CBUFFER_END
  struct Attributes {float4 positionOS:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID};
  struct Varyings {float4 positionCS:SV_POSITION;float3 world:TEXCOORD0;half fog:TEXCOORD1;UNITY_VERTEX_OUTPUT_STEREO};
  Varyings Vert(Attributes a) {
   Varyings o=(Varyings)0; UNITY_SETUP_INSTANCE_ID(a); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
   o.world=TransformObjectToWorld(a.positionOS.xyz);
   float phase=_Time.y*_WaveSpeed;
   o.world.y+=_WaveHeight*.5*(sin(o.world.x*_WaveFrequency+phase)+cos(o.world.z*_WaveFrequency*.8-phase));
   o.positionCS=TransformWorldToHClip(o.world);o.fog=ComputeFogFactor(o.positionCS.z);return o;
  }
  half4 Frag(Varyings i):SV_Target {
   UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
   float2 p=i.world.xz;
   if(_PixelSize>.0001) {float footprint=max(length(ddx(p)),length(ddy(p)));p=lerp(p,(floor(p/_PixelSize)+.5)*_PixelSize,1-smoothstep(_PixelSize*.5,_PixelSize*2,footprint));}
   p=(p-_Flow.xy*_Time.y)*_PatternScale;
   float a=sin(p.x*2.4+sin(p.y*1.7)*1.5),b=cos(p.y*2.8+cos(p.x*2.1)*1.2);
   float ridge=abs(a*.55+b*.45+sin(dot(p,float2(1.5,-2.0)))*.22);
   float hot=1-smoothstep(max(0,1-_Crust-_CrustSoftness),max(.001,1-_Crust+_CrustSoftness),ridge);
   half3 c=lerp(_CrustColor.rgb,_HotColor.rgb*_Glow,hot);return half4(MixFog(c,i.fog),1);
  }
  half4 DepthFrag(Varyings i):SV_Target {return 0;}

  struct LavaShadowAttributes
  {
   float4 positionOS:POSITION;
   float3 normalOS:NORMAL;
   UNITY_VERTEX_INPUT_INSTANCE_ID
  };
  struct LavaShadowVaryings
  {
   float4 positionCS:SV_POSITION;
   UNITY_VERTEX_INPUT_INSTANCE_ID
   UNITY_VERTEX_OUTPUT_STEREO
  };
  LavaShadowVaryings LavaShadowVert(LavaShadowAttributes a)
  {
   LavaShadowVaryings o=(LavaShadowVaryings)0;
   UNITY_SETUP_INSTANCE_ID(a);
   UNITY_TRANSFER_INSTANCE_ID(a,o);
   UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
   float3 world=TransformObjectToWorld(a.positionOS.xyz);
   float phase=_Time.y*_WaveSpeed;
   world.y+=_WaveHeight*.5*(sin(world.x*_WaveFrequency+phase)+cos(world.z*_WaveFrequency*.8-phase));
   float3 normalWS=TransformObjectToWorldNormal(a.normalOS);
   o.positionCS=PSXShadowPositionHClip(world,normalWS);
   return o;
  }
  half4 LavaShadowFrag(LavaShadowVaryings i):SV_Target
  {
   UNITY_SETUP_INSTANCE_ID(i);
   UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
   return 0;
  }

  ENDHLSL
  Pass
  {
   Name "Forward" Tags { "LightMode"="UniversalForwardOnly" }
   HLSLPROGRAM
   #pragma target 3.0
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_fog
   #pragma multi_compile_instancing
   ENDHLSL
  }
  Pass
  {
   Name "DepthOnly" Tags { "LightMode"="DepthOnly" }
   ColorMask 0
   HLSLPROGRAM
   #pragma target 3.0
   #pragma vertex Vert
   #pragma fragment DepthFrag
   #pragma multi_compile_instancing
   ENDHLSL
  }
 Pass
 {
  Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" }
  ZWrite On ZTest LEqual ColorMask 0
  HLSLPROGRAM
  #pragma target 3.0
  #pragma vertex LavaShadowVert
  #pragma fragment LavaShadowFrag
  #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
  #pragma multi_compile_instancing
  ENDHLSL
 }
 }
 FallBack Off
}
