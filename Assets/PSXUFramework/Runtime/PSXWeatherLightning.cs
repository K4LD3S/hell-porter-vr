using UnityEngine.Scripting.APIUpdating;
using UnityEngine;
namespace EB.PSXFramework
{
    [DisallowMultipleComponent,AddComponentMenu("PSX Ultimate Framework/Weather Lightning")]
    [MovedFrom("PSXFramework")]
    public sealed class PSXWeatherLightning : MonoBehaviour
    {
        [Header("Strike visuals")]
        [Tooltip("Optional transform used to position weather strikes; otherwise use camera or controller.")]
        public Transform reference;
        [Tooltip("Material used by the procedural lightning line.")]
        public Material boltMaterial;
        [Tooltip("Display the visible lightning bolt.")]
        public bool showBolt=true;
        [Tooltip("Optional environmental flash. Set zero for photosensitivity.")] [Range(0,1)] public float flashStrength=.25f;
        [Tooltip("Duration of the environmental flash in seconds.")]
        [Min(.05f)] public float flashSeconds=.45f;
        [Tooltip("Minimum time between strikes at full storm intensity.")]
        [Min(3)] public float minimumInterval=7;
        [Tooltip("Maximum time between strikes at full storm intensity.")]
        [Min(3)] public float maximumInterval=17;
        [Tooltip("Approximate horizontal distance to a generated strike.")]
        [Min(1)] public float strikeDistance=24;
        [Tooltip("Height of the starting point of the bolt.")]
        [Min(1)] public float strikeHeight=22;
        [Tooltip("Width of the lightning line.")]
        [Min(.01f)] public float boltWidth=.13f;
        [Tooltip("Number of segments in the generated bolt.")]
        [Range(4,24)] public int segments=11;
        [Header("Thunder")]
        [Tooltip("Play sound after a lightning strike.")]
        public bool playThunder=true;
        [Tooltip("Optional custom thunder sounds.")]
        public AudioClip[] thunderClips;
        [Tooltip("Synthesizes a short low-resolution rumble if no clip is supplied.")] public bool proceduralFallback=true;
        [Tooltip("Playback gain for thunder.")]
        [Range(0,1)] public float thunderVolume=.45f;
        [Tooltip("Delay in seconds, in addition to distance / 343. Set zero for distance-only delay.")] [Min(0)] public float additionalDelay=.4f;
        LineRenderer line;
        AudioSource audio;
        AudioClip generated,pending;
        float timer=-1,remaining,delay;
        Vector3[] points;
        Transform cachedCamera;
        float nextCameraCheck;
        public float Flash
        {
            get;
            private set;
        }
        internal float Tick(float amount,float dt)
        {
            if(!isActiveAndEnabled)return 0;
            if(pending!=null)
            {
                delay-=dt;
                if(delay<=0)
                {
                    if(playThunder&&audio!=null)audio.PlayOneShot(pending,Mathf.Clamp01(thunderVolume));
                    pending=null;
                }
            }
            if(amount>.05f)
            {
                if(timer<0)timer=NextInterval(amount);
                timer-=dt;
                if(timer<=0)
                {
                    Strike(amount);
                    timer=NextInterval(amount);
                }
            }
            else timer=-1;
            remaining=Mathf.Max(0,remaining-dt);
            float normalized=remaining/Mathf.Max(.05f,flashSeconds);
            Flash=Mathf.Clamp01(normalized*flashStrength);
            if(line!=null)line.enabled=showBolt&&boltMaterial!=null&&remaining>0;
            return Flash;
        }
        float NextInterval(float amount)=>Random.Range(Mathf.Max(3,minimumInterval),Mathf.Max(Mathf.Max(3,minimumInterval),maximumInterval))/Mathf.Max(.1f,amount);
        Transform Reference()
        {
            if(reference!=null)return reference;
            if(cachedCamera==null&&Time.unscaledTime>=nextCameraCheck)
            {
                var cam=Camera.main;
                cachedCamera=cam!=null?cam.transform:null;
                nextCameraCheck=Time.unscaledTime+1;
            }
            return cachedCamera!=null?cachedCamera:transform;
        }
        public void StrikeNow()
        {
            if(Application.isPlaying&&isActiveAndEnabled&&PSXWeatherManager.ActiveController!=null&&PSXWeatherManager.ActiveController.lightningController==this)
            {
                Strike(1);
                timer=NextInterval(1);
            }
        }
        void Strike(float amount)
        {
            var t=Reference();
            Vector3 forward=Vector3.ProjectOnPlane(t.forward,Vector3.up);
            if(forward.sqrMagnitude<.001f)forward=Vector3.forward;
            forward.Normalize();
            Vector3 dir=Quaternion.AngleAxis(Random.Range(-55f,55f),Vector3.up)*forward;
            Vector3 bottom=t.position+dir*Mathf.Max(1,strikeDistance);
            bottom.y=t.position.y-2;
            Vector3 top=bottom+Vector3.up*Mathf.Max(1,strikeHeight)+new Vector3(Random.Range(-4f,4f),0,Random.Range(-4f,4f));
            if(showBolt&&boltMaterial!=null)
            {
                EnsureLine();
                int count=Mathf.Clamp(segments,4,24)+1;
                if(points==null||points.Length!=count)points=new Vector3[count];
                for(int i=0;i<count;i++)
                {
                    float u=i/(float)(count-1);
                    points[i]=Vector3.Lerp(top,bottom,u);
                    if(i>0&&i<count-1)points[i]+=new Vector3(Random.Range(-1.5f,1.5f),0,Random.Range(-1.5f,1.5f));
                }
                line.positionCount=count;
                line.SetPositions(points);
                line.widthMultiplier=Mathf.Max(.01f,boltWidth);
                line.sharedMaterial=boltMaterial;
                line.enabled=true;
            }
            remaining=Mathf.Max(.05f,flashSeconds);
            Flash=Mathf.Clamp01(flashStrength);
            if(playThunder)
            {
                EnsureAudio();
                AudioClip clip=null;
                if(thunderClips!=null&&thunderClips.Length>0)clip=thunderClips[Random.Range(0,thunderClips.Length)];
                if(clip==null&&proceduralFallback)
                {
                    if(generated==null)generated=GenerateThunder();
                    clip=generated;
                }
                pending=clip;
                delay=Mathf.Max(0,additionalDelay)+Vector3.Distance(t.position,bottom)/343f;
            }
        }
        void EnsureLine()
        {
            if(line!=null)return;
            var go=new GameObject("PSX Bolt (runtime)");
            go.transform.SetParent(transform,false);
            line=go.AddComponent<LineRenderer>();
            line.useWorldSpace=true;
            line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows=false;
            line.numCapVertices=0;
            line.numCornerVertices=0;
            line.enabled=false;
        }
        void EnsureAudio()
        {
            if(audio!=null)return;
            var go=new GameObject("PSX Thunder (runtime)");
            go.transform.SetParent(transform,false);
            audio=go.AddComponent<AudioSource>();
            audio.playOnAwake=false;
            audio.spatialBlend=0;
        }
        static AudioClip GenerateThunder()
        {
            const int rate=16000;
            var samples=new float[rate*3];
            var random=new System.Random(1729);
            float low=0,mid=0;
            for(int i=0;i<samples.Length;i++)
            {
                float t=i/(float)rate;
                float noise=(float)(random.NextDouble()*2-1);
                low+=.035f*(noise-low);
                mid+=.12f*(noise-mid);
                float attack=Mathf.Min(1,t*25);
                float envelope=attack*Mathf.Exp(-t*1.8f)*(1-t/3);
                samples[i]=Mathf.Clamp((low*2.2f+mid*.6f+noise*.15f*Mathf.Exp(-t*16))*envelope,-.85f,.85f);
            }
            var clip=AudioClip.Create("PSX procedural thunder",samples.Length,1,rate,false);
            clip.SetData(samples,0);
            return clip;
        }
        internal void StopWeather()
        {
            timer=-1;
            remaining=delay=Flash=0;
            pending=null;
            if(line!=null)line.enabled=false;
            if(audio!=null)audio.Stop();
        }
        void OnDisable()
        {
            StopWeather();
        }
        void OnDestroy()
        {
            if(generated!=null)Destroy(generated);
            if(line!=null)Destroy(line.gameObject);
            if(audio!=null)Destroy(audio.gameObject);
        }
    }
}
