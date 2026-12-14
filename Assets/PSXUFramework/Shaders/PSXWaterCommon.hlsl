#ifndef PSX_WATER_COMMON_INCLUDED
#define PSX_WATER_COMMON_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "PSXEnvironmentLighting.hlsl"
// Populated by the PSX renderer feature before transparent objects.
TEXTURE2D_X_FLOAT(_PSXWaterDepthCapture);

TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
TEXTURE2D(_FoamMap); SAMPLER(sampler_FoamMap);
TEXTURE2D(_PSXWaterReflectionTex); SAMPLER(sampler_PSXWaterReflectionTex);
CBUFFER_START(UnityPerMaterial)
 float _EnvironmentLightInfluence;
 float4 _BaseMap_ST, _BaseColor, _DeepColor, _FoamColor, _Flow, _AbsorptionColor;
 float _DepthRange, _DepthColorStrength, _PatternStrength, _PatternScale, _PatternSpeed, _PatternPixelSize, _TextureStrength, _TextureMode;
 float _WaveHeight, _WaveSpeed, _WaveFrequency;
 float _FoamStrength, _FoamThreshold, _FoamScale, _FoamSpeed;
 float _ContactStrength, _ContactWidth, _ContactSoftness, _ContactBreakup;
 float _Opacity, _DepthOpacity, _AbsorptionDensity, _Lighting, _Ambient, _Snap, _Grid, _Affine, _Point, _Clip, _Cutoff, _Cull, _WaterDebug;
 float _EnableReflections, _ReflectionStrength, _ReflectionDistortion, _ReflectionFresnel;
 float _HardShadows, _HardShadowThreshold;
 float4 _PSXWaterRippleData[8];
 float4 _PSXWaterRippleStrength[8];
 float4 _PSXWaterRippleSettings;
 float _PSXWaterRippleCount;
 float4 _RainColor;
 float _RainInfluence,_RainLocal,_RainStrength,_RainSpacing,_RainSpeed,_RainWidth;
CBUFFER_END
float _PSXGlobalRain;
struct Attributes {
 float4 positionOS:POSITION; float3 normalOS:NORMAL; float2 uv:TEXCOORD0;
 UNITY_VERTEX_INPUT_INSTANCE_ID
};
struct Varyings {
 float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; float3 affine:TEXCOORD1;
 float3 world:TEXCOORD2; half3 normal:TEXCOORD3;
 half3 ambientLighting:TEXCOORD4; half3 directLighting:TEXCOORD5;
 half fog:TEXCOORD6; float crest:TEXCOORD7; UNITY_VERTEX_OUTPUT_STEREO
};
float4 SnapPosition(float4 p) {
 if(p.w > .0001) {
  float2 grid=max(float2(1,1),float2(_Grid*_ScaledScreenParams.x/max(1,_ScaledScreenParams.y),_Grid));
  float2 ndc=p.xy/p.w;
  p.xy=lerp(ndc,round(ndc*grid*.5)*2/grid,_Snap)*p.w;
 }
 return p;
}
half3 Shade(float3 n, Light light) {
 float shadow=PSXShadowFactor(light.shadowAttenuation,_HardShadows,_HardShadowThreshold);
 half3 ambient=max(SampleSH(n),_Ambient.xxx);
 ambient*=lerp(1.0,shadow,saturate(_HardShadows));
 return ambient+light.color*saturate(dot(n,light.direction))*light.distanceAttenuation*shadow;
}
Varyings Vert(Attributes a) {
 Varyings o=(Varyings)0; UNITY_SETUP_INSTANCE_ID(a); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
 o.world=TransformObjectToWorld(a.positionOS.xyz);
 float phase=_Time.y*_WaveSpeed;
 float ax=o.world.x*_WaveFrequency+phase, az=o.world.z*_WaveFrequency*.8-phase;
 float wave=(sin(ax)+cos(az))*.5;
 o.crest=wave*.5+.5;
 float interactiveHeight=0;
 float3 interactiveGradient=0;
 [unroll] for(int rippleIndex=0;rippleIndex<8;rippleIndex++)
 {
  if(rippleIndex<(int)_PSXWaterRippleCount)
  {
   float4 ripple=_PSXWaterRippleData[rippleIndex];
   float age=max(0,ripple.z);
   float2 delta=o.world.xz-ripple.xy;
   float4 rippleShape=_PSXWaterRippleStrength[rippleIndex];
   float aspect=max(1.0,rippleShape.y);
   float2 axis=rippleShape.zw;
   axis=dot(axis,axis)>.0001?normalize(axis):float2(1,0);
   float2 side=float2(-axis.y,axis.x);
   float along=dot(delta,axis)/aspect;
   float across=dot(delta,side);
   float distanceToCenter=length(float2(along,across));
   float radialDistance=distanceToCenter-(ripple.w+_PSXWaterRippleSettings.x*age);
   float lifetime=max(.05,_PSXWaterRippleSettings.y);
   float envelope=saturate(1-age/lifetime);
   float width=max(.01,_PSXWaterRippleSettings.z);
   float attenuation=exp(-abs(radialDistance)/width);
   float ripplePhase=radialDistance*12.0;
   float strength=saturate(rippleShape.x)*envelope;
   float amplitude=max(0,_PSXWaterRippleSettings.w);
   interactiveHeight+=sin(ripplePhase)*attenuation*strength*amplitude;
   float derivative=(12.0*cos(ripplePhase)-sign(radialDistance)*sin(ripplePhase)/width)*attenuation*strength*amplitude*.012;
   float2 radial=distanceToCenter>.0001?(axis*(along/(aspect*distanceToCenter))+side*(across/distanceToCenter)):float2(0,0);
   interactiveGradient.x+=radial.x*derivative;
   interactiveGradient.z+=radial.y*derivative;
  }
 }
 o.world.y+=_WaveHeight*wave+interactiveHeight;
 float3 baseNormal=TransformObjectToWorldNormal(a.normalOS);
 o.normal=normalize(baseNormal+float3(-.5*_WaveHeight*_WaveFrequency*cos(ax)+interactiveGradient.x,0,.4*_WaveHeight*_WaveFrequency*sin(az)+interactiveGradient.z));
 float4 cp=TransformWorldToHClip(o.world); o.positionCS=SnapPosition(cp);
 o.uv=TRANSFORM_TEX(a.uv,_BaseMap)+_Flow.xy*_Time.y;
 o.affine=float3(o.uv*cp.w,cp.w);
 float3 vertexNormal=normalize(o.normal);
 o.ambientLighting=max(SampleSH(vertexNormal),_Ambient.xxx);
 Light vertexLight=GetMainLight();
 o.directLighting=vertexLight.color*saturate(dot(vertexNormal,vertexLight.direction))*vertexLight.distanceAttenuation;
 o.fog=ComputeFogFactor(cp.z);
 return o;
}
float2 PatternPosition(float2 pos) {
 if(_PatternPixelSize>.0001) {
  // Fade the world pixel grid at a distance to limit shimmer.
  float footprint=max(length(ddx(pos)),length(ddy(pos)));
  float detail=1-smoothstep(_PatternPixelSize*.5,_PatternPixelSize*2,footprint);
  pos=lerp(pos,(floor(pos/_PatternPixelSize)+.5)*_PatternPixelSize,detail);
 }
 return pos;
}
float Ripple(float2 p,float t) {
 float a=sin(p.x*3.1+sin(p.y*2.2+t*.65)*1.15+t);
 float b=sin(p.y*4.0+sin(p.x*2.4-t*.5)*1.2-t*.7);
 float c=sin(dot(p,float2(4.3,-3.7))+a*.65+b*.5+t*.35);
 return saturate(.5+.22*a+.18*b+.10*c);
}
// Each grid cell has an independent impact location and phase. Two grids reduce repetition.
float RainHash(float2 p) { return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453); }
float RainRing(float2 p,float2 shift,float amount,float aa) {
 float spacing=max(.15,_RainSpacing);
 float2 q=p/spacing+shift;
 float2 cell=floor(q); float2 uv=frac(q);
 float seed=RainHash(cell+shift*17.3);
 float2 center=.5+(float2(RainHash(cell+17.1),RainHash(cell+41.7))-.5)*.26;
 float phase=frac(_Time.y*max(.1,_RainSpeed)*(.75+.5*seed)+seed*17.0);
 float radius=lerp(.015,.32,phase);
 float distanceToRing=abs(length(uv-center)-radius);
 float width=min(.09,max(.005,_RainWidth)/spacing);
 float edge=1-smoothstep(width*.35,width+aa,distanceToRing);
 float envelope=smoothstep(0,.12,phase)*(1-smoothstep(.45,1,phase));
 float enable=smoothstep(seed-.08,seed+.08,amount)*amount;
 return edge*envelope*enable;
}
float WaterRain(float2 p) {
 float amount=saturate(max(_RainLocal,_PSXGlobalRain*_RainInfluence));
 UNITY_BRANCH if(amount<=.0001 || _RainStrength<=.0001) return 0;
 float footprint=max(length(ddx(p)),length(ddy(p)))/max(.15,_RainSpacing);
 float aa=min(.06,max(.002,footprint*.5));
 float visible=1-smoothstep(.09,.3,footprint);
 float2 pixel=PatternPosition(p);
 return saturate(max(RainRing(pixel,float2(0,0),amount,aa),RainRing(pixel,float2(.47,.63),amount*.72,aa))*_RainStrength*visible);
}
// Compare the rasterized water depth to a dedicated copy of opaque eye depth.
// This matches the snapped silhouette and avoids relying on a global URP depth binding.
void WaterDepth(Varyings i,out float thickness,out float rayGap,out float hasGeometry,out float captureValid,out float absorptionDepth) {
 thickness=max(_DepthRange,.05); rayGap=thickness; hasGeometry=0; captureValid=0; absorptionDepth=0;
 uint2 pixel=uint2(i.positionCS.xy);
 float encoded=LOAD_TEXTURE2D_X(_PSXWaterDepthCapture,pixel).r;
 if(encoded< -1.5) { captureValid=1; absorptionDepth=thickness; return; } // sky: finite deep-water fallback, no contact
 if(encoded<1.5) return; // missing capture (default black/white is not valid)
 captureValid=1;
 float raw=i.positionCS.z;
 #if UNITY_REVERSED_Z
  float ortho01=1.0-raw;
 #else
  float ortho01=raw;
 #endif
 float waterEye=unity_OrthoParams.w>.5 ? lerp(_ProjectionParams.y,_ProjectionParams.z,ortho01) : LinearEyeDepth(raw,_ZBufferParams);
 float sceneEye=encoded-2.0;
 float separation=sceneEye-waterEye;
 if(separation<-.005 || separation>_ProjectionParams.z+.1) return;
 float3 forward=-UNITY_MATRIX_V[2].xyz;
 float3 ray=unity_OrthoParams.w>.5 ? forward : SafeNormalize(i.world-GetCameraPositionWS());
 rayGap=max(0,separation)/max(.05,dot(ray,forward));
 // Keep the validated contact rayGap unchanged. For color/absorption, derive
 // the vertical water column from the actual raster pixel (including vertex snap).
 // Captured scene depth and raster water depth are both in camera eye units.
 float3 rasterRay=forward;
 if(unity_OrthoParams.w<.5) {
  float2 screenUV=GetNormalizedScreenSpaceUV(i.positionCS);
  #if UNITY_REVERSED_Z
   float ndcDepth=raw;
  #else
   float ndcDepth=lerp(UNITY_NEAR_CLIP_VALUE,1.0,raw);
  #endif
  float3 rasterWorld=ComputeWorldSpacePosition(screenUV,ndcDepth,UNITY_MATRIX_I_VP);
  rasterRay=SafeNormalize(rasterWorld-GetCameraPositionWS());
 }
 float eyeToVertical=max(0,-rasterRay.y)/max(.0001,dot(rasterRay,forward));
 absorptionDepth=max(0,separation)*eyeToVertical;
 thickness=absorptionDepth;
 hasGeometry=1;
}
// Fog-only depth output. The same Vert and alpha clipping as Forward preserve
// displaced/snapped geometry without modifying the camera depth buffer.
float WaterFogDepthFragment(Varyings i):SV_Target {
 UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
 #if !defined(PSX_WATER_OPAQUE)
  // At opacity zero the normal water is completely invisible; do not mask the fog.
  if (_WaterDebug<.5) clip(_Opacity-.0001);
 #endif
 if (_Clip>.5) {
  float w=i.affine.z;
  float2 uv=lerp(i.uv,i.affine.xy/(abs(w)>.00001?w:.00001),_Affine);
  float a=(_Point>.5?SAMPLE_TEXTURE2D(_BaseMap,sampler_PointRepeat,uv):SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,uv)).a;
  clip(a*_BaseColor.a-_Cutoff);
 }
 // R32 float: 0 = no water, [1,2] = valid device depth (including reversed Z).
 return 1.0+saturate(i.positionCS.z);
}
float3 ApplyWaterReflection(float3 baseColor,Varyings i)
{
 if(_EnableReflections<.5 || _ReflectionStrength<=.0001) return baseColor;
 float3 n=SafeNormalize(i.normal);
 float3 viewDirection=SafeNormalize(GetCameraPositionWS()-i.world);
 float fresnel=pow(1-saturate(dot(n,viewDirection)),max(.1,_ReflectionFresnel));
 float2 uv=GetNormalizedScreenSpaceUV(i.positionCS);
 uv+=n.xz*_ReflectionDistortion;
 uv=saturate(uv);
 float3 reflected=SAMPLE_TEXTURE2D(_PSXWaterReflectionTex,sampler_PSXWaterReflectionTex,uv).rgb;
 float amount=saturate(_ReflectionStrength*lerp(.25,1,fresnel));
 return lerp(baseColor,reflected,amount);
}
half4 Frag(Varyings i):SV_Target {
 UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
 float w=i.affine.z;
 float2 uv=lerp(i.uv,i.affine.xy/(abs(w)>.00001?w:.00001),_Affine);
 half4 tex=half4(1,1,1,1);
 UNITY_BRANCH if(_TextureStrength>0 || _Clip>.5)
  tex=(_Point>.5?SAMPLE_TEXTURE2D(_BaseMap,sampler_PointRepeat,uv):SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,uv));
 if(_Clip>.5) clip(tex.a*_BaseColor.a-_Cutoff);
 float thickness,rayGap,hasGeometry,captureValid,absorptionDepth; WaterDepth(i,thickness,rayGap,hasGeometry,captureValid,absorptionDepth);
 float depth=saturate(thickness/max(.05,_DepthRange))*captureValid;
 // Slow independent foam drift; a white texture is a neutral optional mask.
 float contact=0, foam=0;
 UNITY_BRANCH if(_ContactStrength>0 || (_FoamStrength>0 && _WaveHeight>=.0001) || (_WaterDebug>1.5 && _WaterDebug<2.5)) {
 float2 foamUV=i.world.xz*_FoamScale+float2(.71,.37)*_Time.y*_FoamSpeed;
 float foamMask=SAMPLE_TEXTURE2D(_FoamMap,sampler_FoamMap,foamUV).r;
 float foamPattern=Ripple(foamUV*.7,_Time.y*_FoamSpeed);
 float crest=smoothstep(_FoamThreshold,min(1.001,_FoamThreshold+.12),i.crest);
 crest*=smoothstep(.46,.73,foamPattern)*_FoamStrength*step(.0001,_WaveHeight)*foamMask;
 float width=max(.01,_ContactWidth)*(1-_ContactBreakup*.45*(1-foamPattern));
 contact=(1-smoothstep(width*(1-_ContactSoftness),width,rayGap))*hasGeometry;
 contact*= _ContactStrength*lerp(1,foamMask,.45);
 foam=saturate(max(crest,contact));
 }
 // Stylized extinction by vertical depth, not view angle. Strength scales
 // the extinction rate instead of capping maximum haze. Zero disables it.
 float extinction=max(0,_AbsorptionDensity)*saturate(_DepthOpacity);
 float absorption=saturate(1-exp(-extinction*absorptionDepth))*captureValid;
 if(_WaterDebug>.5) {
  // Magenta = no captured depth; cyan = captured sky; green = opaque geometry behind water.
  if(_WaterDebug>2.5 && _WaterDebug<3.5)
   return half4(captureValid<.5?float3(1,0,1):(hasGeometry>.5?float3(0,1,0):float3(0,.65,1)),1);
  if(captureValid<.5) return half4(1,0,1,1);
  float diagnostic=_WaterDebug<1.5?lerp(1,depth*.85,hasGeometry):(_WaterDebug<2.5?contact:absorption);
  return half4(diagnostic,diagnostic,diagnostic,1);
 }
 float3 color=lerp(_BaseColor.rgb,_DeepColor.rgb,depth*_DepthColorStrength);
 color=(_TextureMode>.5)?lerp(color,tex.rgb,_TextureStrength):color*lerp(float3(1,1,1),tex.rgb,_TextureStrength);
 UNITY_BRANCH if(_PatternStrength>0) {
 float2 p=PatternPosition(i.world.xz)*_PatternScale;
 float ripple=Ripple(p,_Time.y*_PatternSpeed);
 // Two broken, elongated ripple families; avoid a uniform noisy foam layer.
 float phase=_Time.y*_PatternSpeed;
 float lineA=1-abs(sin(p.y*3.4+sin(p.x*1.8+phase)*.8+phase));
 float lineB=1-abs(sin(p.x*2.7-p.y*1.6+sin(p.y*2.1-phase)*.6-phase*.7));
 float brightBand=max(smoothstep(.93,.995,lineA)*smoothstep(.25,.67,ripple),
                      .55*smoothstep(.96,.999,lineB)*smoothstep(.35,.75,1-ripple));
 float variation=(.76+.38*ripple)+brightBand*.30;
 color*=lerp(1,variation,_PatternStrength);
 }
 UNITY_BRANCH if(_Lighting>.5) {
 float3 n=normalize(i.normal);
 if(_Lighting>2.5) {float3 face=normalize(cross(ddy(i.world),ddx(i.world))); n=dot(face,n)<0?-face:face;}
 float4 shadowCoord=TransformWorldToShadowCoord(i.world);
 #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
  shadowCoord=ComputeScreenPos(TransformWorldToHClip(i.world));
 #endif
 Light l=GetMainLight(shadowCoord);
 if(_Lighting<1.5) {
  float shadow=PSXShadowFactor(l.shadowAttenuation,_HardShadows,_HardShadowThreshold);
  float ambientShadow=lerp(1.0,shadow,saturate(_HardShadows));
  color*=i.ambientLighting*ambientShadow+i.directLighting*shadow;
 } else {
  color*=Shade(n,l);
 }
 }
 color=ApplyWaterReflection(color,i);
 float rain=WaterRain(i.world.xz)*saturate(_RainColor.a);
 float3 rainColor=MixFog(_RainColor.rgb,i.fog);
 color=MixFog(color,i.fog);
 #if defined(PSX_WATER_OPAQUE)
  return half4(PSXEnvironmentColor(lerp(lerp(color,rainColor,rain),_FoamColor.rgb,foam),0,_EnvironmentLightInfluence),1);
 #else
  // Combine base surface alpha and an independent vertical-depth haze. Deep regions can
  // approach opacity 1 even if the surface is nearly clear. At overall=0 all vanish.
  // Compose in premultiplied form internally, then return straight alpha for existing Blend.
  float baseAlpha=saturate(_BaseColor.a*lerp(1,tex.a,_TextureStrength));
  float surfaceAlpha=saturate(_Opacity*baseAlpha);
  float master=smoothstep(0,.1,_Opacity); // smooth fade near zero, not a deep-opacity ceiling
  float hazeAlpha=absorption*master;
  float foamAlpha=foam*master;
  float3 premul=lerp(_AbsorptionColor.rgb*hazeAlpha,color,surfaceAlpha);
  float alpha=surfaceAlpha+(1-surfaceAlpha)*hazeAlpha;
  float rainAlpha=rain*master;
  premul=lerp(premul,rainColor,rainAlpha);
  alpha=alpha+(1-alpha)*rainAlpha;
  premul=lerp(premul,_FoamColor.rgb,foamAlpha);
  alpha=alpha+(1-alpha)*foamAlpha;
  return half4(PSXEnvironmentColor(premul/max(.00001,alpha),0,_EnvironmentLightInfluence),alpha);
 #endif
}
#endif
