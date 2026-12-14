using UnityEngine.Scripting.APIUpdating;
using UnityEngine;
using UnityEngine.Rendering;

namespace EB.PSXFramework {
    [DisallowMultipleComponent, AddComponentMenu("PSX Ultimate Framework/Sky Time")]
    [MovedFrom("PSXFramework")]
    public sealed class PSXSkyTime : MonoBehaviour {
        [Header("Sky")]
        [Tooltip("Assign a Procedural Sky material. The controller creates a private runtime copy.")]
        public Material skyMaterial;
        [Tooltip("Time of day on a 24-hour clock.")]
        [Range(0,24)] public float hour = 12;
        [Tooltip("Horizontal orientation of the sun and moon in degrees.")]
        [Range(0,360)] public float azimuth;
        [Header("Day and night cycle")]
        [Tooltip("Advance the day and night cycle automatically.")]
        public bool animateTime;
        [Tooltip("Real seconds for a complete simulated day.")]
        [Min(1)] public float dayLengthSeconds = 240;
        [Tooltip("Advance using real time instead of time affected by Time.timeScale.")]
        public bool useUnscaledTime;
        [Header("Optional directional light")]
        [Tooltip("Optional Directional Light representing the sun.")]
        public Light sunLight;
        [Tooltip("Allow the controller to change Directional Light rotation, color and intensity.")]
        public bool driveSunLight;
        [Tooltip("Directional Light intensity during the day.")]
        [Min(0)] public float dayIntensity = 1;
        [Tooltip("Directional Light intensity during the night.")]
        [Min(0)] public float nightIntensity = .04f;
        [Tooltip("Directional Light color during the day.")]
        public Color dayLightColor = new Color(1,.93f,.81f);
        [Tooltip("Directional Light color near sunrise and sunset.")]
        public Color twilightLightColor = new Color(1,.42f,.2f);
        [Tooltip("Directional Light color during the night.")]
        public Color nightLightColor = new Color(.43f,.55f,.85f);
        [Header("Environment lighting (PSX materials)")]
        [Tooltip("Global PSX material lighting influence from the sky cycle.")]
        [Range(0,1)] public float environmentInfluence=1;
        [Tooltip("Scale of environmental tint on lit materials.")]
        [Range(0,1)] public float litMaterialInfluence=.75f;
        [Tooltip("Scale of environmental tint on fog colors.")]
        [Range(0,1)] public float fogColorInfluence=1;
        [Tooltip("Global PSX material tint during the day.")]
        public Color dayEnvironmentTint=Color.white;
        [Tooltip("Global PSX material tint near dawn and dusk.")]
        public Color twilightEnvironmentTint=new Color(.75f,.48f,.32f);
        [Tooltip("Global PSX material tint at night.")]
        public Color nightEnvironmentTint=new Color(.12f,.17f,.28f);
        [Header("Optional Unity ambient (non-PSX materials)")]
        [Tooltip("Use a flat ambient color at runtime; does not rebake lighting or reflections.")]
        public bool driveUnityAmbient;
        [Tooltip("Unity ambient color during the day.")]
        public Color dayUnityAmbient=new Color(.55f,.57f,.60f);
        [Tooltip("Unity ambient color at night.")]
        public Color nightUnityAmbient=new Color(.035f,.045f,.075f);
        bool ambientCaptured; AmbientMode oldAmbientMode; Color oldAmbientColor;
        static readonly int DayTintId=Shader.PropertyToID("_PSXDayTint"), LitId=Shader.PropertyToID("_PSXDayLitInfluence"), FogId=Shader.PropertyToID("_PSXDayFogInfluence");
        static PSXSkyTime owner;
        public static PSXSkyTime ActiveController=>owner;
        static void ClearEnvironment(){Shader.SetGlobalVector(DayTintId,Vector4.zero);Shader.SetGlobalFloat(LitId,0);Shader.SetGlobalFloat(FogId,0);}
        Material previousSky, instance;
        Light capturedLight;
        Quaternion oldRotation;
        Color oldColor;
        float oldIntensity;
        static readonly int HourId=Shader.PropertyToID("_Hour"), AzimuthId=Shader.PropertyToID("_Azimuth");
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOwner(){owner=null;ClearEnvironment();}
        void OnEnable(){
            if(owner!=null && owner!=this){Debug.LogWarning("PSX Sky Time: only one controller can own RenderSettings.skybox.",this);return;}
            if(skyMaterial==null||!skyMaterial.HasProperty(HourId)||!skyMaterial.HasProperty(AzimuthId)){Debug.LogWarning("PSX Sky Time: assign a Procedural Sky material.",this);return;}
            owner=this;previousSky=RenderSettings.skybox;instance=new Material(skyMaterial){name="PSX Sky (runtime)"};RenderSettings.skybox=instance;Apply();
        }
        void Update(){
            if(owner!=this||instance==null)return;
            if(animateTime)hour=Mathf.Repeat(hour+(useUnscaledTime?Time.unscaledDeltaTime:Time.deltaTime)*24/Mathf.Max(1,dayLengthSeconds),24);
            Apply();
        }
        void Apply(){
            instance.SetFloat(HourId,Mathf.Repeat(hour,24));instance.SetFloat(AzimuthId,azimuth);
            Light next=driveSunLight&&sunLight!=null&&sunLight.type==LightType.Directional?sunLight:null;
            if(capturedLight!=next){RestoreLight();capturedLight=next;if(next!=null){oldRotation=next.transform.rotation;oldColor=next.color;oldIntensity=next.intensity;}}
            float angle=(hour-6)*Mathf.PI/12, az=azimuth*Mathf.Deg2Rad;
            var direction=new Vector3(Mathf.Cos(angle)*Mathf.Cos(az),Mathf.Sin(angle),Mathf.Cos(angle)*Mathf.Sin(az));
            float day=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.16f,.2f,direction.y));
            float dusk=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.02f,.33f,Mathf.Abs(direction.y)));
            Color tint=Color.Lerp(nightEnvironmentTint,Color.Lerp(dayEnvironmentTint,twilightEnvironmentTint,dusk),day);
            Shader.SetGlobalVector(DayTintId,new Vector4(tint.r,tint.g,tint.b,Mathf.Clamp01(environmentInfluence)));
            Shader.SetGlobalFloat(LitId,Mathf.Clamp01(litMaterialInfluence));Shader.SetGlobalFloat(FogId,Mathf.Clamp01(fogColorInfluence));
            if(driveUnityAmbient){
                if(!ambientCaptured){oldAmbientMode=RenderSettings.ambientMode;oldAmbientColor=RenderSettings.ambientLight;ambientCaptured=true;}
                RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=Color.Lerp(nightUnityAmbient,dayUnityAmbient,day)*PSXWeatherManager.DirectionalBrightness;
            } else RestoreAmbient();
            if(capturedLight==null)return;
            Vector3 activeDirection=direction.y>=0?direction:-direction;
            capturedLight.transform.rotation=Quaternion.LookRotation(-activeDirection,Mathf.Abs(activeDirection.y)>.99f?Vector3.forward:Vector3.up);
            capturedLight.color=Color.Lerp(nightLightColor,Color.Lerp(dayLightColor,twilightLightColor,dusk),day);
            // Fade to zero at the horizon before switching from sun to moon direction.
            float elevation=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.15f,Mathf.Abs(direction.y)));
            capturedLight.intensity=Mathf.Max(elevation*(direction.y>=0?dayIntensity:nightIntensity)*PSXWeatherManager.DirectionalBrightness, PSXWeatherManager.DirectionalFlash*1.3f);
        }
        void RestoreAmbient(){if(ambientCaptured){RenderSettings.ambientMode=oldAmbientMode;RenderSettings.ambientLight=oldAmbientColor;ambientCaptured=false;}}
        void RestoreLight(){if(capturedLight!=null){capturedLight.transform.rotation=oldRotation;capturedLight.color=oldColor;capturedLight.intensity=oldIntensity;}capturedLight=null;}
        void OnDisable(){
            if(owner!=this)return;
            ClearEnvironment();RestoreAmbient();RestoreLight();if(RenderSettings.skybox==instance)RenderSettings.skybox=previousSky;
            if(instance!=null)Destroy(instance);instance=null;previousSky=null;owner=null;
        }
    }
}
