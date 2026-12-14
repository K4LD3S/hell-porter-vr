using UnityEngine.Scripting.APIUpdating;
using System.Collections.Generic;
using UnityEngine;
namespace EB.PSXFramework
{
    [ExecuteAlways, DisallowMultipleComponent, AddComponentMenu("PSX Ultimate Framework/Global Wetness")]
    [MovedFrom("PSXFramework")]
    public sealed class PSXGlobalWetness : MonoBehaviour
    {
        [Header("Wetness")]
        [Range(0,1), Tooltip("Target wetness. Only opted-in materials react.")] public float wetness;
        [Min(0), Tooltip("Seconds for a full 0 to 1 transition in Play Mode. Zero is immediate.")] public float transitionSeconds=2;
        [Header("Ownership")]
        [Tooltip("Highest priority wins. Equal priority: most recently enabled.")] public int priority;
        static readonly List<PSXGlobalWetness> controllers=new List<PSXGlobalWetness>();
        static readonly int WetId=Shader.PropertyToID("_PSXGlobalWetness");
        public static float CurrentWetness
        {
            get;
            private set;
        }
        public static PSXGlobalWetness ActiveController
        {
            get;
            private set;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetGlobals()
        {
            ActiveController=null;
            CurrentWetness=0;
            Shader.SetGlobalFloat(WetId,0);
        }
        void Register()
        {
            if(!controllers.Contains(this))controllers.Add(this);
        }
        void OnEnable()
        {
            Register();
            Publish(0);
        }
        void OnDisable()
        {
            controllers.Remove(this);
            Publish(0);
        }
        void Update()
        {
            Register();
            Publish(Time.deltaTime,this);
        }
        static void Publish(float dt,PSXGlobalWetness caller=null)
        {
            PSXGlobalWetness winner=null;
            for(int i=controllers.Count-1;i>=0;i--)
            {
                var c=controllers[i];
                if(c==null||!c.isActiveAndEnabled)
                {
                    controllers.RemoveAt(i);
                    continue;
                }
                if(winner==null||c.priority>winner.priority)winner=c;
            }
            bool changed=ActiveController!=winner;
            ActiveController=winner;
            if(winner==null)CurrentWetness=0;
            else if(!Application.isPlaying||winner.transitionSeconds<=0)CurrentWetness=Mathf.Clamp01(winner.wetness);
            else if(caller==winner)CurrentWetness=Mathf.MoveTowards(CurrentWetness,Mathf.Clamp01(winner.wetness),Mathf.Max(0,dt)/winner.transitionSeconds);
            else if(!changed)return;
            Shader.SetGlobalFloat(WetId,CurrentWetness);
        }
    }
}
