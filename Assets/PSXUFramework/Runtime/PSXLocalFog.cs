using UnityEngine.Scripting.APIUpdating;
using System.Collections.Generic;
using UnityEngine;
namespace EB.PSXFramework
{
    [ExecuteAlways, DisallowMultipleComponent, AddComponentMenu("PSX Ultimate Framework/Local Fog")]
    [MovedFrom("PSXFramework")]
    public sealed class PSXLocalFog : MonoBehaviour
    {
        [Header("Sphere volume")]
        [Tooltip("World-space radius of the spherical local fog zone.")]
        [Min(.05f)] public float radius = 6f;
        [Tooltip("Optical density of the fog per world unit.")]
        [Min(0)] public float density = .35f;
        [Tooltip("Fog tint; can differ from the global distance fog.")]
        [ColorUsage(false,true)] public Color fogColor = new Color(.65f,.70f,.69f,1);
        [Tooltip("Width of the smooth transition at the edge of the local fog sphere.")]
        [Range(.01f,1)] public float edgeSoftness = .5f;
        [Tooltip("Higher priority zones are composited last. Maximum eight per camera.")] public int priority;
        internal const int MaxZones = 8;
        static readonly List<PSXLocalFog> zones = new List<PSXLocalFog>();
        static readonly PSXLocalFog[] chosen = new PSXLocalFog[MaxZones];
        void OnEnable()
        {
            if(!zones.Contains(this)) zones.Add(this);
        }
        void OnDisable()
        {
            zones.Remove(this);
        }
        void Update()
        {
            if(!zones.Contains(this))zones.Add(this);
        }
        void OnDrawGizmosSelected()
        {
            Gizmos.color=new Color(.6f,.8f,.8f,.8f);
            Gizmos.DrawWireSphere(transform.position,Mathf.Max(.05f,radius));
        }
        static bool Eligible(PSXLocalFog z, Camera camera) => z != null && z.isActiveAndEnabled && z.density > 0 && (camera.cullingMask & (1 << z.gameObject.layer)) != 0;
        internal static bool HasZone(Camera camera)
        {
            if(camera == null) return false;
            for(int i=zones.Count-1;i>=0;i--)
            {
                if(zones[i]==null)
                {
                    zones.RemoveAt(i);
                    continue;
                }
                if(Eligible(zones[i],camera)) return true;
            }
            return false;
        }
        // Fixed-size snapshot for each graph recording. No global shader state.
        internal static int Collect(Camera camera,Vector4[] spheres,Vector4[] colors,Vector4[] settings)
        {
            int n=0;
            Vector3 eye=camera.transform.position;
            for(int i=zones.Count-1;i>=0;i--)
            {
                var z=zones[i];
                if(z==null)
                {
                    zones.RemoveAt(i);
                    continue;
                }
                if(!Eligible(z,camera))continue;
                float d=(z.transform.position-eye).sqrMagnitude;
                int j=0;
                for(;j<n;j++)
                {
                    var other=chosen[j];
                    if(z.priority>other.priority || (z.priority==other.priority && d<(other.transform.position-eye).sqrMagnitude))break;
                }
                if(j>=MaxZones)continue;
                for(int k=Mathf.Min(n,MaxZones-1);k>j;k--)chosen[k]=chosen[k-1];
                chosen[j]=z;
                n=Mathf.Min(n+1,MaxZones);
            }
            // Lower priority first, highest last; this is an artistic blend, not a physical volume solver.
            for(int i=0;i<n;i++)
            {
                var z=chosen[n-1-i];
                var p=z.transform.position;
                var c=z.fogColor;
                if(QualitySettings.activeColorSpace==ColorSpace.Linear)c=c.linear;
                spheres[i]=new Vector4(p.x,p.y,p.z,Mathf.Max(.05f,z.radius));
                colors[i]=new Vector4(c.r,c.g,c.b,1);
                settings[i]=new Vector4(Mathf.Max(0,z.density),Mathf.Clamp(z.edgeSoftness,.01f,1),0,0);
            }
            for(int i=0;i<MaxZones;i++)chosen[i]=null;
            return n;
        }
    }
}
