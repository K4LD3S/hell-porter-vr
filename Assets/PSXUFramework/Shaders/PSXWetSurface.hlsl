#ifndef PSX_WET_SURFACE_INCLUDED
#define PSX_WET_SURFACE_INCLUDED
// Global is deliberately not a material property; each material opts in independently.
float _PSXGlobalWetness;
float PSXWetAmount(float localWet, float globalInfluence, float mask) {
 return saturate(1-(1-saturate(localWet))*(1-saturate(_PSXGlobalWetness*globalInfluence)))*saturate(mask);
}
float3 PSXWetHighlight(float3 world, float3 n, Light light, float amount, float3 tint, float gloss, float sharpness, float steps) {
 if(amount<=.0001 || gloss<=.0001) return 0;
 float3 v=GetWorldSpaceNormalizeViewDir(world);
 float3 h=SafeNormalize(v+light.direction);
 float spec=pow(saturate(dot(n,h)),max(2,sharpness))*saturate(dot(n,light.direction));
 float rim=pow(1-saturate(dot(n,v)),4)*.18;
 float a=saturate(spec+rim);
 if(steps>=1) { float count=max(1,round(steps)); a=round(a*count)/count; }
 return tint*amount*gloss*(light.color*light.distanceAttenuation*light.shadowAttenuation*a);
}
#endif
