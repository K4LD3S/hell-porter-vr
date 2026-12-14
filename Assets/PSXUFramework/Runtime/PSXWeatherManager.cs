using UnityEngine.Scripting.APIUpdating;
using System;
using UnityEngine;
using UnityEngine.Rendering;
namespace EB.PSXFramework
{
    [MovedFrom("PSXFramework")]
    public enum PSXWeatherPreset
    {
        Clear, Overcast, Rain, Storm, Snow, Custom
    }
    [MovedFrom("PSXFramework")]
    [Serializable] public struct PSXWeatherSettings
    {
        [Tooltip("Editable values for the Rain weather preset.")]
        [Range(0,1)] public float rain,snow,wetness,cloudCoverage;
        [Min(0)] public float windSpeed;
        [Range(0,1)] public float gusts,sceneBrightness,fogIntensity;
        [Min(0)] public float fogStart,fogEnd;
        [Range(0,1)] public float skyFog,lightning;
        public PSXWeatherSettings(float r,float s,float w,float c,float wind,float gust,float brightness,float fog,float start,float end,float sky,float strike)
        {
            rain=r;
            snow=s;
            wetness=w;
            cloudCoverage=c;
            windSpeed=wind;
            gusts=gust;
            sceneBrightness=brightness;
            fogIntensity=fog;
            fogStart=start;
            fogEnd=end;
            skyFog=sky;
            lightning=strike;
        }
        internal static PSXWeatherSettings Blend(PSXWeatherSettings a,PSXWeatherSettings b,float t)=>new PSXWeatherSettings(Mathf.Lerp(a.rain,b.rain,t),Mathf.Lerp(a.snow,b.snow,t),Mathf.Lerp(a.wetness,b.wetness,t),Mathf.Lerp(a.cloudCoverage,b.cloudCoverage,t),Mathf.Lerp(a.windSpeed,b.windSpeed,t),Mathf.Lerp(a.gusts,b.gusts,t),Mathf.Lerp(a.sceneBrightness,b.sceneBrightness,t),Mathf.Lerp(a.fogIntensity,b.fogIntensity,t),Mathf.Lerp(a.fogStart,b.fogStart,t),Mathf.Lerp(a.fogEnd,b.fogEnd,t),Mathf.Lerp(a.skyFog,b.skyFog,t),Mathf.Lerp(a.lightning,b.lightning,t));
        internal bool Same(PSXWeatherSettings b)=>rain==b.rain&&snow==b.snow&&wetness==b.wetness&&cloudCoverage==b.cloudCoverage&&windSpeed==b.windSpeed&&gusts==b.gusts&&sceneBrightness==b.sceneBrightness&&fogIntensity==b.fogIntensity&&fogStart==b.fogStart&&fogEnd==b.fogEnd&&skyFog==b.skyFog&&lightning==b.lightning;
    }
    [DefaultExecutionOrder(-20),DisallowMultipleComponent,AddComponentMenu("PSX Ultimate Framework/Weather Manager")]
    [MovedFrom("PSXFramework")]
    public sealed class PSXWeatherManager : MonoBehaviour
    {
        [Header("Weather")]
        [Tooltip("Choose a starting configuration; use Apply preset to restore the preset values where available.")]
        public PSXWeatherPreset preset=PSXWeatherPreset.Clear;
        [Tooltip("Duration of the weather transition in seconds.")]
        [Min(0)] public float transitionSeconds=5;
        [Tooltip("Advance using real time instead of time affected by Time.timeScale.")]
        public bool useUnscaledTime;
        [Tooltip("Optional automatic weather cycle, in the order listed.")] public bool autoCycle;
        [Tooltip("Time spent at each weather preset in automatic cycling.")]
        [Min(1)] public float holdSeconds=40;
        [Tooltip("Ordered list of weather presets used by Auto Cycle.")]
        public PSXWeatherPreset[] cycle=
        {
            PSXWeatherPreset.Clear,PSXWeatherPreset.Overcast,PSXWeatherPreset.Rain,PSXWeatherPreset.Storm
        };
        [Header("Editable presets")]
        [Tooltip("Editable values for the Clear weather preset.")]
        public PSXWeatherSettings clear=new PSXWeatherSettings(0,0,0,.18f,1,.12f,1,0,15,100,0,0);
        [Tooltip("Editable values for the Overcast weather preset.")]
        public PSXWeatherSettings overcast=new PSXWeatherSettings(0,0,0,.85f,2,.25f,.78f,.12f,12,75,.1f,0);
        [Tooltip("Editable values for the Rain weather preset.")]
        public PSXWeatherSettings rain=new PSXWeatherSettings(.75f,0,.8f,.93f,4,.45f,.62f,.32f,10,55,.25f,0);
        [Tooltip("Editable values for the Storm weather preset.")]
        public PSXWeatherSettings storm=new PSXWeatherSettings(1,0,1,1,7,.7f,.42f,.62f,5,35,.55f,1);
        [Tooltip("Editable values for the Snow weather preset.")]
        public PSXWeatherSettings snow=new PSXWeatherSettings(0,.85f,.15f,.82f,2,.35f,.8f,.65f,6,38,.55f,0);
        [Tooltip("Editable values for the Custom weather preset.")]
        public PSXWeatherSettings custom=new PSXWeatherSettings(0,0,0,.4f,2,.3f,1,0,15,100,0,0);
        [Header("Optional scene bindings")]
        [Tooltip("Optional rain and snow emitters controlled by weather.")]
        public PSXAtmosphericEmitter rainEmitter,snowEmitter;
        [Tooltip("Optional global wind controller controlled by weather.")]
        public PSXGlobalWind windController;
        [Tooltip("Optional global wetness controller controlled by weather.")]
        public PSXGlobalWetness wetnessController;
        [Tooltip("If false, keep the current sky material settings.")] public bool driveSky=true;
        [Tooltip("Amount of weather influence on the sky.")]
        [Range(0,1)] public float skyInfluence=1;
        [Tooltip("Amount of weather influence on PSX material illumination.")]
        [Range(0,1)] public float materialLightingInfluence=1;
        [Tooltip("Scale of environmental tint on fog colors.")]
        [Range(0,1)] public float fogColorInfluence=1;
        [Header("Optional weather fog (private runtime Volume)")]
        [Tooltip("Create and control a private runtime weather Fog Volume.")]
        public bool driveFog;
        [Tooltip("Priority of the weather Fog Volume.")]
        public float fogPriority=25;
        [Tooltip("Maximum contribution of the private weather Fog Volume.")]
        [Range(0,1)] public float fogWeight=1;
        [Tooltip("Fog tint; can differ from the global distance fog.")]
        public Color fogColor=new Color(.55f,.57f,.61f,1);
        [Tooltip("Optional thunder and bolt component. No lightning unless assigned.")] public PSXWeatherLightning lightningController;
        [Header("Runtime status (read only via API)")]
        [SerializeField] float transitionProgress=1;
        public PSXWeatherSettings Current
        {
            get;
            private set;
        }
        public float TransitionProgress=>transitionProgress;
        public static PSXWeatherManager ActiveController
        {
            get;
            private set;
        }
        public static float DirectionalBrightness
        {
            get;
            private set;
        }
        =1;
        public static float DirectionalFlash
        {
            get;
            private set;
        }
        static readonly int SkyId=Shader.PropertyToID("_PSXWeatherSky"), LightingId=Shader.PropertyToID("_PSXWeatherLighting");
        PSXWeatherSettings start,target;
        PSXWeatherPreset previousPreset;
        float elapsed,hold;
        int cycleIndex;
        PSXAtmosphericEmitter boundRain,boundSnow;
        PSXGlobalWind boundWind;
        PSXGlobalWetness boundWet;
        PSXWeatherLightning boundLightning;
        float oldRain,oldSnow,oldWind,oldGust,oldWet;
        GameObject fogObject;
        Volume fogVolume;
        VolumeProfile fogProfile;
        PSXFogVolume fog;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetGlobals()
        {
            ActiveController=null;
            ClearGlobals();
        }
        static void ClearGlobals()
        {
            Shader.SetGlobalVector(SkyId,Vector4.zero);
            Shader.SetGlobalVector(LightingId,Vector4.zero);
            DirectionalBrightness=1;
            DirectionalFlash=0;
        }
        public PSXWeatherSettings GetSettings(PSXWeatherPreset p)
        {
            switch(p)
            {
                case PSXWeatherPreset.Clear:return clear;
                case PSXWeatherPreset.Overcast:return overcast;
                case PSXWeatherPreset.Rain:return rain;
                case PSXWeatherPreset.Storm:return storm;
                case PSXWeatherPreset.Snow:return snow;
                default:return custom;
            }
        }
        public void SetWeather(PSXWeatherPreset next,bool immediate=false)
        {
            preset=next;
            if(ActiveController!=this)return;
            Begin(next);
            if(immediate)
            {
                Current=target;
                elapsed=Mathf.Max(0,transitionSeconds);
                transitionProgress=1;
                Apply(0);
            }
        }
        void Begin(PSXWeatherPreset next)
        {
            start=Current;
            target=GetSettings(next);
            previousPreset=next;
            elapsed=0;
            hold=0;
            transitionProgress=0;
        }
        void OnEnable()
        {
            if(ActiveController!=null&&ActiveController!=this)
            {
                Debug.LogWarning("PSX Weather: only one active manager is supported.",this);
                return;
            }
            ActiveController=this;
            Current=GetSettings(preset);
            start=target=Current;
            previousPreset=preset;
            elapsed=Mathf.Max(0,transitionSeconds);
            transitionProgress=1;
            hold=0;
            cycleIndex=-1;
            Bind();
            Apply(0);
        }
        void Bind()
        {
            // Restore old values on rebind, disable or scene unload. No asset is edited.
            if(boundRain!=rainEmitter)
            {
                if(boundRain!=null)
                {
                    boundRain.intensity=oldRain;
                }
                boundRain=rainEmitter;
                if(boundRain!=null)
                {
                    oldRain=boundRain.intensity;
                }
            }
            if(boundSnow!=snowEmitter)
            {
                if(boundSnow!=null)boundSnow.intensity=oldSnow;
                boundSnow=snowEmitter;
                if(boundSnow!=null)oldSnow=boundSnow.intensity;
            }
            if(boundWind!=windController)
            {
                if(boundWind!=null)
                {
                    boundWind.strength=oldWind;
                    boundWind.gustStrength=oldGust;
                }
                boundWind=windController;
                if(boundWind!=null)
                {
                    oldWind=boundWind.strength;
                    oldGust=boundWind.gustStrength;
                }
            }
            if(boundWet!=wetnessController)
            {
                if(boundWet!=null)boundWet.wetness=oldWet;
                boundWet=wetnessController;
                if(boundWet!=null)oldWet=boundWet.wetness;
            }
            if(boundLightning!=lightningController)
            {
                if(boundLightning!=null)boundLightning.StopWeather();
                boundLightning=lightningController;
            }
        }
        void Update()
        {
            if(ActiveController!=this)return;
            Bind();
            float dt=Mathf.Max(0,useUnscaledTime?Time.unscaledDeltaTime:Time.deltaTime);
            if(previousPreset!=preset||!target.Same(GetSettings(preset)))Begin(preset);
            elapsed+=dt;
            transitionProgress=transitionSeconds<=0?1:Mathf.Clamp01(elapsed/transitionSeconds);
            Current=PSXWeatherSettings.Blend(start,target,Mathf.SmoothStep(0,1,transitionProgress));
            if(transitionProgress>=1&&autoCycle&&cycle!=null&&cycle.Length>0)
            {
                hold+=dt;
                if(hold>=Mathf.Max(1,holdSeconds))
                {
                    int found=Array.IndexOf(cycle,preset);
                    cycleIndex=found>=0?(found+1)%cycle.Length:(cycleIndex+1)%cycle.Length;
                    SetWeather(cycle[cycleIndex]);
                }
            }
            Apply(dt);
        }
        void Apply(float dt)
        {
            var s=Current;
            if(boundRain!=null&&boundRain.preset==PSXAtmosphericPreset.Rain)boundRain.intensity=Mathf.Clamp01(s.rain);
            if(boundSnow!=null&&boundSnow!=boundRain&&boundSnow.preset==PSXAtmosphericPreset.Snow)boundSnow.intensity=Mathf.Clamp01(s.snow);
            if(boundWind!=null)
            {
                boundWind.strength=Mathf.Max(0,s.windSpeed);
                boundWind.gustStrength=Mathf.Clamp01(s.gusts);
            }
            if(boundWet!=null)boundWet.wetness=Mathf.Clamp01(s.wetness);
            float flash=boundLightning!=null&&boundLightning.isActiveAndEnabled?boundLightning.Tick(Mathf.Clamp01(s.lightning),dt):0;
            float brightness=Mathf.Clamp01(s.sceneBrightness);
            float sky=driveSky?Mathf.Clamp01(skyInfluence):0;
            float light=Mathf.Clamp01(materialLightingInfluence);
            Shader.SetGlobalVector(SkyId,new Vector4(sky,Mathf.Clamp01(s.cloudCoverage),brightness,flash));
            Shader.SetGlobalVector(LightingId,new Vector4(light,brightness,flash,Mathf.Clamp01(fogColorInfluence)));
            DirectionalBrightness=Mathf.Lerp(1,brightness,light);
            DirectionalFlash=flash*light;
            if(driveFog)
            {
                EnsureFog();
                if(fogVolume!=null)
                {
                    fogVolume.enabled=true;
                    fogObject.layer=gameObject.layer;
                    fogVolume.priority=fogPriority;
                    fogVolume.weight=Mathf.Clamp01(fogWeight);
                    fog.intensity.Override(Mathf.Clamp01(s.fogIntensity));
                    fog.startDistance.Override(Mathf.Max(0,s.fogStart));
                    fog.endDistance.Override(Mathf.Max(s.fogStart+.01f,s.fogEnd));
                    fog.skyFog.Override(Mathf.Clamp01(s.skyFog));
                    fog.fogColor.Override(fogColor);
                }
            }
            else if(fogVolume!=null)fogVolume.enabled=false;
        }
        void EnsureFog()
        {
            if(fogObject!=null)return;
            fogObject=new GameObject("PSX Weather Fog (runtime)");
            fogObject.transform.SetParent(transform,false);
            fogObject.layer=gameObject.layer;
            fogVolume=fogObject.AddComponent<Volume>();
            fogVolume.isGlobal=true;
            fogProfile=ScriptableObject.CreateInstance<VolumeProfile>();
            fogProfile.name="PSX Weather Fog (runtime)";
            fog=fogProfile.Add<PSXFogVolume>(false);
            fogVolume.profile=fogProfile;
        }
        void OnDisable()
        {
            if(ActiveController!=this)return;
            if(boundRain!=null)
            {
                boundRain.intensity=oldRain;
            }
            if(boundSnow!=null&&boundSnow!=boundRain)boundSnow.intensity=oldSnow;
            if(boundWind!=null)
            {
                boundWind.strength=oldWind;
                boundWind.gustStrength=oldGust;
            }
            if(boundWet!=null)boundWet.wetness=oldWet;
            if(boundLightning!=null)boundLightning.StopWeather();
            boundRain=null;
            boundSnow=null;
            boundWind=null;
            boundWet=null;
            boundLightning=null;
            if(fogVolume!=null)fogVolume.enabled=false;
            if(fogObject!=null)Destroy(fogObject);
            if(fog!=null)Destroy(fog);
            if(fogProfile!=null)Destroy(fogProfile);
            fogObject=null;
            fogVolume=null;
            fogProfile=null;
            fog=null;
            ClearGlobals();
            ActiveController=null;
        }
    }
}
