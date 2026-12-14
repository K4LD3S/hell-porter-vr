Shader "PSX Framework/Environment/Atmospheric Particles"
{
 Properties
 {
  [Space(9)] [Header(Environment Lighting)] [Space(4)] _EnvironmentLightInfluence("Environment Light Influence", Range(0,1)) = 1
  [Space(8)] [Header(Appearance)] [Space(4)] [MainColor] _BaseColor("Material Tint", Color) = (1,1,1,1)
  [MainTexture] _BaseMap("Optional Particle Texture", 2D) = "white" {}
  [Enum(Square,0,Flake,1,Soft,2,Leaf,3,Texture Only,4)] _Shape("Particle Shape", Float) = 0
  _PixelGrid("Shape Pixel Grid", Range(0,32)) = 7
  _Opacity("Opacity", Range(0,1)) = 1
 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" "IgnoreProjector"="True" }
  Pass
  {
   Name "AtmosphericParticles" Tags { "LightMode"="UniversalForwardOnly" }
   Blend SrcAlpha OneMinusSrcAlpha
   ZWrite Off Cull Off ZTest LEqual
   HLSLPROGRAM
   #pragma target 3.0
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  #include "PSXEnvironmentLighting.hlsl"
   TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
   CBUFFER_START(UnityPerMaterial)
   float _EnvironmentLightInfluence;
    float4 _BaseMap_ST; half4 _BaseColor; float _Shape, _PixelGrid, _Opacity;
   CBUFFER_END
   struct Attributes { float4 positionOS:POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
   struct Varyings { float4 positionCS:SV_POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; half fog:TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
   Varyings Vert(Attributes a)
   {
    Varyings o=(Varyings)0; UNITY_SETUP_INSTANCE_ID(a); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.positionCS=TransformObjectToHClip(a.positionOS.xyz); o.uv=a.uv; o.color=a.color; o.fog=ComputeFogFactor(o.positionCS.z); return o;
   }
   half4 Frag(Varyings i):SV_Target
   {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float2 uv=i.uv;
    if (_PixelGrid>=1) { float grid=max(1,round(_PixelGrid)); uv=(floor(saturate(uv)*grid)+.5)/grid; uv=min(uv,1-.5/grid); }
    float2 p=abs(uv*2-1); float mask=1;
    if (_Shape<.5) mask=1;
    else if (_Shape<1.5) mask=(p.x+p.y<1.1 && (min(p.x,p.y)<.36 || max(p.x,p.y)<.55))?1:0;
    else if (_Shape<2.5) mask=saturate(1-dot(p,p));
    else if (_Shape<3.5) mask=(p.x*.9+p.y<.93)?1:0;
    half4 c=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,TRANSFORM_TEX(uv,_BaseMap))*_BaseColor*i.color;
    c.a*=mask*_Opacity; clip(c.a-.001); c.rgb=MixFog(PSXEnvironmentColor(c.rgb,0,_EnvironmentLightInfluence),i.fog); return c;
   }
   ENDHLSL
  }
 }
 FallBack Off
}
