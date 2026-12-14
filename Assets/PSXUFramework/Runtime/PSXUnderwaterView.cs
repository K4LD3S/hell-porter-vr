using UnityEngine.Scripting.APIUpdating;
using UnityEngine;
using UnityEngine.Rendering;
#if UNITY_EDITOR
using UnityEditor;
#endif
namespace EB.PSXFramework
{
    [ExecuteAlways, DisallowMultipleComponent, AddComponentMenu("PSX Ultimate Framework/Liquids/Underwater View")]
    [MovedFrom("PSXFramework")]
    public sealed class PSXUnderwaterView : MonoBehaviour
    {
        [Header("Camera and liquid")]
        [Tooltip("Uses this transform if no camera is assigned.")] public Transform viewTarget;
        [Tooltip("Optional specific liquid; otherwise locate a suitable active region.")]
        public PSXLiquidVolume liquid;
        [Header("Dedicated volume")]
        [Tooltip("A separate global volume, not your normal post-processing profile. Its weight is animated while submerged.")]
        public Volume underwaterVolume;
        [Tooltip("Depth at which underwater Volume reaches its full weight.")]
        [Min(.01f)] public float fullEffectDepth=.6f;
        [Tooltip("Rate of change of the underwater effect weight.")]
        [Min(.01f)] public float transitionSpeed=4;
        [Tooltip("Maximum weight of the underwater Volume.")]
        [Range(0,1)] public float maxWeight=1;
        [Header("Editor Preview")]
        [Tooltip("Preview underwater effects when the Scene View camera moves below this liquid surface.")]
        public bool previewInSceneView = true;
        public bool IsUnderwater
        {
            get;
            private set;
        }
        public float Depth
        {
            get;
            private set;
        }
        Volume controlled;
        float originalWeight;
        void LateUpdate()
        {
            if(controlled!=underwaterVolume)
            {
                Restore();
                controlled=underwaterVolume;
                if(controlled!=null) originalWeight=controlled.weight;
            }
            if(controlled==null) return;
            Vector3 p=viewTarget!=null?viewTarget.position:transform.position;
            bool scenePreview=false;
#if UNITY_EDITOR
            if(!Application.isPlaying && previewInSceneView && SceneView.lastActiveSceneView!=null && SceneView.lastActiveSceneView.camera!=null)
            {
                p=SceneView.lastActiveSceneView.camera.transform.position;
                scenePreview=true;
            }
#endif
            if(!Application.isPlaying && !scenePreview)
            {
                controlled.weight=originalWeight;
                IsUnderwater=false;
                Depth=0;
                return;
            }
            float sampleTime=Time.time;
#if UNITY_EDITOR
            if(!Application.isPlaying) sampleTime=(float)EditorApplication.timeSinceStartup;
#endif
            float d=0;
            bool inside=liquid!=null?liquid.TrySample(p,sampleTime,0,out d):PSXLiquidVolume.TryFind(p,sampleTime,0,out _,out d);
            Depth=inside?Mathf.Max(0,d):0;
            IsUnderwater=inside&&Depth>0;
            float target=Mathf.Clamp01(Depth/Mathf.Max(.01f,fullEffectDepth))*Mathf.Clamp01(maxWeight);
            if(Application.isPlaying) controlled.weight=Mathf.MoveTowards(controlled.weight,target,Mathf.Max(.01f,transitionSpeed)*Time.deltaTime);
            else controlled.weight=target;
        }
        void Restore()
        {
            if(controlled!=null)controlled.weight=originalWeight;
            controlled=null;
        }
        void OnDisable()
        {
            Restore();
            IsUnderwater=false;
            Depth=0;
        }
    }
}
