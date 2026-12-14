Shader "PSX Framework/Materials/Retro Glass"
{
 Properties
 {
  [Space(9)] [Header(Environment Lighting)] [Space(4)] _EnvironmentLightInfluence("Environment Light Influence", Range(0,1)) = 1
  [Space(9)] [Header(Glass Appearance)] [Space(4)] [MainColor] _BaseColor("Glass Tint", Color) = (.65,.85,.88,1)
  _Opacity("Face Opacity", Range(0,1)) = .16
  [MainTexture] _BaseMap("Optional Glass Texture (RGBA)", 2D) = "white" {}
  _TextureStrength("Texture Influence", Range(0,1)) = 0
  [Space(9)] [Header(Edge Reflection)] [Space(4)] [HDR] _RimColor("Edge Color", Color) = (.75,.9,1,1)
  _RimStrength("Edge Opacity", Range(0,1)) = .45
  _RimPower("Edge Sharpness", Range(.5,12)) = 3
  _RimSteps("Edge Steps (0 = smooth)", Range(0,16)) = 4
  [Space(9)] [Header(Dirt and Frost)] [Space(4)] _GlassDirt("Dirt Strength", Range(0,1)) = .18
  _GlassDirtMap("Dirt Mask (R)", 2D) = "white" {}
  _GlassDirtColor("Dirt Color", Color) = (.42,.48,.42,1)
  _GlassFrost("Procedural Frost", Range(0,1)) = .08
  _GlassGrain("Frost Cell Size (UV)", Range(.002,.2)) = .018
  [Space(9)] [Header(Retro Geometry)] [Space(4)] _Snap("Vertex Snapping", Range(0,1)) = 0
  _Grid("Virtual Resolution", Range(32,1080)) = 240
  _Affine("Affine Distortion", Range(0,1)) = .25
  [Toggle] _Point("Point Sampling", Float) = 1
  [Space(9)] [Header(Rendering)] [Space(4)] [Enum(UnityEngine.Rendering.CullMode)] _Cull("Face Culling", Float) = 0
 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
  Pass
  {
   Name "Forward" Tags { "LightMode"="UniversalForwardOnly" }
   Blend SrcAlpha OneMinusSrcAlpha
   Cull [_Cull] ZWrite Off ZTest LEqual
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_fog
   #pragma multi_compile_instancing
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  #include "PSXEnvironmentLighting.hlsl"
   TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
   TEXTURE2D(_GlassDirtMap); SAMPLER(sampler_GlassDirtMap);
   CBUFFER_START(UnityPerMaterial)
   float _EnvironmentLightInfluence;
    float4 _BaseMap_ST,_BaseColor,_RimColor,_GlassDirtMap_ST,_GlassDirtColor;
    float _Opacity,_TextureStrength,_RimStrength,_RimPower,_RimSteps,_GlassDirt,_GlassFrost,_GlassGrain,_Snap,_Grid,_Affine,_Point,_Cull;
   CBUFFER_END
   struct Attributes { float4 positionOS:POSITION; float3 normalOS:NORMAL; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
   struct Varyings { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; float3 affine:TEXCOORD1; float3 world:TEXCOORD2; float3 normal:TEXCOORD3; half fog:TEXCOORD4; UNITY_VERTEX_OUTPUT_STEREO };
   Varyings Vert(Attributes a) {
    Varyings o=(Varyings)0; UNITY_SETUP_INSTANCE_ID(a); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.world=TransformObjectToWorld(a.positionOS.xyz); o.normal=TransformObjectToWorldNormal(a.normalOS);
    float4 cp=TransformWorldToHClip(o.world); o.positionCS=cp;
    if(cp.w>.0001) { float2 grid=max(1,float2(_Grid*_ScaledScreenParams.x/max(1,_ScaledScreenParams.y),_Grid)); float2 ndc=cp.xy/cp.w; o.positionCS.xy=lerp(ndc,round(ndc*grid*.5)*2/grid,_Snap)*cp.w; }
    o.uv=a.uv; o.affine=float3(a.uv*cp.w,cp.w); o.fog=ComputeFogFactor(cp.z); return o;
   }
   float Hash(float2 p) { return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453); }
   half4 Frag(Varyings i):SV_Target {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float2 uv=lerp(i.uv,i.affine.xy/max(.00001,i.affine.z),_Affine);
    float3 v=GetWorldSpaceNormalizeViewDir(i.world);
    float rim=pow(1-saturate(abs(dot(normalize(i.normal),v))),max(.5,_RimPower));
    if(_RimSteps>=1) { float steps=max(1,round(_RimSteps)); rim=round(rim*steps)/steps; }
    float4 tex=1;
    UNITY_BRANCH if(_TextureStrength>.0001) { float2 u=TRANSFORM_TEX(uv,_BaseMap); tex=_Point>.5?SAMPLE_TEXTURE2D(_BaseMap,sampler_PointRepeat,u):SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,u); }
    float dirt=0;
    UNITY_BRANCH if(_GlassDirt>.0001) { float2 u=TRANSFORM_TEX(uv,_GlassDirtMap); dirt=(_Point>.5?SAMPLE_TEXTURE2D(_GlassDirtMap,sampler_PointRepeat,u):SAMPLE_TEXTURE2D(_GlassDirtMap,sampler_GlassDirtMap,u)).r*_GlassDirt; }
    float cell=max(.002,_GlassGrain);
    float detail=1-smoothstep(cell*.5,cell*2,max(length(ddx(uv)),length(ddy(uv))));
    float frost=lerp(.5,Hash(floor(uv/cell)),detail)*_GlassFrost;
    float3 col=lerp(_BaseColor.rgb*lerp(1,tex.rgb,_TextureStrength),_GlassDirtColor.rgb,dirt);
    col=lerp(col,_RimColor.rgb,saturate(rim*_RimStrength+frost*.3));
    float a=saturate(1-(1-_Opacity*lerp(1,tex.a,_TextureStrength))*(1-rim*_RimStrength)*(1-dirt)*(1-frost));
    return half4(MixFog(PSXEnvironmentColor(col,0,_EnvironmentLightInfluence),i.fog),a*_BaseColor.a);
   }
   ENDHLSL
  }
 }
 CustomEditor "EB.PSXFramework.Editor.PSXMaterialInspector"
 CustomEditorForRenderPipeline "EB.PSXFramework.Editor.PSXMaterialInspector" "UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset"
 FallBack Off
}
