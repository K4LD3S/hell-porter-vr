using UnityEngine.Scripting.APIUpdating;
using UnityEngine;
namespace EB.PSXFramework
{
    [DisallowMultipleComponent, AddComponentMenu("PSX Ultimate Framework/Media/Application Framerate")]
    [MovedFrom("PSXFramework")]
    public sealed class PSXApplicationFramerate:MonoBehaviour
    {
        [Header("Frame pacing")]
        [Tooltip("Requested application frames per second; hardware and platform can impose other limits.")]
        [Range(1,240)] public int targetFPS=30;
        [Tooltip("Disable VSync so Application.targetFrameRate controls desktop frame pacing.")] public bool overrideVSync=true;
        static PSXApplicationFramerate owner;
        int oldFPS,oldVSync,lastFPS,lastVSync;
        bool owns,changedVSync;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetOwner()
        {
            owner=null;
        }
        void OnEnable()
        {
            if(!Application.isPlaying)return;
            if(owner!=null&&owner!=this)
            {
                Debug.LogWarning("PSX: only one Application Framerate controller may be active.",this);
                return;
            }
            owner=this;
            owns=true;
            oldFPS=Application.targetFrameRate;
            oldVSync=QualitySettings.vSyncCount;
            changedVSync=false;
            Apply();
        }
        void Update()
        {
            if(owns)Apply();
        }
        void Apply()
        {
            lastFPS=Mathf.Clamp(targetFPS,1,240);
            if(Application.targetFrameRate!=lastFPS)Application.targetFrameRate=lastFPS;
            if(overrideVSync)
            {
                lastVSync=0;
                if(QualitySettings.vSyncCount!=0)QualitySettings.vSyncCount=0;
                changedVSync=true;
            }
            else if(changedVSync)
            {
                if(QualitySettings.vSyncCount==lastVSync)QualitySettings.vSyncCount=oldVSync;
                changedVSync=false;
            }
        }
        void OnDisable()
        {
            if(!owns)return;
            if(Application.targetFrameRate==lastFPS)Application.targetFrameRate=oldFPS;
            if(changedVSync&&QualitySettings.vSyncCount==lastVSync)QualitySettings.vSyncCount=oldVSync;
            owns=false;
            if(owner==this)owner=null;
        }
    }
}
