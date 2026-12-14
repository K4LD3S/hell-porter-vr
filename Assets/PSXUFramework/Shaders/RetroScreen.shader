Shader "PSX Framework/Retro Screen"
{
 Properties
 {
  [Space(9)] [Header(General)] [Space(4)] _Strength("Effect Strength", Range(0,1)) = 1
  [Space(9)] [Header(Pixelation)] [Space(4)] _PixelMode("Pixel Mode", Float) = 0
  _PixelScale("Pixel Scale", Float) = 0
  _Pixels("Vertical Pixels (0 = Native)", Range(0,2160)) = 240
  _Pixelation("Pixelation Strength", Range(0,1)) = 1
  [Space(9)] [Header(Color Reduction)] [Space(4)] _Bits("Bits Per Rgb Channel", Range(1,8)) = 5
  _Quantization("Color Quantization Strength", Range(0,1)) = 1
  [Space(9)] [Header(Dithering)] [Space(4)] _Dither("Dithering", Range(0,1)) = 0.65
  [Enum(Bayer 4x4,0,Bayer 2x2,1,Bayer 8x8,2,Noise,3)] _DitherPattern("Pattern", Float) = 0
  _DitherScale("Pattern Scale", Range(1,4)) = 1
  [Space(9)] [Header(Internal Fog Parameters)] [Space(4)] _FogDistances("Fog Distances", Vector) = (3,30,0,0)
  _FogHeight("Fog Height", Vector) = (3,4,0,0)
  _FogColor("Fog Color", Color) = (.55,.57,.55,1)
  [HideInInspector] _FogOptions("Fog options", Vector) = (1,0,0,0)
  [HideInInspector] _DamageTexture("Damage Texture", 2D) = "white" {}
 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" }
  ZWrite Off ZTest Always Cull Off
  Pass
  {
   Name "RetroScreen"
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Fragment
   #pragma target 3.5
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
   CBUFFER_START(UnityPerMaterial)
   float _PixelMode, _PixelScale;
   float _Pixels, _Bits, _Dither, _Strength;
   float _Pixelation, _Quantization, _DitherPattern, _DitherScale;
   CBUFFER_END

   // Ordered threshold using arithmetic only, avoiding integer vector shifts.
   float Digit(float2 p)
   {
    float2 bit = fmod(floor(p), 2.0);
    return abs(bit.x-bit.y)*2.0+bit.y;
   }
   float Threshold(float2 p, float mode)
   {
    if (mode > 2.5) return frac(52.9829189 * frac(dot(p,float2(0.06711056,0.00583715))))-0.5;
    float a = Digit(p);
    if (mode > 0.5 && mode < 1.5) return (a+0.5)/4.0-0.5;
    float b = Digit(p*0.5);
    if (mode > 1.5) return (a*16.0+b*4.0+Digit(p*0.25)+0.5)/64.0-0.5;
    return (a*4.0+b+0.5)/16.0-0.5;
   }
   float3 EncodePSX(float3 c)
   {
    return lerp(c*12.92,1.055*pow(max(c,0.0),1.0/2.4)-0.055,step(0.0031308,c));
   }
   float3 DecodePSX(float3 c)
   {
    return lerp(c/12.92,pow(max((c+0.055)/1.055,0.0),2.4),step(0.04045,c));
   }

   // Interpolate the outputs of adjacent real integer grids. Integer values
   // keep exactly one crisp grid; decimals avoid hard jumps between scales.
   float2 PixelGridUV(float2 uv, float2 size, float block, out float2 cell)
   {
    float2 grid = ceil(size / block);
    cell = min(floor(saturate(uv)*size/block),grid-1);
    return min((cell+0.5)*block,size-0.5)/size;
   }
   float3 QuantizeAtBits(float3 encoded, float bits, float offset)
   {
    float levels = exp2(bits)-1.0;
    float3 result = saturate(floor(encoded*levels+0.5+offset)/levels);
    #ifndef UNITY_COLORSPACE_GAMMA
    result = DecodePSX(result);
    #endif
    return result;
   }
   half4 Fragment(Varyings i):SV_Target
   {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float2 uv = i.texcoord;
    float2 size = max(float2(1,1), _ScaledScreenParams.xy);
    half4 original = SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_PointClamp,uv);
    float3 rgb = original.rgb;
    float2 cell = min(floor(saturate(uv)*size),size-1);
    float2 nextCell = cell;
    float gridBlend = 0;
    if (_Pixelation > 0.0001)
    {
     if (_PixelMode > 0.5)
     {
      float scale = clamp(_PixelScale,0,64);
      float baseBlock = floor(scale)+1.0;
      gridBlend = frac(scale);
      float2 uv0 = PixelGridUV(uv,size,baseBlock,cell);
      float3 first = baseBlock <= 1.0 ? original.rgb : SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_PointClamp,uv0).rgb;
      nextCell = cell;
      if (gridBlend > 0.0001)
      {
       float2 uv1 = PixelGridUV(uv,size,baseBlock+1.0,nextCell);
       float3 second = SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_PointClamp,uv1).rgb;
       first = lerp(first,second,gridBlend);
      }
      rgb = lerp(rgb,first,saturate(_Pixelation));
     }
     else if (_Pixels > 0.5)
     {
      float h = min(round(_Pixels),size.y);
      float2 grid = max(float2(1,1),round(float2(h*size.x/size.y,h)));
      cell = min(floor(saturate(uv)*grid),grid-1);
      nextCell = cell;
      if (h < size.y)
      {
       float3 pixel = SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_PointClamp,(cell+0.5)/grid).rgb;
       rgb = lerp(rgb,pixel,saturate(_Pixelation));
      }
     }
    }
    if (_Quantization > 0.0001)
    {
     float bits = clamp(_Bits,1,8);
     float lo = floor(bits);
     float hi = min(lo+1.0,8.0);
     float3 encoded = saturate(rgb);
     #ifndef UNITY_COLORSPACE_GAMMA
     encoded = EncodePSX(encoded);
     #endif
     float offset = 0;
     if (_Dither > 0.0001)
     {
      float patternScale = max(1,round(_DitherScale));
      float a = Threshold(floor(cell/patternScale),round(_DitherPattern));
      float b = a;
      if (gridBlend > 0.0001) b = Threshold(floor(nextCell/patternScale),round(_DitherPattern));
      offset = lerp(a,b,gridBlend)*saturate(_Dither);
     }
     float3 quantized = QuantizeAtBits(encoded,lo,offset);
     if (frac(bits) > 0.0001)
      quantized = lerp(quantized,QuantizeAtBits(encoded,hi,offset),frac(bits));
     rgb = lerp(rgb,quantized,saturate(_Quantization));
    }
    return half4(lerp(original.rgb,rgb,saturate(_Strength)),original.a);
   }
   ENDHLSL
  }
  Pass
  {
   Name "RetroFog"
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment FogFragment
   #pragma target 3.5
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
   #include "PSXEnvironmentLighting.hlsl"
   // Bound explicitly from the current graph pass, not a global camera texture.
   TEXTURE2D_X_FLOAT(_PSXFogDepth);
   TEXTURE2D_X_FLOAT(_PSXFogWaterDepth);
   float4 _FogDistances, _FogHeight, _FogColor, _FogOptions;
   float4 _PSXFogAdvanced, _PSXFogNoise, _PSXGroundFogColor, _PSXLocalFogSettings;
   float4 _PSXLocalSpheres[8], _PSXLocalColors[8], _PSXLocalParams[8];
   float PSXFogModulation(float3 p)
   {
    if (_PSXFogNoise.y <= .0001) return 1.0;
    float3 q=p*max(.001,_PSXFogNoise.z);
    q.x += _Time.y*_PSXFogNoise.w;
    q.z += _Time.y*_PSXFogNoise.w*.47;
    float n = .5 + .25*sin(q.x*1.7+sin(q.z)) + .25*sin(q.z*2.1+q.y*.8+sin(q.x));
    return lerp(1.0, saturate(n), saturate(_PSXFogNoise.y));
   }
   float PSXGroundPath(float3 origin,float3 dir,float limit,out float midpoint)
   {
    float top=_PSXFogAdvanced.w, bottom=top-max(.01,_PSXFogNoise.x);
    float a=0,b=limit;
    if(abs(dir.y)<.00001) { if(origin.y<bottom || origin.y>top){midpoint=0;return 0;} }
    else {
     float u=(bottom-origin.y)/dir.y,v=(top-origin.y)/dir.y;
     a=max(a,min(u,v));b=min(b,max(u,v));
    }
    midpoint=(a+b)*.5;
    return max(0,b-a);
   }
   half4 FogFragment(Varyings i):SV_Target
   {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    half4 src = SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_PointClamp,i.texcoord);
    float2 uv = i.positionCS.xy / max(float2(1,1),_ScaledScreenParams.xy);
    float raw = SAMPLE_TEXTURE2D_X(_PSXFogDepth,sampler_PointClamp,uv).r;
    // Zero means no water; actual raster device depth is encoded as 1 + raw.
    bool water = false;
    if (_FogOptions.z > 0.5)
    {
     float surface = SAMPLE_TEXTURE2D_X(_PSXFogWaterDepth,sampler_PointClamp,uv).r;
     water = surface >= 0.99;
     if (water) raw = saturate(surface-1.0);
    }
    #if UNITY_REVERSED_Z
    float deviceDepth = raw;
    float ortho01 = 1.0-raw;
    bool sky = !water && raw <= 0.0;
    #else
    float deviceDepth = lerp(UNITY_NEAR_CLIP_VALUE,1.0,raw);
    float ortho01 = raw;
    bool sky = !water && raw >= 1.0;
    #endif
    // Eye-space depth is independent of the reconstruction of world height.
    // Perspective and orthographic Scene cameras require different conversions.
    float eye = unity_OrthoParams.w > 0.5
      ? lerp(_ProjectionParams.y,_ProjectionParams.z,ortho01)
      : LinearEyeDepth(raw,_ZBufferParams);
    if (_FogOptions.y > 0.5)
    {
     // Reserve pure white for the cleared depth / sky, even beyond End Distance.
     float preview = sky ? 1.0 : 0.85 * saturate(eye/max(0.01,_FogDistances.y));
     return half4(preview,preview,preview,src.a);
    }
    float distanceRamp = saturate((eye-_FogDistances.x)/max(0.01,_FogDistances.y-_FogDistances.x));
    float fog = sky ? saturate(_FogOptions.x) : distanceRamp;
    // At full sky fog, the far geometry must converge to the same fog color.
    float horizonMatch = saturate(_FogOptions.w)*saturate(_FogOptions.x);
    float horizonWeight = horizonMatch*smoothstep(.75,1.0,distanceRamp);
    if (!sky && _PSXFogAdvanced.x > .0001)
    {
     float k=max(.01,_PSXFogAdvanced.y);
     float curved=(1.0-exp(-k*fog))/max(.0001,1.0-exp(-k));
     fog=lerp(fog,curved,saturate(_PSXFogAdvanced.x));
    }
    if (!sky && _FogHeight.z > 0.0001)
    {
     float3 world = ComputeWorldSpacePosition(uv,deviceDepth,UNITY_MATRIX_I_VP);
     float heightFactor = exp(-max(0,world.y-_FogHeight.x)/max(0.01,_FogHeight.y));
     fog *= lerp(1.0,heightFactor,saturate(_FogHeight.z));
    }
    float noise = frac(52.9829189*frac(dot(floor(i.positionCS.xy),float2(.06711056,.00583715))))-.5;
    fog = saturate(fog+noise*_FogDistances.w*.08*fog*(1-fog));
    float master=saturate(_FogDistances.z);
    // Keep the original output path exactly when the new controls are disabled.
    if (_PSXFogAdvanced.z <= .0001 && _PSXLocalFogSettings.z < .5 && _PSXFogNoise.y <= .0001)
     return half4(lerp(src.rgb,PSXEnvironmentFogColor(_FogColor.rgb),(sky?fog:lerp(fog,1.0,horizonWeight))*master),src.a);
    // Use the same validated surface depth (including transparent PSX water).
    // Reconstruct a near and a finite far point for both camera projections.
    #if UNITY_REVERSED_Z
    float nearDevice=1.0, farDevice=.5;
    #else
    float nearDevice=UNITY_NEAR_CLIP_VALUE, farDevice=lerp(UNITY_NEAR_CLIP_VALUE,1.0,.5);
    #endif
    float3 nearWorld=ComputeWorldSpacePosition(uv,nearDevice,UNITY_MATRIX_I_VP);
    float3 endWorld=ComputeWorldSpacePosition(uv,sky?farDevice:deviceDepth,UNITY_MATRIX_I_VP);
    float3 origin=unity_OrthoParams.w>.5?nearWorld:GetCameraPositionWS();
    float3 delta=endWorld-origin;
    float rayLength=length(delta);
    float3 ray=delta/max(.0001,rayLength);
    // Mid-depth is numerically stable for sky direction; the actual range is the camera far plane.
    float eyeRate=max(.0001,abs(mul((float3x3)UNITY_MATRIX_V,ray).z));
    float originEye=unity_OrthoParams.w>.5?_ProjectionParams.y:0.0;
    if(sky) rayLength=max(0.0,_ProjectionParams.z-originEye)/eyeRate;
    float limit=min(rayLength,max(1.0,_PSXLocalFogSettings.y));
    // When distance fog is fully opaque, cap the advanced integration consistently
    // for sky and distant surfaces to avoid revealing their boundary.
    float fogLimit=max(0.0,_FogDistances.y-originEye)/eyeRate;
    float baseLimit=lerp(limit,min(limit,fogLimit),horizonMatch*master);
    if(!sky && _PSXFogNoise.y>.0001) fog*=PSXFogModulation(origin+ray*baseLimit*.5);
    if(!sky) fog=lerp(fog,1.0,horizonWeight);
    float3 result=lerp(src.rgb,PSXEnvironmentFogColor(_FogColor.rgb),fog*master);
    if(_PSXFogAdvanced.z>.0001){
     float mid;float path=PSXGroundPath(origin,ray,baseLimit,mid);
     if(path>0){
      float3 p=origin+ray*mid;
      float heightWeight=saturate((_PSXFogAdvanced.w-p.y)/max(.01,_PSXFogNoise.x));
      float amount=1.0-exp(-path*_PSXFogAdvanced.z*heightWeight*PSXFogModulation(p));
      result=lerp(result,PSXEnvironmentFogColor(_PSXGroundFogColor.rgb),saturate(amount)*master);
     }
    }
    [loop] for(int z=0;z<min(8,(int)_PSXLocalFogSettings.z);z++){
     float4 sphere=_PSXLocalSpheres[z];
     float3 offset=origin-sphere.xyz;
     float b=dot(offset,ray), c=dot(offset,offset)-sphere.w*sphere.w;
     float h=b*b-c;
     if(h<=0)continue;
     float root=sqrt(h), a=max(0,-b-root), e=min(baseLimit,-b+root);
     if(e<=a)continue;
     float3 p=origin+ray*((a+e)*.5);
     float edge=saturate((1.0-length(p-sphere.xyz)/sphere.w)/max(.01,_PSXLocalParams[z].y));
     float amount=1.0-exp(-(e-a)*_PSXLocalParams[z].x*edge*PSXFogModulation(p));
     result=lerp(result,PSXEnvironmentFogColor(_PSXLocalColors[z].rgb),saturate(amount)*saturate(_PSXLocalFogSettings.x));
    }
    return half4(result,src.a);
   }
   ENDHLSL
  }
  Pass
  {
   Name "RetroStyle"
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment StyleFragment
   #pragma target 3.5
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
   float4 _StyleBloom, _StyleVignette, _StyleRGBSplit, _StyleBleach, _StyleVignetteColor;
   float3 ReadStyle(float2 uv) { return SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_LinearClamp,saturate(uv)).rgb; }
   float3 BrightStyle(float3 c) { return c * max(0,1-_StyleBloom.y/max(max(c.r,max(c.g,c.b)),0.0001)); }
   half4 StyleFragment(Varyings i):SV_Target
   {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float2 uv=i.texcoord;
    float2 texel=1/max(float2(1,1),_ScaledScreenParams.xy);
    half4 src=SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_LinearClamp,uv);
    float3 c=src.rgb;
    if (_StyleRGBSplit.x>0.0001) {
     float angle=radians(_StyleRGBSplit.z);
     float2 shift=float2(cos(angle),sin(angle))*texel*_StyleRGBSplit.y;
     float3 plus=ReadStyle(uv+shift), minus=ReadStyle(uv-shift);
     float3 split=float3(plus.r,c.g,minus.b);
     if (_StyleRGBSplit.w>1.5) split=float3(plus.r,minus.g,plus.b);
     else if (_StyleRGBSplit.w>0.5) split=float3(plus.r,minus.g,minus.b);
     c=lerp(c,split,_StyleRGBSplit.x);
    }
    if (_StyleBloom.x>0.0001) {
     float3 glow=BrightStyle(src.rgb)*2;
     UNITY_BRANCH if (_StyleBloom.w>0.5) {
      [unroll] for(int k=0;k<8;k++) {
       float a=k*0.78539816;
       float2 d=float2(cos(a),sin(a))*texel*_StyleBloom.z*.75;
       glow+=BrightStyle(ReadStyle(uv+d));
      }
      c+=glow*(_StyleBloom.x/10.0);
     } else {
      [unroll] for(int k=0;k<8;k++) {
       float a=k*0.78539816;
       float2 d=float2(cos(a),sin(a))*texel*_StyleBloom.z;
       glow+=BrightStyle(ReadStyle(uv+d))+BrightStyle(ReadStyle(uv+d*0.5));
      }
      c+=glow*(_StyleBloom.x/18.0);
     }
    }
    if (_StyleBleach.x>0.0001) {
     float l=dot(c,float3(.2126,.7152,.0722));
     float3 muted=lerp(c,l.xxx,_StyleBleach.z);
     c=lerp(c,max(0,(muted-.5)*_StyleBleach.y+.5),_StyleBleach.x);
    }
    if (_StyleVignette.x>0.0001) {
     float dist=length((uv-.5)*2);
     float mask=smoothstep(_StyleVignette.y,_StyleVignette.y+_StyleVignette.z,dist);
     c=lerp(c,_StyleVignetteColor.rgb,mask*_StyleVignette.x);
    }
    return half4(c,src.a);
   }
   ENDHLSL
  }
  Pass
  {
   Name "CRTAnalog"
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment AnalogFragment
   #pragma target 3.5
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
   float4 _CRT, _CRTDisplay, _StyleGrain;
   float _CRTBrightness;
   float3 AnalogRead(float2 uv) { return SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_LinearClamp,saturate(uv)).rgb; }
   half4 AnalogFragment(Varyings i):SV_Target
   {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float2 uv=i.texcoord;
    half4 src=SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_LinearClamp,uv);
    float3 c=src.rgb;
    if (_CRT.x>0.0001) {
     float2 p=uv*2-1;
     float2 warped=p*(1+_CRT.w*dot(p,p))*.5+.5;
     float3 display=src.rgb;
     UNITY_BRANCH if (_CRT.w != 0) display=AnalogRead(warped);
     if (_CRTDisplay.z>0.0001) {
      float2 shift=p*_CRTDisplay.z/max(float2(1,1),_ScaledScreenParams.xy);
      display.r=AnalogRead(warped+shift).r;
      display.b=AnalogRead(warped-shift).b;
     }
     float phase=warped.y*_CRT.z;
     float wave=.5+.5*cos(phase*6.2831853);
     float aa=saturate(1-fwidth(phase));
     display*=1-_CRT.y*lerp(.5,wave,aa);
     float stripe=frac(i.positionCS.x/max(3,_CRTDisplay.y));
     float3 mask=float3(1-_CRTDisplay.x,1-_CRTDisplay.x,1-_CRTDisplay.x);
     if(stripe<.333333) mask.r=1; else if(stripe<.666667) mask.g=1; else mask.b=1;
     display*=mask;
     display*= _CRTBrightness*(1-_CRTDisplay.w*(.5+.5*sin(_Time.y*6.2831853*7)));
     if(any(warped<0)||any(warped>1)) display=0;
     c=lerp(c,display,_CRT.x);
    }
    if (_StyleGrain.x>0.0001) {
     float size=max(1,_StyleGrain.y);
     float2 cell=floor(i.positionCS.xy/size);
     float frame=floor(_Time.y*_StyleGrain.z);
     float noise=frac(52.9829189*frac(dot(cell+frame*float2(13.7,7.3),float2(.06711056,.00583715))))-.5;
     c=max(0,c+noise*_StyleGrain.x*.35*min(1,_StyleGrain.y));
    }
    return half4(c,src.a);
   }
   ENDHLSL
  }
  Pass
  {
   Name "VHSSignal"
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment VHSFragment
   #pragma target 3.5
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
   float4 _VHS, _VHSColor, _VHSNoise;
   float _VHSSpeed;
   float VHSHash(float2 p) { return frac(52.9829189*frac(dot(p,float2(.06711056,.00583715)))); }
   float3 VHSRead(float2 uv) { return SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_LinearClamp,saturate(uv)).rgb; }
   float VHSLuma(float3 c) { return dot(c,float3(.299,.587,.114)); }
   half4 VHSFragment(Varyings i):SV_Target
   {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float2 uv=i.texcoord;
    half4 src=SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_LinearClamp,uv);
    float t=_Time.y*_VHSSpeed;
    float frame=floor(t*30);
    float row=floor(i.positionCS.y);
    float2 texel=1/max(float2(1,1),_ScaledScreenParams.xy);
    float bandCenter=frac(t*_VHS.w+.35);
    float bandDist=abs(frac(uv.y-bandCenter+.5)-.5);
    float band=1-smoothstep(0,max(.001,_VHSColor.w),bandDist);
    float jitter=(VHSHash(float2(row,frame))-.5)*_VHS.y*12*texel.x;
    float tracking=band*_VHS.z*(sin(row*.4+t*23)*.035+.025);
    float block=floor(uv.y*24);
    float glitch=step(1-_VHSNoise.z*.15,VHSHash(float2(block,frame+31)))*step(.0001,_VHSNoise.z);
    float2 warped=uv+float2(jitter+tracking+glitch*(VHSHash(float2(block,frame+91))-.5)*.16,0);
    float3 c=src.rgb;
    UNITY_BRANCH if (_VHS.y != 0 || _VHS.z != 0 || _VHSNoise.z != 0) c=VHSRead(warped);
    if (_VHSColor.x>.0001 && _VHSColor.y>.0001) {
     float2 d=float2(texel.x*_VHSColor.y,0);
     float3 a=VHSRead(warped-d), b=VHSRead(warped+d);
     float3 chroma=((a-VHSLuma(a))+(b-VHSLuma(b)))*.5;
     c=lerp(c,VHSLuma(c)+chroma,_VHSColor.x);
    }
    c=lerp(c,VHSLuma(c).xxx,_VHSColor.z);
    float noise=VHSHash(floor(i.positionCS.xy)+float2(frame*17,frame*7))-.5;
    c+=noise*_VHSNoise.x*.28;
    c+=noise*band*_VHS.z*.22;
    float dropout=step(1-_VHSNoise.y*.035,VHSHash(float2(row,frame+57)))*step(.0001,_VHSNoise.y);
    float segment=step(.65,VHSHash(float2(floor(uv.x*12),row+frame)));
    c=lerp(c,float3(.85,.85,.85),dropout*segment*.8);
    c*=1+(VHSHash(float2(frame,17))-.5)*_VHSNoise.w*.35;
    return half4(lerp(src.rgb,max(0,c),_VHS.x),src.a);
   }
   ENDHLSL
  }
  // Appended: existing pass indices (0-4) remain unchanged.
  Pass
  {
   Name "WaterDepthCapture"
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment CaptureWaterDepth
   #pragma target 3.5
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
   TEXTURE2D_X_FLOAT(_PSXWaterDepthSource);
   float _PSXWaterCaptureValid;
   float CaptureWaterDepth(Varyings i):SV_Target
   {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    if(_PSXWaterCaptureValid<.5) return 0.0;
    float raw=LOAD_TEXTURE2D_X(_PSXWaterDepthSource,uint2(i.positionCS.xy)).r;
    #if UNITY_REVERSED_Z
      if(raw<=0.0) return -2.0;
      float ortho01=1.0-raw;
    #else
      if(raw>=1.0) return -2.0;
      float ortho01=raw;
    #endif
    float eye=unity_OrthoParams.w>.5 ? lerp(_ProjectionParams.y,_ProjectionParams.z,ortho01) : LinearEyeDepth(raw,_ZBufferParams);
    // Positive values >=2 encode geometry; -2 means sky; 0 means missing capture.
    return eye+2.0;
   }
   ENDHLSL
  }
  Pass
  {
   Name "ScreenEffects"
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment ScreenEffectsFragment
   #pragma target 3.5
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
   TEXTURE2D(_DamageTexture); SAMPLER(sampler_DamageTexture);
   float4 _MosaicSettings, _MosaicColor, _WobbleSettings, _DamageSettings, _DamageColor, _DamageTextureSettings;

   float PSXScreenHash(float2 p)
   {
    return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);
   }

   half4 ScreenEffectsFragment(Varyings i):SV_Target
   {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float2 uv=i.texcoord;
    float2 screenSize=max(float2(1,1),_ScaledScreenParams.xy);

    // Wobble is evaluated in normalized screen coordinates, so its amplitude
    // remains consistent across aspect ratios and render resolutions.
    if(_WobbleSettings.x>.0001)
    {
     float t=_Time.y*_WobbleSettings.y;
     float f=max(1,_WobbleSettings.z);
     float a=_WobbleSettings.x*.028;
     float waveX=sin(uv.y*f+t)+.42*sin(uv.y*f*.47-t*1.31);
     float waveY=sin(uv.x*f*.78-t*1.17)+.28*sin(uv.x*f*1.63+t*.73);
     uv=saturate(uv+float2(waveX,waveY)*a);
    }

    half4 src=SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_LinearClamp,uv);
    float3 rgb=src.rgb;

    // Square mosaic samples one color per tile. Circular mode uses the same
    // sampled tile color but masks it into round dots with a controllable gap.
    if(_MosaicSettings.x>.0001)
    {
     float2 grid=max(float2(1,1),floor(screenSize/max(2,_MosaicSettings.y)));
     float2 cell=min(floor(saturate(uv)*grid),grid-1);
     float2 local=frac(saturate(uv)*grid)-.5;
     float3 tile=SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_PointClamp,(cell+.5)/grid).rgb;
     if(_MosaicSettings.z>.5)
     {
      float radius=length(local);
      float edge=max(.015,_MosaicSettings.w*.08);
      float dotMask=1-smoothstep(.5-_MosaicSettings.w-edge,.5-_MosaicSettings.w+edge,radius);
      tile=lerp(_MosaicColor.rgb,tile,dotMask);
     }
     rgb=lerp(rgb,tile,saturate(_MosaicSettings.x));
    }

    // The built-in damage pattern is a blocky border mask. A grayscale texture
    // can replace or blend with it for a custom blood/damage graphic.
    if(_DamageSettings.x>.0001)
    {
     float2 damageGrid=max(float2(1,1),round(_DamageTextureSettings.z));
     float2 damageCell=floor(uv*damageGrid);
     float2 edgeUV=min(uv,1-uv);
     float edge=min(edgeUV.x,edgeUV.y);
     float border=1-smoothstep(.025,.34,edge);
     float noise=PSXScreenHash(damageCell+floor(_Time.y*2.0));
     float procedural=saturate(border*(.62+.38*noise));
     float mask=procedural;
     if(_DamageSettings.w>.5)
     {
      float textureMask=SAMPLE_TEXTURE2D(_DamageTexture,sampler_LinearClamp,uv*max(.001,_DamageTextureSettings.y)).r;
      mask=lerp(procedural,textureMask,saturate(_DamageTextureSettings.x));
     }
     float pulse=(_DamageSettings.z>.5 && _DamageSettings.y>.0001) ? (.25+.75*(.5+.5*sin(_Time.y*_DamageSettings.y*6.2831853))) : 1.0;
     float amount=saturate(_DamageSettings.x*pulse*mask*_DamageColor.a);
     rgb=lerp(rgb,_DamageColor.rgb,amount);
    }

    return half4(rgb,src.a);
   }
   ENDHLSL
  }

 }
 FallBack Off
}
