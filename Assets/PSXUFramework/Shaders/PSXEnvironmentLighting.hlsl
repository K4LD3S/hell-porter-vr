#ifndef PSX_ENVIRONMENT_LIGHTING_INCLUDED
#define PSX_ENVIRONMENT_LIGHTING_INCLUDED
// Globals default to zero, making every function an identity without a controller.
float4 _PSXDayTint; // rgb = tint, w = influence
float _PSXDayLitInfluence;
float _PSXDayFogInfluence;
float4 _PSXWeatherSky; // x = sky influence, y = cloud coverage, z = brightness, w = flash
float4 _PSXWeatherLighting; // x = influence, y = brightness, z = flash, w = fog influence
float PSXShadowFactor(float attenuation, float hardShadows, float threshold)
{
    float soft = saturate(attenuation);
    return hardShadows > 0.5 ? step(saturate(threshold), soft) : soft;
}
float3 PSXEnvironmentMultiplier(float lit, float fog)
{
 float dayWeight=saturate(_PSXDayTint.w)*lerp(1,saturate(_PSXDayLitInfluence),lit);
 dayWeight*=lerp(1,saturate(_PSXDayFogInfluence),fog);
 float3 tint=lerp(float3(1,1,1),max(0,_PSXDayTint.rgb),dayWeight);
 float weatherWeight=saturate(_PSXWeatherLighting.x)*lerp(1,saturate(_PSXWeatherLighting.w),fog);
 tint*=lerp(1,max(0,_PSXWeatherLighting.y),weatherWeight);
 float flash=saturate(_PSXWeatherLighting.z)*weatherWeight;
 return lerp(tint,max(tint,float3(1.4,1.5,1.7)),flash);
}
float3 PSXEnvironmentColor(float3 rgb,float lit,float influence)
{
 return rgb*lerp(float3(1,1,1),PSXEnvironmentMultiplier(lit,0),saturate(influence));
}
float3 PSXEnvironmentFogColor(float3 rgb){return rgb*PSXEnvironmentMultiplier(0,1);}
#endif
