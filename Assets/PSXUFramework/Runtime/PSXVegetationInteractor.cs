using UnityEngine.Scripting.APIUpdating;
using System.Collections.Generic;
using UnityEngine;
namespace EB.PSXFramework
{
    [DisallowMultipleComponent, AddComponentMenu("PSX Ultimate Framework/Environment/Vegetation Interactor")]
    [MovedFrom("PSXFramework")]
    public sealed class PSXVegetationInteractor : MonoBehaviour
    {
        [Header("Bend area")]
        [Tooltip("Radius within which vegetation is displaced.")]
        [Min(.05f)] public float radius=1.2f;
        [Tooltip("Magnitude of the interaction displacement.")]
        [Range(0,2)] public float strength=.7f;
        [Tooltip("Local offset; place at the height of the vegetation being pushed.")] public Vector3 centerOffset=Vector3.zero;
        [Tooltip("Higher priority wins when more than eight interactors are active.")] public int priority;
        const int Limit=8;
        static readonly List<PSXVegetationInteractor> active=new List<PSXVegetationInteractor>();
        static readonly Vector4[] positions=new Vector4[Limit], weights=new Vector4[Limit];
        static readonly PSXVegetationInteractor[] chosen=new PSXVegetationInteractor[Limit];
        static readonly int CountId=Shader.PropertyToID("_PSXInteractorCount"), PosId=Shader.PropertyToID("_PSXInteractorPositions"), WeightId=Shader.PropertyToID("_PSXInteractorWeights");
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetGlobals()
        {
            active.Clear();
            Shader.SetGlobalInt(CountId,0);
        }
        void OnEnable()
        {
            if(Application.isPlaying)
            {
                if(!active.Contains(this))active.Add(this);
                Publish();
            }
        }
        void OnDisable()
        {
            active.Remove(this);
            Publish();
        }
        void LateUpdate()
        {
            if(!active.Contains(this))active.Add(this);
            if(active.Count>0 && active[0]==this)Publish();
        }
        static void Publish()
        {
            for(int i=active.Count-1;i>=0;i--)if(active[i]==null||!active[i].isActiveAndEnabled)active.RemoveAt(i);
            int count=0;
            foreach(var c in active)
            {
                if(c.strength<=0||c.radius<=0)continue;
                int j=count;
                while(j>0&&chosen[j-1].priority<c.priority)j--;
                if(j>=Limit)continue;
                for(int k=Mathf.Min(count,Limit-1);k>j;k--)chosen[k]=chosen[k-1];
                chosen[j]=c;
                count=Mathf.Min(Limit,count+1);
            }
            for(int i=0;i<count;i++)
            {
                var c=chosen[i];
                var p=c.transform.TransformPoint(c.centerOffset);
                positions[i]=new Vector4(p.x,p.y,p.z,Mathf.Max(.05f,c.radius));
                weights[i]=new Vector4(Mathf.Clamp(c.strength,0,2),0,0,0);
            }
            for(int i=count;i<Limit;i++)
            {
                chosen[i]=null;
                positions[i]=Vector4.zero;
                weights[i]=Vector4.zero;
            }
            Shader.SetGlobalVectorArray(PosId,positions);
            Shader.SetGlobalVectorArray(WeightId,weights);
            Shader.SetGlobalInt(CountId,count);
        }
        void OnDrawGizmosSelected()
        {
            Gizmos.color=new Color(.4f,1,.5f,.7f);
            Gizmos.DrawWireSphere(transform.TransformPoint(centerOffset),radius);
        }
    }
}
