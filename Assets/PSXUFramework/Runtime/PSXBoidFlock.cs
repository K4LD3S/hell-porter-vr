using UnityEngine.Scripting.APIUpdating;
using UnityEngine;
namespace EB.PSXFramework {
    [MovedFrom("PSXFramework")]
    public enum PSXBoidPreset { Fish, Birds, Insects }
    [DisallowMultipleComponent, AddComponentMenu("PSX Ultimate Framework/Environment/Boid Flock")]
    [MovedFrom("PSXFramework")]
    public sealed class PSXBoidFlock : MonoBehaviour {
        [Header("Visuals")]
        [Tooltip("Choose a starting configuration; use Apply preset to restore the preset values where available.")]
        public PSXBoidPreset preset=PSXBoidPreset.Fish;
        [Tooltip("Optional visual-only prefab, forward +Z. Its Animator can run normally. Do not use gameplay scripts or dynamic rigidbodies.")] public GameObject agentPrefab;
        [Tooltip("Mesh used when no agent prefab is assigned.")]
        public Mesh fallbackMesh;
        [Tooltip("Material used by generated agents.")]
        public Material fallbackMaterial;
        [Tooltip("Rotation offset for models whose forward axis differs from +Z.")]
        public Vector3 modelRotation;
        [Tooltip("Base scale of the generated visual agents.")]
        [Min(.01f)] public float modelScale=.5f;
        [Tooltip("Random variation around the agent scale.")]
        [Range(0,.8f)] public float scaleVariation=.2f;
        [Header("Population and bounds")]
        [Tooltip("Number of agents in the flock.")]
        [Range(1,256)] public int count=32;
        [Tooltip("Random seed for repeatable initial placement.")]
        public int seed=1234;
        [Tooltip("Local simulation bounds of the flock.")]
        public Vector3 areaSize=new Vector3(12,4,12);
        [Tooltip("Flocking update rate; visual motion is interpolated between updates.")]
        [Range(5,30)] public int simulationHz=20;
        [Header("Flocking")]
        [Tooltip("Target movement speed, or animation rate where applicable.")]
        [Min(.01f)] public float speed=2;
        [Tooltip("Distance within which nearby agents affect flocking.")]
        [Min(.1f)] public float neighborRadius=2.5f;
        [Tooltip("Distance at which agents repel one another.")]
        [Min(.01f)] public float separationRadius=.6f;
        [Tooltip("Separation, alignment and cohesion weights for the flock.")]
        [Min(0)] public float separation=2, alignment=1, cohesion=.8f;
        [Tooltip("Boundary steering, wander and global wind weights.")]
        [Min(0)] public float boundaryStrength=3, wander=.35f, windInfluence=0;
        [Tooltip("Speed at which an agent rotates toward its movement direction.")]
        [Min(.1f)] public float turnSpeed=5;
        Transform[] agents; Vector3[] positions, velocities, nextVelocities;
        GameObject root; float accumulator, clock; int spawnedCount;
        Vector3 Half => new Vector3(Mathf.Max(.2f,areaSize.x)*.5f,Mathf.Max(.2f,areaSize.y)*.5f,Mathf.Max(.2f,areaSize.z)*.5f);
        void OnEnable(){if(Application.isPlaying)Rebuild();}
        void OnDisable(){Release();}
        void Release(){if(root!=null){root.SetActive(false);Destroy(root);}root=null;agents=null;positions=null;velocities=null;nextVelocities=null;spawnedCount=0;}
        public void ApplyPreset(PSXBoidPreset value){preset=value;count=32;neighborRadius=2.5f;separationRadius=.6f;separation=2;alignment=1;cohesion=.8f;boundaryStrength=3;wander=.35f;turnSpeed=5;windInfluence=0;modelScale=.5f;areaSize=new Vector3(12,4,12);speed=2;
            if(value==PSXBoidPreset.Birds){areaSize=new Vector3(24,7,24);speed=5;neighborRadius=5;separationRadius=1.4f;windInfluence=.12f;modelScale=.8f;}
            if(value==PSXBoidPreset.Insects){count=48;areaSize=new Vector3(5,3,5);speed=1.4f;neighborRadius=1.5f;separationRadius=.25f;wander=1.4f;windInfluence=.12f;modelScale=.12f;}
        }
        static float Random01(System.Random rng)=>(float)rng.NextDouble();
        static Vector3 RandomDirection(System.Random rng){float y=2*Random01(rng)-1,a=Random01(rng)*Mathf.PI*2,r=Mathf.Sqrt(Mathf.Max(0,1-y*y));return new Vector3(r*Mathf.Cos(a),y,r*Mathf.Sin(a));}
        public void Rebuild(){
            if(!Application.isPlaying||!isActiveAndEnabled)return;Release();
            if(agentPrefab==null&&(fallbackMesh==null||fallbackMaterial==null)){Debug.LogWarning("PSX Boids: assign a visual prefab or use the flock creation menu.",this);return;}
            spawnedCount=Mathf.Clamp(count,1,256); agents=new Transform[spawnedCount];positions=new Vector3[spawnedCount];velocities=new Vector3[spawnedCount];nextVelocities=new Vector3[spawnedCount];
            root=new GameObject("PSX Flock (Runtime)");root.transform.SetParent(transform,false);root.layer=gameObject.layer;
            var rng=new System.Random(seed);var half=Half;
            for(int i=0;i<spawnedCount;i++){
                positions[i]=Vector3.Scale(new Vector3(2*Random01(rng)-1,2*Random01(rng)-1,2*Random01(rng)-1),half*.8f);
                velocities[i]=RandomDirection(rng)*Mathf.Max(.01f,speed);
                var go=new GameObject("Boid "+(i+1));go.layer=gameObject.layer;go.transform.SetParent(root.transform,false);agents[i]=go.transform;go.transform.localPosition=positions[i];go.transform.localRotation=Quaternion.LookRotation(velocities[i]);
                GameObject model;
                if(agentPrefab!=null)model=Instantiate(agentPrefab,go.transform,false);
                else{model=new GameObject("Model");model.layer=gameObject.layer;model.transform.SetParent(go.transform,false);model.AddComponent<MeshFilter>().sharedMesh=fallbackMesh;var mr=model.AddComponent<MeshRenderer>();mr.sharedMaterial=fallbackMaterial;mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;mr.receiveShadows=false;}
                model.transform.localPosition=Vector3.zero;model.transform.localRotation=Quaternion.Euler(modelRotation)*model.transform.localRotation;
                model.transform.localScale*=Mathf.Max(.01f,modelScale)*(1+(Random01(rng)*2-1)*Mathf.Clamp01(scaleVariation));
            }
            accumulator=clock=0;
        }
        void Update(){
            if(agents==null)return;
            float dt=Mathf.Min(Time.deltaTime,.1f),step=1f/Mathf.Clamp(simulationHz,5,30);accumulator+=dt;int loops=0;
            while(accumulator>=step&&loops++<4){Steer(step);accumulator-=step;}
            if(accumulator>=step)accumulator=0;
            var half=Half;
            for(int i=0;i<spawnedCount;i++){
                var p=positions[i]+velocities[i]*dt;
                for(int axis=0;axis<3;axis++){if(p[axis]>half[axis]||p[axis]<-half[axis]){p[axis]=Mathf.Clamp(p[axis],-half[axis],half[axis]);var v=velocities[i];v[axis]=-Mathf.Sign(p[axis])*Mathf.Abs(v[axis]);velocities[i]=v;}}
                positions[i]=p;if(agents[i]==null)continue;agents[i].localPosition=p;
                if(velocities[i].sqrMagnitude>.00001f)agents[i].localRotation=Quaternion.Slerp(agents[i].localRotation,Quaternion.LookRotation(velocities[i]),1-Mathf.Exp(-Mathf.Max(.1f,turnSpeed)*dt));
            }
        }
        void Steer(float dt){
            clock+=dt;var half=Half;float nr=Mathf.Max(.1f,neighborRadius),sr=Mathf.Min(nr,Mathf.Max(.01f,separationRadius));float nr2=nr*nr,sr2=sr*sr;
            Vector2 w=PSXGlobalWind.CurrentVelocity;Vector3 wind=transform.InverseTransformDirection(new Vector3(w.x,0,w.y))*windInfluence;
            for(int i=0;i<spawnedCount;i++){
                Vector3 center=Vector3.zero,align=Vector3.zero,away=Vector3.zero;int n=0;
                for(int j=0;j<spawnedCount;j++){if(i==j)continue;Vector3 delta=positions[j]-positions[i];float d2=delta.sqrMagnitude;if(d2>nr2)continue;
                    center+=positions[j];align+=velocities[j];n++;if(d2<sr2&&d2>.000001f)away-=delta/Mathf.Sqrt(d2)*(1-Mathf.Sqrt(d2)/sr);}
                Vector3 v=velocities[i],p=positions[i],force=away*separation;
                if(n>0)force+=(center/n-p).normalized*cohesion+(align/n-v)*alignment;
                for(int axis=0;axis<3;axis++){float edge=Mathf.Abs(p[axis])/half[axis];force[axis]-=Mathf.Sign(p[axis])*Mathf.Clamp01((edge-.6f)/.4f)*boundaryStrength;}
                force+=new Vector3(Mathf.Sin(clock*1.4f+i*1.71f),Mathf.Cos(clock*1.1f+i*2.17f)*.5f,Mathf.Sin(clock*.9f+i*3.17f))*wander+wind;
                Vector3 dir=v+force*dt;if(dir.sqrMagnitude<.00001f)dir=Vector3.forward;nextVelocities[i]=dir.normalized*Mathf.Max(.01f,speed);
            }
            var temp=velocities;velocities=nextVelocities;nextVelocities=temp;
        }
        void OnDrawGizmosSelected(){var old=Gizmos.matrix;Gizmos.matrix=transform.localToWorldMatrix;Gizmos.color=new Color(.3f,.9f,1,.8f);Gizmos.DrawWireCube(Vector3.zero,Half*2);Gizmos.matrix=old;}
    }
}
