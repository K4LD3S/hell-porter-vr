Shader "PSX Framework/Materials/Layered Surface"
{
 Properties
 {
  [Space(9)] [Header(Environment Lighting)] [Space(4)] _EnvironmentLightInfluence("Environment Light Influence", Range(0,1)) = 1
  [Space(9)] [Header(Appearance)] [Space(4)] [MainTexture] _BaseMap("Base Texture", 2D) = "white" {}
  [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
  [Space(9)] [Header(Overlay One)] [Space(4)] _Layer1Amount("Overlay 1 Strength", Range(0,1)) = 0
  _Layer1Map("Overlay 1 Texture", 2D) = "white" {}
  _Layer1Color("Overlay 1 Tint", Color) = (.45,.35,.22,1)
  [Enum(Multiply,0,Color Blend,1,Add,2)] _Layer1Mode("Overlay 1 Blend", Float) = 1
  [Space(9)] [Header(Overlay Two)] [Space(4)] _Layer2Amount("Overlay 2 Strength", Range(0,1)) = 0
  _Layer2Map("Overlay 2 Texture", 2D) = "white" {}
  _Layer2Color("Overlay 2 Tint", Color) = (.25,.4,.15,1)
  [Enum(Multiply,0,Color Blend,1,Add,2)] _Layer2Mode("Overlay 2 Blend", Float) = 1
  [Space(9)] [Header(Overlay Masks)] [Space(4)] _LayerMask("Mask (R = 1, G = 2)", 2D) = "white" {}
  [Toggle] _LayerUseAlpha("Use Overlay Texture Alpha", Float) = 1
  [Enum(Mesh UV,0,World XZ,1,World XY,2,World ZY,3)] _LayerUVMode("Overlay Mapping", Float) = 0
  [Space(9)] [Header(Wet Surface)] [Space(4)] _Wetness("Local Wetness", Range(0,1)) = 0
  _GlobalWetInfluence("Global Wetness Influence", Range(0,1)) = 0
  _WetMask("Wetness Mask (R)", 2D) = "white" {}
  _WetDarken("Wet Darkening", Range(0,1)) = .35
  [HDR] _WetHighlight("Wet Highlight Color", Color) = (.65,.8,1,1)
  _WetGloss("Wet Highlight Strength", Range(0,2)) = .65
  _WetSharpness("Highlight Sharpness", Range(2,64)) = 16
  _WetSteps("Highlight Steps (0 = smooth)", Range(0,16)) = 4
  [Space(9)] [Header(Lighting)] [Space(4)] [Enum(Unlit,0,Vertex Lit,1,Pixel Lit,2,Flat Lit,3)] _Lighting("Lighting Mode", Float) = 1
  _Ambient("Minimum Ambient", Range(0,1)) = 0.2
  _FakeLightInfluence("Fake Light Influence", Range(0,1)) = 0
  [Toggle] _HardShadows("Binary Black Shadows", Float) = 0
  _HardShadowThreshold("Shadow Threshold", Range(0.05,0.95)) = 0.5
  [Space(9)] [Header(Retro Geometry)] [Space(4)] _Snap("Vertex Snapping", Range(0,1)) = 1
  _Grid("Virtual Resolution", Range(32,1080)) = 240
  _Affine("Affine Distortion", Range(0,1)) = 1
  [Toggle] _Point("Point Sampling", Float) = 1
  [Space(9)] [Header(Rendering)] [Space(4)] [Toggle] _Clip("Alpha Clipping", Float) = 0
  _Cutoff("Alpha Cutoff", Range(0,1)) = 0.5
  [Enum(UnityEngine.Rendering.CullMode)] _Cull("Face Culling", Float) = 2
 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
  Cull [_Cull]
  HLSLINCLUDE
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  #include "PSXEnvironmentLighting.hlsl"
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
  #include "PSXShadowCaster.hlsl"
  #include "PSXFakeLighting.hlsl"
  #include "PSXWetSurface.hlsl"
  TEXTURE2D(_Layer1Map); SAMPLER(sampler_Layer1Map);
  TEXTURE2D(_Layer2Map); SAMPLER(sampler_Layer2Map);
  TEXTURE2D(_LayerMask); SAMPLER(sampler_LayerMask);
  TEXTURE2D(_WetMask); SAMPLER(sampler_WetMask);
  TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
  CBUFFER_START(UnityPerMaterial)
   float _EnvironmentLightInfluence;
   float4 _BaseMap_ST; float4 _BaseColor;
   float4 _WetMask_ST, _WetHighlight;
   float _Wetness, _GlobalWetInfluence, _WetDarken, _WetGloss, _WetSharpness, _WetSteps;
   float4 _Layer1Map_ST, _Layer2Map_ST, _LayerMask_ST, _Layer1Color, _Layer2Color;
   float _Layer1Amount, _Layer2Amount, _Layer1Mode, _Layer2Mode, _LayerUseAlpha, _LayerUVMode;
   float _FakeLightInfluence;
   float _HardShadows, _HardShadowThreshold;
   float _Lighting, _Ambient, _Snap, _Grid, _Affine, _Point, _Clip, _Cutoff, _Cull;
  CBUFFER_END
  struct Attributes { float4 positionOS:POSITION; float3 normalOS:NORMAL; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
  struct Varyings { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; float3 affine:TEXCOORD1; float3 world:TEXCOORD2; half3 normal:TEXCOORD3; half3 lighting:TEXCOORD4; half fog:TEXCOORD5; float2 rawUV:TEXCOORD6; float3 rawAffine:TEXCOORD7; half3 ambientLighting:TEXCOORD8; half3 directLighting:TEXCOORD9; UNITY_VERTEX_OUTPUT_STEREO };
  float4 SnapPosition(float4 clipPos)
  {
   if (clipPos.w > 0.0001) {
    float2 grid = max(float2(1,1), float2(_Grid * _ScaledScreenParams.x / max(1,_ScaledScreenParams.y), _Grid));
    float2 ndc = clipPos.xy / clipPos.w;
    clipPos.xy = lerp(ndc, round(ndc * grid * 0.5) * 2 / grid, _Snap) * clipPos.w;
   }
   return clipPos;
  }
  half3 Shade(float3 n, Light light) {
   float shadow = PSXShadowFactor(light.shadowAttenuation, _HardShadows, _HardShadowThreshold);
   half3 ambient = max(SampleSH(n), _Ambient.xxx);
   ambient *= lerp(1.0, shadow, saturate(_HardShadows));
   return ambient + light.color * saturate(dot(n,light.direction)) * light.distanceAttenuation * shadow;
  }
  Varyings Vert(Attributes a)
  {
   Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(a); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
   o.world = TransformObjectToWorld(a.positionOS.xyz); o.normal = TransformObjectToWorldNormal(a.normalOS);
   float4 clipPos = TransformWorldToHClip(o.world); o.positionCS = SnapPosition(clipPos);
   o.rawUV=a.uv; o.rawAffine=float3(a.uv*clipPos.w,clipPos.w);
   o.uv = TRANSFORM_TEX(a.uv,_BaseMap); o.affine = float3(o.uv * clipPos.w,clipPos.w);
   Light vertexLight = GetMainLight();
    o.ambientLighting = max(SampleSH(normalize(o.normal)), _Ambient.xxx);
    o.directLighting = vertexLight.color * saturate(dot(normalize(o.normal), vertexLight.direction)) * vertexLight.distanceAttenuation;
    o.lighting = o.ambientLighting + o.directLighting;
   o.fog = ComputeFogFactor(clipPos.z); return o;
  }
  half4 Albedo(Varyings i)
  {
   float w = i.affine.z; float2 uv = lerp(i.uv,i.affine.xy / (abs(w)>0.00001 ? w : 0.00001),_Affine);
   half4 c = (_Point > 0.5 ? SAMPLE_TEXTURE2D(_BaseMap,sampler_PointRepeat,uv) : SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,uv)) * _BaseColor;
   if (_Clip > 0.5) clip(c.a-_Cutoff); return c;
  }
  float2 LayerUV(Varyings i) {
   float2 uv=lerp(i.rawUV,i.rawAffine.xy/max(.00001,i.rawAffine.z),_Affine);
   if(_LayerUVMode>2.5) return i.world.zy;
   if(_LayerUVMode>1.5) return i.world.xy;
   if(_LayerUVMode>.5) return i.world.xz;
   return uv;
  }
  float3 BlendLayer(float3 baseRGB,float4 tex,float4 tint,float mask,float amount,float mode) {
   float3 layer=tex.rgb*tint.rgb;
   float a=saturate(mask*amount*tint.a*lerp(1,tex.a,saturate(_LayerUseAlpha)));
   float3 result=mode<.5?baseRGB*layer:mode<1.5?layer:baseRGB+layer;
   return lerp(baseRGB,result,a);
  }
  float3 ApplyLayers(float3 baseRGB,float2 uv) {
   if(max(_Layer1Amount,_Layer2Amount)<=.0001) return baseRGB;
   float2 mUV=TRANSFORM_TEX(uv,_LayerMask);
   float2 mask=SAMPLE_TEXTURE2D(_LayerMask,sampler_LayerMask,mUV).rg;
   UNITY_BRANCH if(_Layer1Amount>.0001) {
    float2 u=TRANSFORM_TEX(uv,_Layer1Map);
    float4 t=_Point>.5?SAMPLE_TEXTURE2D(_Layer1Map,sampler_PointRepeat,u):SAMPLE_TEXTURE2D(_Layer1Map,sampler_Layer1Map,u);
    baseRGB=BlendLayer(baseRGB,t,_Layer1Color,mask.r,_Layer1Amount,_Layer1Mode);
   }
   UNITY_BRANCH if(_Layer2Amount>.0001) {
    float2 u=TRANSFORM_TEX(uv,_Layer2Map);
    float4 t=_Point>.5?SAMPLE_TEXTURE2D(_Layer2Map,sampler_PointRepeat,u):SAMPLE_TEXTURE2D(_Layer2Map,sampler_Layer2Map,u);
    baseRGB=BlendLayer(baseRGB,t,_Layer2Color,mask.g,_Layer2Amount,_Layer2Mode);
   }
   return baseRGB;
  }

  struct PSXShadowAttributes
  {
   float4 positionOS:POSITION;
   float3 normalOS:NORMAL;
   float2 uv:TEXCOORD0;
   UNITY_VERTEX_INPUT_INSTANCE_ID
  };
  struct PSXShadowVaryings
  {
   float4 positionCS:SV_POSITION;
   float2 uv:TEXCOORD0;
   UNITY_VERTEX_INPUT_INSTANCE_ID
   UNITY_VERTEX_OUTPUT_STEREO
  };
  PSXShadowVaryings ShadowVert(PSXShadowAttributes a)
  {
   PSXShadowVaryings o=(PSXShadowVaryings)0;
   UNITY_SETUP_INSTANCE_ID(a);
   UNITY_TRANSFER_INSTANCE_ID(a,o);
   UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
   float3 positionWS=TransformObjectToWorld(a.positionOS.xyz);
   float3 normalWS=TransformObjectToWorldNormal(a.normalOS);
   o.positionCS=PSXShadowPositionHClip(positionWS,normalWS);
   o.uv=TRANSFORM_TEX(a.uv,_BaseMap);
   return o;
  }
  half4 ShadowFrag(PSXShadowVaryings i):SV_Target
  {
   UNITY_SETUP_INSTANCE_ID(i);
   UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
   if(_Clip>.5)
   {
    half alpha=(_Point>.5?SAMPLE_TEXTURE2D(_BaseMap,sampler_PointRepeat,i.uv):SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv)).a*_BaseColor.a;
    clip(alpha-_Cutoff);
   }
   return 0;
  }

  ENDHLSL
  Pass
  {
   Name "Forward" Tags { "LightMode"="UniversalForwardOnly" }
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_fog
   #pragma multi_compile_instancing
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #pragma multi_compile_fragment _ _SHADOWS_SOFT
   half4 Frag(Varyings i):SV_Target
   {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    half4 c = Albedo(i); float3 n = normalize(i.normal);
    float2 layerUV=LayerUV(i); c.rgb=ApplyLayers(c.rgb,layerUV);
    float wet=0;
    UNITY_BRANCH if(max(_Wetness,_GlobalWetInfluence*_PSXGlobalWetness)>.0001) {
     float mask=SAMPLE_TEXTURE2D(_WetMask,sampler_WetMask,TRANSFORM_TEX(layerUV,_WetMask)).r;
     wet=PSXWetAmount(_Wetness,_GlobalWetInfluence,mask);
     c.rgb*=1-wet*_WetDarken;
    }
    if (_Lighting > 2.5) { float3 face = normalize(cross(ddy(i.world),ddx(i.world))); n = dot(face,n)<0 ? -face : face; }
    float4 shadowCoord = TransformWorldToShadowCoord(i.world);
    #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
    shadowCoord = ComputeScreenPos(TransformWorldToHClip(i.world));
    #endif
    Light l = GetMainLight(shadowCoord);
    if (_Lighting > 0.5) {
     float vertexShadow = PSXShadowFactor(l.shadowAttenuation, _HardShadows, _HardShadowThreshold);
     float3 fakeLights = PSXEvaluateFakeLights(i.world,n,_FakeLightInfluence);
     if (_Lighting < 1.5) {
      float ambientShadow = lerp(1.0, vertexShadow, saturate(_HardShadows));
      c.rgb *= i.ambientLighting * ambientShadow + i.directLighting * vertexShadow + fakeLights;
     }
     else c.rgb *= Shade(n,l) + fakeLights;
    }
    if(_Lighting>.5) c.rgb+=PSXWetHighlight(i.world,n,l,wet,_WetHighlight.rgb,_WetGloss,_WetSharpness,_WetSteps);
    c.rgb = MixFog(PSXEnvironmentColor(c.rgb,step(.5,_Lighting),_EnvironmentLightInfluence),i.fog); return half4(c.rgb,1);
   }
   ENDHLSL
  }
  Pass
  {
   Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R ZWrite On
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex Vert
   #pragma fragment Depth
   #pragma multi_compile_instancing
   float4 Depth(Varyings i):SV_Target { UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); Albedo(i); return i.positionCS.z; }
   ENDHLSL
  }
 Pass
 {
  Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" }
  ZWrite On ZTest LEqual ColorMask 0
  HLSLPROGRAM
  #pragma target 3.5
  #pragma vertex ShadowVert
  #pragma fragment ShadowFrag
  #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
  #pragma multi_compile_instancing
  ENDHLSL
 }
 }
 CustomEditor "EB.PSXFramework.Editor.PSXMaterialInspector"
 CustomEditorForRenderPipeline "EB.PSXFramework.Editor.PSXMaterialInspector" "UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset"
 FallBack Off
}
