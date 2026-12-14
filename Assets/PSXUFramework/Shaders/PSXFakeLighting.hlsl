#ifndef PSX_FAKE_LIGHTING_INCLUDED
#define PSX_FAKE_LIGHTING_INCLUDED
#define PSX_MAX_FAKE_LIGHTS 8
float _PSXFakeLightCount;
float4 _PSXFakeLightPositionRange[PSX_MAX_FAKE_LIGHTS];
float4 _PSXFakeLightColor[PSX_MAX_FAKE_LIGHTS];
float4 _PSXFakeLightDirectionOuter[PSX_MAX_FAKE_LIGHTS];
float4 _PSXFakeLightOptions[PSX_MAX_FAKE_LIGHTS];
float3 PSXEvaluateFakeLights(float3 world, float3 normal, float influence)
{
    float3 sum=0;
    if(influence<=0.0001 || _PSXFakeLightCount<.5) return sum;
    int count=min((int)_PSXFakeLightCount,PSX_MAX_FAKE_LIGHTS);
    [loop] for(int j=0;j<count;j++) {
        float4 pr=_PSXFakeLightPositionRange[j];
        float3 delta=pr.xyz-world;
        float dist=length(delta);
        float attenuation=saturate(1-dist/max(.01,pr.w));
        float3 toLight=delta/max(.0001,dist);
        float4 col=_PSXFakeLightColor[j];
        float4 cone=_PSXFakeLightDirectionOuter[j];
        float4 opt=_PSXFakeLightOptions[j];
        if(opt.x>.5) {
            float angle=dot(-toLight,cone.xyz);
            attenuation*=smoothstep(cone.w,max(cone.w+.0001,opt.y),angle);
        }
        float lambert=lerp(saturate(dot(normal,toLight)),1,saturate(col.w));
        sum+=col.rgb*attenuation*attenuation*lambert;
    }
    return sum*saturate(influence);
}
#endif
