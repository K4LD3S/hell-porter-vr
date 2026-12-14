Shader "PSX Framework/Environment/Procedural Sky"
{
 Properties
 {
  [Header(Time and Sky)] [Space(5)] _Hour("Time of Day", Range(0,24)) = 12
  _Azimuth("Sun Path Azimuth", Range(0,360)) = 0
  _DayZenith("Day Zenith", Color) = (.16,.40,.72,1)
  _DayHorizon("Day Horizon", Color) = (.72,.83,.86,1)
  _NightZenith("Night Zenith", Color) = (.012,.018,.052,1)
  _NightHorizon("Night Horizon", Color) = (.075,.105,.18,1)
  _NightHorizonGlow("Night Horizon Glow", Color) = (.12,.055,.16,1)
  _NightHorizonGlowStrength("Night Horizon Glow Strength", Range(0,2)) = .45
  _NightGradientPower("Night Gradient Shape", Range(.3,2)) = .78
  _Twilight("Twilight Color", Color) = (.92,.29,.12,1)
  _Ground("Below Horizon Color", Color) = (.14,.17,.18,1)
  _GroundBlend("Below Horizon Blend", Range(0,1)) = 0
  _HorizonWidth("Horizon Transition", Range(.02,1)) = .45
  [Space(10)] [Header(Sun and Moon)] [Space(5)] [HDR] _SunColor("Sun Color", Color) = (1.6,1.15,.65,1)
  _SunSize("Sun Radius Degrees", Range(.1,15)) = 2
  [HDR] _MoonColor("Moon Color", Color) = (.65,.77,1.15,1)
  _MoonSize("Moon Radius Degrees", Range(.1,15)) = 2.5
  _MoonPhase("Moon Phase", Range(0,1)) = 1
  [Space(10)] [Header(Stars)] [Space(5)] _Stars("Star Intensity", Range(0,3)) = 1
  _StarDensity("Star Density", Range(0,1)) = .2
  _StarSize("Star Size", Range(.03,.45)) = .13
  _StarTwinkle("Star Twinkle", Range(0,1)) = .18
  [Space(10)] [Header(Clouds)] [Space(5)] _CloudColor("Day Clouds", Color) = (.93,.94,.92,1)
  _NightCloudColor("Night Clouds", Color) = (.17,.21,.32,1)
  _CloudNightBrightness("Night Cloud Brightness", Range(.2,1.5)) = .9
  _CloudCoverage("Cloud Coverage", Range(0,1)) = .4
  _CloudOpacity("Cloud Opacity", Range(0,1)) = .85
  _CloudScale("Cloud Scale", Range(.2,12)) = 2.5
  [Enum(Cumulus,0,Stratus,1,Cirrus,2,Pixel Blocks,3)] _CloudShape("Cloud Shape", Float) = 0
  _CloudStretch("Cloud Stretch", Range(.25,5)) = 1
  _CloudRotation("Cloud Rotation", Range(0,360)) = 0
  _CloudSeed("Cloud Seed", Range(0,100)) = 0
  _CloudDetail("Cloud Detail", Range(0,1)) = .55
  _CloudSoftness("Cloud Edge Softness", Range(.005,.25)) = .065
  _CloudHeight("Cloud Minimum Elevation", Range(-.2,.85)) = .015
  _CloudFade("Cloud Horizon Fade", Range(.02,.6)) = .22
  _CloudShadow("Cloud Shading", Range(0,1)) = .2
  _CloudBlockSize("Cloud Block Size", Range(.025,.5)) = .15
  _CloudSpeed("Cloud Speed", Float) = .025
  _CloudDirection("Cloud Direction XZ", Vector) = (1,.25,0,0)
  _WindInfluence("Global Wind Influence", Range(0,1)) = 0
  [Space(10)] [Header(Retro Finish)] [Space(5)] _SkyPixels("Sky Angular Grid", Range(0,1024)) = 0
  _ColorSteps("Color Steps (0 Off)", Range(0,64)) = 0
  _Exposure("Exposure", Range(0,4)) = 1
 }
 SubShader
 {
  Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
  Cull Off ZWrite Off
  Pass
  {
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma target 3.5
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
    float _Hour,_Azimuth,_SunSize,_MoonSize,_MoonPhase,_Stars,_StarDensity,_StarSize,_StarTwinkle;
    float _CloudCoverage,_CloudOpacity,_CloudScale,_CloudSpeed,_WindInfluence,_SkyPixels,_ColorSteps,_Exposure;
    float _GroundBlend,_HorizonWidth,_CloudShape,_CloudStretch,_CloudDetail,_CloudSoftness,_CloudHeight,_CloudFade,_CloudShadow,_CloudBlockSize,_CloudRotation,_CloudSeed;
    float _NightHorizonGlowStrength,_NightGradientPower,_CloudNightBrightness;
    float4 _DayZenith,_DayHorizon,_NightZenith,_NightHorizon,_NightHorizonGlow,_Twilight,_Ground,_SunColor,_MoonColor,_CloudColor,_NightCloudColor,_CloudDirection;
   CBUFFER_END
   float4 _PSXGlobalWind;
   #include "PSXEnvironmentLighting.hlsl"
   struct Attributes { float3 positionOS:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
   struct Varyings { float4 positionCS:SV_POSITION;float3 direction:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
   Varyings Vert(Attributes i){Varyings o;UNITY_SETUP_INSTANCE_ID(i);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.positionCS=TransformObjectToHClip(i.positionOS);o.direction=i.positionOS;return o;}
   float Hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
   // Continuous Cartesian noise on a sphere: no azimuth seam or horizon division.
   float CloudHash(float3 p){p=frac(p*.1031);p+=dot(p,p.yzx+33.33);return frac((p.x+p.y)*p.z);}
   float CloudNoise3(float3 p){
    float3 a=floor(p),f=frac(p);f=f*f*(3-2*f);
    float lo=lerp(lerp(CloudHash(a),CloudHash(a+float3(1,0,0)),f.x),lerp(CloudHash(a+float3(0,1,0)),CloudHash(a+float3(1,1,0)),f.x),f.y);
    float hi=lerp(lerp(CloudHash(a+float3(0,0,1)),CloudHash(a+float3(1,0,1)),f.x),lerp(CloudHash(a+float3(0,1,1)),CloudHash(a+float3(1,1,1)),f.x),f.y);
    return lerp(lo,hi,f.z);
   }
   float CloudField(float3 q){
    float angle=radians(_CloudRotation), ca=cos(angle), sa=sin(angle);
    q.xz=float2(q.x*ca-q.z*sa,q.x*sa+q.z*ca);
    float shape=round(_CloudShape);
    if(shape==1) q*=float3(.52,2.8,1.0);
    if(shape==2) q*=float3(.32,4.4,1.65);
    q.x/=max(.25,_CloudStretch);
    if(shape==3){float cell=max(.025,_CloudBlockSize);q=(floor(q/cell)+.5)*cell;}
    q+=_CloudSeed*float3(3.71,7.13,1.97);
    float a=CloudNoise3(q), detail=saturate(_CloudDetail), n=a;
    if(detail>.001){float b=CloudNoise3(q*2.03+19.1), c=CloudNoise3(q*4.07-8.6);n=lerp(a,a*.57+b*.28+c*.15,detail);}
    if(shape==2) n=saturate(1.0-abs(n-.5)*2.0)*.83;
    return n;
   }
   float2 SkyUV(float3 d){return float2(atan2(d.z,d.x)/6.2831853+.5,asin(clamp(d.y,-1,1))/3.14159265+.5);}
   float3 DirectionFromUV(float2 uv){float lon=(uv.x-.5)*6.2831853,lat=(uv.y-.5)*3.14159265;return float3(cos(lat)*cos(lon),sin(lat),cos(lat)*sin(lon));}
   half4 Frag(Varyings i):SV_Target{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float3 rawDir=normalize(i.direction);float3 d=rawDir;float2 uv=SkyUV(d);
    if(_SkyPixels>=2){float g=max(2,round(_SkyPixels));float2 grid=float2(g,max(1,round(g*.5)));uv=(floor(float2(frac(uv.x),saturate(uv.y))*grid)+.5)/grid;uv.y=min(uv.y,1.0-.5/grid.y);d=DirectionFromUV(uv);}
    float angle=(_Hour-6)*.26179939, az=radians(_Azimuth);
    float3 sun=float3(cos(angle)*cos(az),sin(angle),cos(angle)*sin(az));float3 moon=-sun;
    float daylight=smoothstep(-.16,.20,sun.y), twilight=(1-smoothstep(.02,.33,abs(sun.y)));
    float horizon=1-saturate(abs(d.y)*2.4);
    float nightHeight=pow(saturate(d.y),max(.3,_NightGradientPower));
    float dayHeight=pow(saturate(d.y),.72);
    float3 nightSky=lerp(_NightHorizon.rgb,_NightZenith.rgb,nightHeight);
    float3 daySky=lerp(_DayHorizon.rgb,_DayZenith.rgb,dayHeight);
    float3 col=lerp(nightSky,daySky,daylight);
    float toward=saturate(dot(normalize(float3(d.x,.04,d.z)),normalize(float3(sun.x,.04,sun.z)))*.5+.5);
    float nightGlow=exp(-abs(d.y)*5.5)*(1-daylight);
    col+=_NightHorizonGlow.rgb*(_NightHorizonGlowStrength*nightGlow);
    col=lerp(col,_Twilight.rgb,twilight*horizon*(.3+.65*toward));
    // Use continuous elevation for the lower hemisphere transition even with angular pixels.
    col=lerp(col,_Ground.rgb,saturate(_GroundBlend)*smoothstep(0,max(.02,_HorizonWidth),-rawDir.y));
    if(d.y>-.02){
     if(_Stars>0 && _StarDensity>0){
      float2 cell=uv*float2(420,210), id=floor(cell), f=frac(cell)-.5;
      float h=Hash(id);
      float size=_StarSize*lerp(.65,1.35,Hash(id+3.7));
      float squareDistance=max(abs(f.x),abs(f.y));
      float star=(1-smoothstep(size*.55,size,squareDistance))*step(1-_StarDensity*.24,h);
      float largeStar=(1-smoothstep(size*.18,size*.42,squareDistance))*step(.985,h);
      float twinkle=1-_StarTwinkle*.35+_StarTwinkle*.35*sin(_Time.y*(.7+Hash(id+8.1)*1.8)+Hash(id+5.4)*6.28318);
      col+=(star+largeStar*.65)*_Stars*twinkle*(1-daylight)*smoothstep(0,.12,d.y)*(.55+.45*Hash(id+5));
     }
     float sunDot=dot(d,sun);float sunDisk=smoothstep(cos(radians(_SunSize*1.15)),cos(radians(_SunSize)),sunDot);
     col=lerp(col,_SunColor.rgb,sunDisk*smoothstep(-.02,.02,d.y));
     float moonDot=dot(d,moon), moonDisk=smoothstep(cos(radians(_MoonSize*1.15)),cos(radians(_MoonSize)),moonDot);
     // A displaced circular mask produces a simple crescent; phase 1 is full.
     float3 tangent=normalize(float3(-sin(az),0,cos(az)));
     float3 cutDir=normalize(moon+tangent*sin(radians(_MoonSize*2.3))*_MoonPhase);
     float cut=smoothstep(cos(radians(_MoonSize*1.05)),cos(radians(_MoonSize*.95)),dot(d,cutDir));
     float lunar=moonDisk*(1-cut)*step(.001,_MoonPhase);if(_MoonPhase>.999)lunar=moonDisk;
     col=lerp(col,_MoonColor.rgb,lunar*(1-daylight)*smoothstep(-.02,.02,d.y));
    }
    float weatherCoverage=lerp(_CloudCoverage,saturate(_PSXWeatherSky.y),saturate(_PSXWeatherSky.x));
    if(weatherCoverage>.001 && _CloudOpacity>.001 && rawDir.y>_CloudHeight){
     float2 cloudDirection=dot(_CloudDirection.xy,_CloudDirection.xy)>.0001?normalize(_CloudDirection.xy):float2(1,0);
     float2 windDirection=dot(_PSXGlobalWind.xy,_PSXGlobalWind.xy)>.0001?normalize(_PSXGlobalWind.xy):cloudDirection;
     // Wind gently steers the cloud path but cannot reverse its base direction.
     float2 driftDirection=normalize(lerp(cloudDirection,windDirection,saturate(_WindInfluence)*.35));
     float driftSpeed=max(.001,_CloudSpeed+length(_PSXGlobalWind.xy)*.012*saturate(_WindInfluence));
     float2 drift=driftDirection*driftSpeed;
     float3 q=d*(_CloudScale*3.0)+float3(drift.x,0,drift.y)*_Time.y;
     float n=CloudField(q);float threshold=lerp(.98,.02,weatherCoverage);
     float soft=max(.005,_CloudSoftness);
     float c=smoothstep(threshold-soft,threshold+soft,n)*_CloudOpacity*smoothstep(_CloudHeight,_CloudHeight+max(.02,_CloudFade),rawDir.y);
     float3 cloud=lerp(_NightCloudColor.rgb*_CloudNightBrightness,_CloudColor.rgb,daylight);
     cloud=lerp(cloud,_Twilight.rgb,twilight*.3*toward);
     cloud*=lerp(1.0,lerp(.55,1.0,saturate(n)),saturate(_CloudShadow));
     col=lerp(col,cloud,saturate(c));
    }
    col=max(0,col*_Exposure*lerp(1,max(0,_PSXWeatherSky.z),saturate(_PSXWeatherSky.x)));
    col=lerp(col,max(col,float3(.75,.82,1)),saturate(_PSXWeatherSky.w)*saturate(_PSXWeatherSky.x));
    if(_ColorSteps>=2){float steps=max(2,round(_ColorSteps));col=round(col*steps)/steps;}
    return half4(col,1);
   }
   ENDHLSL
  }
 }
 FallBack Off
}
