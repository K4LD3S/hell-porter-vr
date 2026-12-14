Shader "PSX Framework/Environment/Vegetation"
{
 Properties
 {
  [Space(9)] [Header(Environment Lighting)] [Space(4)] _EnvironmentLightInfluence("Environment Light Influence", Range(0,1)) = 1
  [Space(9)] [Header(Appearance)] [Space(4)] [MainTexture] _BaseMap("Base Texture", 2D) = "white" {}
  [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
  [Space(9)] [Header(Wind)] [Space(4)] _WindStrength("Wind Strength", Range(0,1)) = .15
  _GlobalWindInfluence("Global Wind Influence", Range(0,1)) = 1
  _WindDirection("Wind Direction XZ", Vector) = (1,.4,0,0)
  _WindSpeed("Wind Speed", Range(0,8)) = 2
  _WindFrequency("Wind Frequency", Range(.01,5)) = 1
  _WindBase("Root Height", Float) = 0
  _WindHeight("Bend Height", Float) = 1
  [Space(9)] [Header(Gusts)] [Space(4)] _GustStrength("Gust Strength", Range(0,1)) = 0
  _GustSpeed("Gust Speed", Range(0,8)) = 1
  [Space(9)] [Header(Interaction)] [Space(4)] _InteractionInfluence("Interaction Influence", Range(0,1)) = 1
  [Space(9)] [Header(Rain and Wetness)] [Space(4)] _RainVegetation("Rain Influence", Range(0,1)) = .65
  _VegetationWetness("Local Wetness", Range(0,1)) = 0
  _GlobalWetInfluence("Global Wetness Influence", Range(0,1)) = 0
  _VegetationWetDarken("Wet Darkening", Range(0,1)) = .3
  _VegetationWetGloss("Wet Highlight", Range(0,1)) = .2
  _RainBend("Rain Flutter", Range(0,.3)) = .025
  [Space(9)] [Header(Lighting)] [Space(4)] [Enum(Unlit,0,Vertex Lit,1,Pixel Lit,2,Flat Lit,3)] _Lighting("Lighting Mode", Float) = 1
  _Ambient("Minimum Ambient", Range(0,1)) = 0.2
  _FakeLightInfluence("Fake Light Influence", Range(0,1)) = 0
  [Toggle] _HardShadows("Binary Black Shadows", Float) = 0
  _HardShadowThreshold("Shadow Threshold", Range(0.05,0.95)) = 0.5
  [Space(9)] [Header(Retro Geometry)] [Space(4)] _Snap("Vertex Snapping", Range(0,1)) = 1
  _Grid("Virtual Resolution", Range(32,1080)) = 240
  _Affine("Affine Distortion", Range(0,1)) = 1
  [Toggle] _Point("Point Sampling", Float) = 1
  [Space(9)] [Header(Rendering)] [Space(4)] [Toggle] _Clip("Alpha Clipping", Float) = 1
  _Cutoff("Alpha Cutoff", Range(0,1)) = 0.5
  [Enum(UnityEngine.Rendering.CullMode)] _Cull("Face Culling", Float) = 0
 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
  Cull [_Cull]
  HLSLINCLUDE
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  #include "PSXEnvironmentLighting.hlsl"
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
  #include "PSXShadowCaster.hlsl"
  #include "PSXFakeLighting.hlsl"
  TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
  CBUFFER_START(UnityPerMaterial)
   float _EnvironmentLightInfluence;
   float4 _BaseMap_ST; float4 _BaseColor;
   float4 _WindDirection; float _GustStrength,_GustSpeed; float _GlobalWindInfluence;
   float _WindStrength,_WindSpeed,_WindFrequency,_WindBase,_WindHeight;
   float _FakeLightInfluence;
   float _HardShadows, _HardShadowThreshold;
   float _InteractionInfluence,_RainVegetation,_VegetationWetness,_GlobalWetInfluence,_VegetationWetDarken,_VegetationWetGloss,_RainBend;
   float _Lighting, _Ambient, _Snap, _Grid, _Affine, _Point, _Clip, _Cutoff, _Cull;
  CBUFFER_END
  float4 _PSXGlobalWind; // xy = global horizontal wind velocity (world XZ).
  float _PSXGlobalRain, _PSXGlobalWetness;
  int _PSXInteractorCount;
  float4 _PSXInteractorPositions[8], _PSXInteractorWeights[8];
  struct Attributes { float4 positionOS:POSITION; float3 normalOS:NORMAL; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
  struct Varyings { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; float3 affine:TEXCOORD1; float3 world:TEXCOORD2; half3 normal:TEXCOORD3; half3 lighting:TEXCOORD4; half fog:TEXCOORD5; half3 ambientLighting:TEXCOORD6; half3 directLighting:TEXCOORD7; UNITY_VERTEX_OUTPUT_STEREO };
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
  float3 PSXVegetationPositionWS(float3 positionOS)
  {
   float3 world=TransformObjectToWorld(positionOS);
   float bend=saturate((positionOS.y-_WindBase)/max(.01,_WindHeight));
   float phase=dot(world.xz,float2(.7,.4))*_WindFrequency+_Time.y*_WindSpeed;
   float2 dir=_WindDirection.xy/max(.0001,length(_WindDirection.xy));
   float gust=1+_GustStrength*sin(dot(world.xz,dir)*.23+_Time.y*_GustSpeed);
   world.xz+=(dir*sin(phase)+float2(-dir.y,dir.x)*cos(phase*.83)*.4)*_WindStrength*bend*bend*gust;
   float globalPhase=dot(world.xz,float2(.53,.37))*max(.1,_WindFrequency)+_Time.y*1.5;
   world.xz+=_PSXGlobalWind.xy*(_GlobalWindInfluence*.075*bend*bend*(.65+.35*sin(globalPhase)));
   float rain=saturate(_PSXGlobalRain*_RainVegetation);
   world.xz+=float2(sin(phase*3.9),cos(phase*4.7))*(_RainBend*rain*bend*bend);
   UNITY_BRANCH if(_InteractionInfluence>.0001 && _PSXInteractorCount>0)
   {
    float2 push=0;
    [loop] for(int k=0;k<min(_PSXInteractorCount,8);k++)
    {
     float3 delta=world-_PSXInteractorPositions[k].xyz;
     float radius=max(.05,_PSXInteractorPositions[k].w);
     float influence=1-smoothstep(0,radius,length(delta));
     float2 direction=delta.xz/max(.001,length(delta.xz));
     push+=direction*influence*_PSXInteractorWeights[k].x;
    }
    world.xz+=push*(min(1,1/max(.001,length(push)))*_InteractionInfluence*bend*bend);
   }
   return world;
  }
  Varyings Vert(Attributes a)
  {
   Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(a); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
   o.world = PSXVegetationPositionWS(a.positionOS.xyz);
   o.normal = TransformObjectToWorldNormal(a.normalOS);
   float4 clipPos = TransformWorldToHClip(o.world); o.positionCS = SnapPosition(clipPos);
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

  struct PSXVegetationShadowAttributes
  {
   float4 positionOS:POSITION;
   float3 normalOS:NORMAL;
   float2 uv:TEXCOORD0;
   UNITY_VERTEX_INPUT_INSTANCE_ID
  };
  struct PSXVegetationShadowVaryings
  {
   float4 positionCS:SV_POSITION;
   float2 uv:TEXCOORD0;
   UNITY_VERTEX_INPUT_INSTANCE_ID
   UNITY_VERTEX_OUTPUT_STEREO
  };
  PSXVegetationShadowVaryings ShadowVert(PSXVegetationShadowAttributes a)
  {
   PSXVegetationShadowVaryings o=(PSXVegetationShadowVaryings)0;
   UNITY_SETUP_INSTANCE_ID(a);
   UNITY_TRANSFER_INSTANCE_ID(a,o);
   UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
   float3 world=PSXVegetationPositionWS(a.positionOS.xyz);
   float3 normalWS=TransformObjectToWorldNormal(a.normalOS);
   o.positionCS=PSXShadowPositionHClip(world,normalWS);
   o.uv=TRANSFORM_TEX(a.uv,_BaseMap);
   return o;
  }
  half4 ShadowFrag(PSXVegetationShadowVaryings i):SV_Target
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
    float wet=saturate(max(_VegetationWetness,max(_PSXGlobalWetness*_GlobalWetInfluence,_PSXGlobalRain*_RainVegetation)));
    c.rgb*=1-wet*_VegetationWetDarken;
    UNITY_BRANCH if(_Lighting>.5 && wet>.0001 && _VegetationWetGloss>.0001) {
     float3 h=SafeNormalize(GetWorldSpaceNormalizeViewDir(i.world)+l.direction);
     c.rgb+=l.color*l.distanceAttenuation*PSXShadowFactor(l.shadowAttenuation,_HardShadows,_HardShadowThreshold)*pow(saturate(dot(n,h)),16)*saturate(dot(n,l.direction))*wet*_VegetationWetGloss;
    }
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
