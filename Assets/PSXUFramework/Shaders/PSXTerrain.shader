Shader "PSX Framework/Materials/Terrain"
{
 Properties
 {
  [Space(9)] [Header(Environment Lighting)] [Space(4)] _EnvironmentLightInfluence("Environment Light Influence", Range(0,1)) = 1
  [HideInInspector] [PerRendererData] _NumLayersCount("Layer Count", Float) = 1
  [HideInInspector] _Control("Control", 2D) = "red" {}
  [HideInInspector] _Splat0("Layer 0", 2D) = "grey" {}
  [HideInInspector] _Splat1("Layer 1", 2D) = "grey" {}
  [HideInInspector] _Splat2("Layer 2", 2D) = "grey" {}
  [HideInInspector] _Splat3("Layer 3", 2D) = "grey" {}
  [HideInInspector] _MainTex("Base Map", 2D) = "grey" {}
  [HideInInspector] _TerrainHolesTexture("Holes", 2D) = "white" {}
  [Space(9)] [Header(Terrain Appearance)] [Space(4)] _BaseColor("Terrain Tint", Color) = (1,1,1,1)
  _BlendSharpness("Layer Blend Sharpness", Range(1,12)) = 1
  _TerrainPixel("World Pixel Size (0 = off)", Range(0,1)) = 0
  [HideInInspector] _Metallic0("Metallic 0", Float) = 0
  [HideInInspector] _Smoothness0("Smoothness 0", Float) = .5
  [HideInInspector] _Normal0("Normal 0", 2D) = "bump" {}
  [HideInInspector] _Mask0("Mask 0", 2D) = "grey" {}
  [HideInInspector] _Metallic1("Metallic 1", Float) = 0
  [HideInInspector] _Smoothness1("Smoothness 1", Float) = .5
  [HideInInspector] _Normal1("Normal 1", 2D) = "bump" {}
  [HideInInspector] _Mask1("Mask 1", 2D) = "grey" {}
  [HideInInspector] _Metallic2("Metallic 2", Float) = 0
  [HideInInspector] _Smoothness2("Smoothness 2", Float) = .5
  [HideInInspector] _Normal2("Normal 2", 2D) = "bump" {}
  [HideInInspector] _Mask2("Mask 2", 2D) = "grey" {}
  [HideInInspector] _Metallic3("Metallic 3", Float) = 0
  [HideInInspector] _Smoothness3("Smoothness 3", Float) = .5
  [HideInInspector] _Normal3("Normal 3", 2D) = "bump" {}
  [HideInInspector] _Mask3("Mask 3", 2D) = "grey" {}
  [Space(9)] [Header(Wet Surface)] [Space(4)] _Wetness("Local Wetness", Range(0,1)) = 0
  _GlobalWetInfluence("Global Wetness Influence", Range(0,1)) = 0
  _WetMask("Wetness Mask (R)", 2D) = "white" {}
  _WetDarken("Wet Darkening", Range(0,1)) = .35
  [HDR] _WetHighlight("Wet Highlight Color", Color) = (.65,.8,1,1)
  _WetGloss("Wet Highlight Strength", Range(0,2)) = .65
  _WetSharpness("Highlight Sharpness", Range(2,64)) = 16
  _WetSteps("Highlight Steps (0 = smooth)", Range(0,16)) = 4
  [Space(9)] [Header(Lighting)] [Space(4)] [Enum(Unlit,0,Vertex Lit,1,Pixel Lit,2,Flat Lit,3)] _Lighting("Lighting Mode", Float) = 2
  _Ambient("Minimum Ambient", Range(0,1)) = 0.08
  _FakeLightInfluence("Fake Light Influence", Range(0,1)) = 0
  [Toggle] _HardShadows("Binary Black Shadows", Float) = 0
  _HardShadowThreshold("Shadow Threshold", Range(0.05,0.95)) = 0.5
  [Space(9)] [Header(Retro Geometry)] [Space(4)] _Snap("Vertex Snapping", Range(0,1)) = 0
  _Grid("Virtual Resolution", Range(32,1080)) = 240
  _Affine("Affine Distortion", Range(0,1)) = 0
  [Toggle] _Point("Point Sampling", Float) = 1
 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry-100" "TerrainCompatible"="True" "SplatCount"="4" }
  Cull Back
  HLSLINCLUDE
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  #include "PSXEnvironmentLighting.hlsl"
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
  #include "PSXShadowCaster.hlsl"
  #include "PSXFakeLighting.hlsl"
  #include "PSXWetSurface.hlsl"
  TEXTURE2D(_Control); SAMPLER(sampler_Control);
  TEXTURE2D(_Splat0); SAMPLER(sampler_Splat0);
  TEXTURE2D(_Splat1); SAMPLER(sampler_Splat1);
  TEXTURE2D(_Splat2); SAMPLER(sampler_Splat2);
  TEXTURE2D(_Splat3); SAMPLER(sampler_Splat3);
  TEXTURE2D(_TerrainHolesTexture); SAMPLER(sampler_TerrainHolesTexture);
  TEXTURE2D(_WetMask); SAMPLER(sampler_WetMask);
  CBUFFER_START(UnityPerMaterial)
   float _EnvironmentLightInfluence;
   float4 _BaseColor, _Control_TexelSize;
   float4 _Splat0_ST, _Splat1_ST, _Splat2_ST, _Splat3_ST;
   float _BlendSharpness, _TerrainPixel;
   float4 _WetMask_ST, _WetHighlight;
   float _Wetness, _GlobalWetInfluence, _WetDarken, _WetGloss, _WetSharpness, _WetSteps;

   float _FakeLightInfluence;
   float _HardShadows, _HardShadowThreshold;
   float _Lighting, _Ambient, _Snap, _Grid, _Affine, _Point;
  CBUFFER_END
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
  Varyings Vert(Attributes a)
  {
   Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(a); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
   o.world = TransformObjectToWorld(a.positionOS.xyz); o.normal = TransformObjectToWorldNormal(a.normalOS);
   float4 clipPos = TransformWorldToHClip(o.world); o.positionCS = SnapPosition(clipPos);
   o.uv = a.uv; o.affine = float3(o.uv * clipPos.w,clipPos.w);
   Light vertexLight = GetMainLight();
    o.ambientLighting = max(SampleSH(normalize(o.normal)), _Ambient.xxx);
    o.directLighting = vertexLight.color * saturate(dot(normalize(o.normal), vertexLight.direction)) * vertexLight.distanceAttenuation;
    o.lighting = o.ambientLighting + o.directLighting;
   o.fog = ComputeFogFactor(clipPos.z); return o;
  }
  void TerrainHoles(float2 uv) { clip(SAMPLE_TEXTURE2D(_TerrainHolesTexture,sampler_PointClamp,uv).r-.5); }
  half4 Albedo(Varyings i) {
   TerrainHoles(i.uv);
   float2 controlUV=(i.uv*(_Control_TexelSize.zw-1)+.5)*_Control_TexelSize.xy;
   float4 w=max(0,SAMPLE_TEXTURE2D(_Control,sampler_Control,controlUV));
   // Normalize the maximum first: equal low weights must not underflow at high sharpness.
   float peak=max(max(w.x,w.y),max(w.z,w.w));
   w=pow(w/max(peak,.00001),max(1,_BlendSharpness));
   float total=dot(w,float4(1,1,1,1)); w=total>.00001?w/total:float4(1,0,0,0);
   float2 uv=lerp(i.uv,i.affine.xy/max(.00001,i.affine.z),_Affine);
   // Quantize world XZ, converting the offset back to terrain UV with derivatives.
   // Use UV-space derivatives only in the fragment, and skip near-degenerate Jacobians.
   if(_TerrainPixel>.0001) {
    float2 x=ddx(i.world.xz),y=ddy(i.world.xz);
    float det=x.x*y.y-x.y*y.x;
    if(abs(det)>.00000001) {
     float2 delta=(floor(i.world.xz/_TerrainPixel)+.5)*_TerrainPixel-i.world.xz;
     float2 shift=float2(delta.x*y.y-delta.y*y.x,x.x*delta.y-x.y*delta.x)/det;
     float fade=1-smoothstep(_TerrainPixel*.5,_TerrainPixel*2,max(length(x),length(y)));
     uv+=(ddx(i.uv)*shift.x+ddy(i.uv)*shift.y)*fade;
    }
   }
   float2 a=TRANSFORM_TEX(uv,_Splat0),b=TRANSFORM_TEX(uv,_Splat1),c=TRANSFORM_TEX(uv,_Splat2),d=TRANSFORM_TEX(uv,_Splat3);
   half3 rgb;
   if(_Point>.5) rgb=SAMPLE_TEXTURE2D(_Splat0,sampler_PointRepeat,a).rgb*w.x+SAMPLE_TEXTURE2D(_Splat1,sampler_PointRepeat,b).rgb*w.y+SAMPLE_TEXTURE2D(_Splat2,sampler_PointRepeat,c).rgb*w.z+SAMPLE_TEXTURE2D(_Splat3,sampler_PointRepeat,d).rgb*w.w;
   else rgb=SAMPLE_TEXTURE2D(_Splat0,sampler_Splat0,a).rgb*w.x+SAMPLE_TEXTURE2D(_Splat1,sampler_Splat1,b).rgb*w.y+SAMPLE_TEXTURE2D(_Splat2,sampler_Splat2,c).rgb*w.z+SAMPLE_TEXTURE2D(_Splat3,sampler_Splat3,d).rgb*w.w;
   return half4(rgb*_BaseColor.rgb,1);
  }

  struct PSXTerrainShadowAttributes
  {
   float4 positionOS:POSITION;
   float3 normalOS:NORMAL;
   float2 uv:TEXCOORD0;
   UNITY_VERTEX_INPUT_INSTANCE_ID
  };
  struct PSXTerrainShadowVaryings
  {
   float4 positionCS:SV_POSITION;
   float2 uv:TEXCOORD0;
   UNITY_VERTEX_INPUT_INSTANCE_ID
   UNITY_VERTEX_OUTPUT_STEREO
  };
  PSXTerrainShadowVaryings ShadowVert(PSXTerrainShadowAttributes a)
  {
   PSXTerrainShadowVaryings o=(PSXTerrainShadowVaryings)0;
   UNITY_SETUP_INSTANCE_ID(a);
   UNITY_TRANSFER_INSTANCE_ID(a,o);
   UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
   float3 positionWS=TransformObjectToWorld(a.positionOS.xyz);
   float3 normalWS=TransformObjectToWorldNormal(a.normalOS);
   o.positionCS=PSXShadowPositionHClip(positionWS,normalWS);
   o.uv=a.uv;
   return o;
  }
  half4 ShadowFrag(PSXTerrainShadowVaryings i):SV_Target
  {
   UNITY_SETUP_INSTANCE_ID(i);
   UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
   TerrainHoles(i.uv);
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
   // URP 17.1+ uses clustered lighting in Forward+ and Deferred+.
   #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #pragma multi_compile_fragment _ _SHADOWS_SOFT
   half4 Frag(Varyings i):SV_Target
   {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    half4 c = Albedo(i); float3 n = normalize(i.normal);
    float wet=0;
    UNITY_BRANCH if(max(_Wetness,_GlobalWetInfluence*_PSXGlobalWetness)>.0001) {
     wet=PSXWetAmount(_Wetness,_GlobalWetInfluence,SAMPLE_TEXTURE2D(_WetMask,sampler_WetMask,TRANSFORM_TEX(i.uv,_WetMask)).r);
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
   float4 Depth(Varyings i):SV_Target { UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); TerrainHoles(i.uv); return i.positionCS.z; }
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
  UsePass "Hidden/Nature/Terrain/Utilities/PICKING"
 }
 Dependency "AddPassShader" = "Hidden/Universal Render Pipeline/Terrain/Lit (Add Pass)"
 Dependency "BaseMapShader" = "Hidden/Universal Render Pipeline/Terrain/Lit (Base Pass)"
 Dependency "BaseMapGenShader" = "Hidden/Universal Render Pipeline/Terrain/Lit (Basemap Gen)"
 CustomEditor "EB.PSXFramework.Editor.PSXMaterialInspector"
 CustomEditorForRenderPipeline "EB.PSXFramework.Editor.PSXMaterialInspector" "UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset"
 FallBack Off
}
