using UnityEngine.Scripting.APIUpdating;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace EB.PSXFramework
{
    [DisallowMultipleComponent, RequireComponent(typeof(PSXLiquidVolume)), AddComponentMenu("PSX Ultimate Framework/Liquids/Liquid Effects")]
    [MovedFrom("PSXFramework")]
    public sealed class PSXLiquidEffects : MonoBehaviour
    {
        [Header("Material")]
        [Tooltip("Optional material for splash particles. Surface ripples use the included PSX Water Ripple material.")]
        public Material effectsMaterial;
        [Tooltip("Optional custom material for surface rings. Leave empty to use the included default.")]
        public Material rippleMaterial;
        [Tooltip("Color and opacity of the ripple rings.")]
        public Color rippleColor=new Color(.83f,.98f,1,.65f);
        [Tooltip("Color and opacity of splash particles.")]
        public Color splashColor=new Color(.75f,.93f,1,.85f);
        [Header("Ripples")]
        [Tooltip("Enable surface ring effects.")]
        public bool ripples=true;
        [Tooltip("Maximum simultaneous ripple rings.")]
        [Range(1,64)] public int maxRipples=24;
        [Tooltip("Time for a ripple to expand and fade, in seconds.")]
        [Min(.05f)] public float rippleLifetime=1.2f;
        [Tooltip("Rate of ripple expansion in world units per second.")]
        [Min(0)] public float expansionSpeed=.75f;
        [Tooltip("Width of a ripple ring in world units.")]
        [Min(.005f)] public float ringWidth=.045f;
        [Tooltip("Offset above the animated liquid surface.")]
        [Min(.001f)] public float surfaceLift=.035f;
        [Tooltip("Deform water mesh vertices with impacts. Enable only on a densely subdivided water mesh; off by default to avoid jagged spikes on a standard Unity Plane.")]
        public bool deformSurfaceVertices;
        [Min(0), Tooltip("Maximum geometric water-surface displacement. Requires Deform Surface Vertices and a densely subdivided mesh.")]
        public float interactionWaveHeight=.045f;
        [Header("Splashes")]
        [Tooltip("Enable splash particle effects.")]
        public bool splashes=true;
        [Tooltip("Hard cap on active splash particles.")]
        [Range(1,256)] public int maxSplashParticles=128;
        [Tooltip("Number of particles emitted by one splash.")]
        [Range(1,24)] public int dropletsPerSplash=9;
        [Tooltip("Size of each splash particle.")]
        [Min(.01f)] public float dropletSize=.065f;
        [Tooltip("Splash particle lifetime in seconds.")]
        [Min(.05f)] public float dropletLifetime=.65f;
        [Tooltip("Horizontal spread speed of splash particles.")]
        [Min(0)] public float splashSpread=1.4f;
        [Tooltip("Initial upward speed of splash particles.")]
        [Min(0)] public float splashHeight=2f;
        const int Segments=16;
        struct Ring
        {
            public bool active;
            public Vector3 center;
            public float age, radius, strength, aspect;
            public Vector2 direction;
        }
        Ring[] rings;
        Vector3[] vertices;
        Color32[] colors;
        Vector2[] uvs;
        Mesh mesh;
        GameObject ringObject, splashObject;
        ParticleSystem ps;
        Renderer ringRenderer;
        Material runtimeRippleMaterial;
        MaterialPropertyBlock rippleBlock;
        PSXLiquidVolume liquid;
        int cursor;
        bool dirty;
        MaterialPropertyBlock waterBlock;
        readonly Vector4[] shaderRippleData = new Vector4[8];
        readonly Vector4[] shaderRippleStrength = new Vector4[8];
        static readonly int RippleDataId = Shader.PropertyToID("_PSXWaterRippleData");
        static readonly int RippleStrengthId = Shader.PropertyToID("_PSXWaterRippleStrength");
        static readonly int RippleCountId = Shader.PropertyToID("_PSXWaterRippleCount");
        static readonly int RippleSettingsId = Shader.PropertyToID("_PSXWaterRippleSettings");
        static readonly int RippleLocalBoundsId = Shader.PropertyToID("_PSXRippleLocalBounds");
        static readonly int RippleWorldToLocalId = Shader.PropertyToID("_PSXRippleWorldToLocal");
        static readonly List<ParticleSystemVertexStream> Streams=new List<ParticleSystemVertexStream>
        {
            ParticleSystemVertexStream.Position,ParticleSystemVertexStream.Color,ParticleSystemVertexStream.UV
        };
        void OnEnable()
        {
            if(!Application.isPlaying) return;
            liquid=GetComponent<PSXLiquidVolume>();
            if(liquid.effects==null) liquid.effects=this;
            if (rippleMaterial == null)
                rippleMaterial = Resources.Load<Material>("PSXWaterRipple");
            if (effectsMaterial == null && splashes)
                Debug.LogWarning("PSX Liquid Effects: splash particles need an effects material. Surface ripples use the included material and remain available.", this);
            // Allocate pools on first use, not for unused liquids.
        }
        Material ResolveRippleMaterial()
        {
            if (rippleMaterial != null) return rippleMaterial;
            rippleMaterial = Resources.Load<Material>("PSXWaterRipple");
            if (rippleMaterial != null) return rippleMaterial;
            if (runtimeRippleMaterial == null)
            {
                Shader shader = Shader.Find("PSX Framework/Water/Ripple");
                if (shader != null && shader.isSupported)
                    runtimeRippleMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            }
            return runtimeRippleMaterial;
        }

        void UpdateRippleBounds()
        {
            if (ringRenderer == null || liquid == null) return;
            if (rippleBlock == null) rippleBlock = new MaterialPropertyBlock();
            liquid.GetLocalBoundsXZ(out Vector2 min, out Vector2 max);
            ringRenderer.GetPropertyBlock(rippleBlock);
            rippleBlock.SetVector(RippleLocalBoundsId, new Vector4(min.x, min.y, max.x, max.y));
            rippleBlock.SetMatrix(RippleWorldToLocalId, liquid.SurfaceWorldToLocalMatrix);
            ringRenderer.SetPropertyBlock(rippleBlock);
        }

        void CreateRings()
        {
            int count=Mathf.Clamp(maxRipples,1,64), stride=Segments*2;
            rings=new Ring[count];
            vertices=new Vector3[count*stride];
            colors=new Color32[count*stride];
            uvs=new Vector2[count*stride];
            int[] indices=new int[count*Segments*6];
            for(int r=0;r<count;r++) for(int j=0;j<Segments;j++)
            {
                int a=r*stride+j*2,b=r*stride+((j+1)%Segments)*2,k=(r*Segments+j)*6;
                indices[k]=a;
                indices[k+1]=a+1;
                indices[k+2]=b;
                indices[k+3]=b;
                indices[k+4]=a+1;
                indices[k+5]=b+1;
                uvs[a]=uvs[a+1]=new Vector2(.5f,.5f);
            }
            ringObject=new GameObject("PSX Ripple Pool (Runtime)");
            ringObject.layer=gameObject.layer;
            ringObject.transform.SetParent(transform,false);
            mesh=new Mesh
            {
                name="PSX Ripple Pool"
            };
            mesh.MarkDynamic();
            mesh.vertices=vertices;
            mesh.colors32=colors;
            mesh.uv=uvs;
            mesh.triangles=indices;
            ringObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            ringRenderer=ringObject.AddComponent<MeshRenderer>();
            Material material = ResolveRippleMaterial();
            if (material == null)
            {
                Debug.LogWarning("PSX Liquid Effects: the PSX Water Ripple shader could not be found. Reimport the framework package.", this);
                Destroy(ringObject);
                ringObject=null;
                mesh=null;
                rings=null;
                return;
            }
            ringRenderer.sharedMaterial=material;
            ringRenderer.shadowCastingMode=ShadowCastingMode.Off;
            ringRenderer.receiveShadows=false;
            UpdateRippleBounds();
            ringObject.SetActive(false);
            cursor=0;
        }
        void CreateSplash()
        {
            splashObject=new GameObject("PSX Splash Pool (Runtime)");
            splashObject.layer=gameObject.layer;
            splashObject.SetActive(false);
            splashObject.transform.SetParent(transform,false);
            ps=splashObject.AddComponent<ParticleSystem>();
            var main=ps.main;
            main.playOnAwake=false;
            main.loop=true;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.scalingMode=ParticleSystemScalingMode.Shape;
            main.maxParticles=Mathf.Clamp(maxSplashParticles,1,256);
            main.startSpeed=0;
            main.gravityModifier=.8f;
            main.startLifetime=1;
            main.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;
            var emission=ps.emission;
            emission.enabled=false;
            var shape=ps.shape;
            shape.enabled=false;
            var col=ps.colorOverLifetime;
            col.enabled=true;
            var gradient=new Gradient();
            gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(1,.4f),new GradientAlphaKey(0,1)});
            col.color=new ParticleSystem.MinMaxGradient(gradient);
            var pr=ps.GetComponent<ParticleSystemRenderer>();
            pr.sharedMaterial=effectsMaterial;
            pr.renderMode=ParticleSystemRenderMode.Billboard;
            pr.shadowCastingMode=ShadowCastingMode.Off;
            pr.receiveShadows=false;
            pr.SetActiveVertexStreams(Streams);
            splashObject.SetActive(true);
            ps.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.Play(false);
        }
        public void Ripple(Vector3 point,float radius=.2f,float strength=1f)
        {
            AddRing(point, radius, strength, Vector2.zero, 1f);
        }

        /// <summary>Creates an elongated wake ring aligned with the object's horizontal travel direction.</summary>
        public void Wake(Vector3 point,float radius,float strength,Vector3 travelDirection)
        {
            Vector2 direction = new Vector2(travelDirection.x, travelDirection.z);
            if (direction.sqrMagnitude < .0001f) direction = Vector2.right;
            AddRing(point, radius, strength, direction.normalized, 2.2f);
        }

        /// <summary>Compatibility overload for callers without a known travel direction.</summary>
        public void Wake(Vector3 point,float radius,float strength)
        {
            AddRing(point, radius, strength, Vector2.zero, 1.35f);
        }

        void AddRing(Vector3 point,float radius,float strength,Vector2 direction,float aspect)
        {
            if (!isActiveAndEnabled || !ripples || liquid == null || !liquid.ContainsXZ(point)) return;
            if (rings == null) CreateRings();
            if (rings == null || rings.Length == 0 || ringObject == null) return;

            int slot=cursor;
            for(int i=0;i<rings.Length;i++)
            {
                int ix=(cursor+i)%rings.Length;
                if(!rings[ix].active)
                {
                    slot=ix;
                    break;
                }
            }
            cursor=(slot+1)%rings.Length;
            rings[slot]=new Ring
            {
                active=true,
                center=point,
                radius=Mathf.Max(.01f,radius),
                age=0,
                strength=Mathf.Clamp01(strength),
                direction=direction,
                aspect=Mathf.Clamp(aspect,1f,2.25f)
            };
            dirty=true;
        }
        public void Splash(Vector3 point,float speed,float radius=.2f)
        {
            if(!isActiveAndEnabled) return;
            Ripple(point,radius,1f);
            if(!splashes || effectsMaterial==null || liquid==null || !liquid.ContainsXZ(point)) return;
            if(ps==null) CreateSplash();
            int count=Mathf.Min(Mathf.Clamp(dropletsPerSplash,1,24),Mathf.Max(0,ps.main.maxParticles-ps.particleCount));
            float power=Mathf.Clamp(speed*.45f,.4f,2.5f);
            for(int i=0;i<count;i++)
            {
                var dir=Random.insideUnitCircle;
                var p=new ParticleSystem.EmitParams
                {
                    position=point+Vector3.up*surfaceLift, velocity=new Vector3(dir.x*splashSpread,Random.Range(.5f,1f)*splashHeight,dir.y*splashSpread)*power+liquid.CurrentVelocity*.25f,startLifetime=Mathf.Max(.05f,dropletLifetime)*Random.Range(.7f,1.2f),startSize=Mathf.Max(.01f,dropletSize)*Random.Range(.6f,1.3f),startColor=splashColor
                };
                ps.Emit(p,1);
            }
        }
        void LateUpdate()
        {
            if(rings==null || liquid==null) return;
            bool any=false;
            float life=Mathf.Max(.05f,rippleLifetime),t=Time.time;
            for(int r=0;r<rings.Length;r++)
            {
                if(!rings[r].active) continue;
                dirty=true;
                var ring=rings[r];
                ring.age+=Time.deltaTime;
                if(!ripples || ring.age>=life)
                {
                    ring.active=false;
                    for(int j=0;j<Segments*2;j++)
                    {
                        int ix=r*Segments*2+j;
                        colors[ix]=new Color32(0,0,0,0);
                        vertices[ix]=Vector3.zero;
                    }
                    rings[r]=ring;
                    continue;
                }
                any=true;
                float u=ring.age/life,rad=ring.radius+Mathf.Max(0,expansionSpeed)*ring.age,w=Mathf.Max(.005f,ringWidth)*(1-u*.65f);
                Color c=rippleColor;
                c.a*=1-u;
                c.a*=ring.strength;
                Color32 tint=c;
                Vector2 axis = ring.direction.sqrMagnitude > .001f ? ring.direction.normalized : Vector2.right;
                Vector2 side = new Vector2(-axis.y, axis.x);
                for(int j=0;j<Segments;j++)
                {
                    float angle=j*Mathf.PI*2/Segments;
                    float along=Mathf.Cos(angle), across=Mathf.Sin(angle);
                    Vector2 ellipseDirection=axis*(along*ring.aspect)+side*across;
                    Vector3 dir=new Vector3(ellipseDirection.x,0,ellipseDirection.y);
                    for(int k=0;k<2;k++)
                    {
                        int ix=(r*Segments+j)*2+k;
                        var p=ring.center+dir*(k==0?Mathf.Max(.001f,rad-w*.5f):rad+w*.5f);
                        p.y=liquid.SurfaceHeight(p,t)+Mathf.Max(.001f,surfaceLift);
                        vertices[ix]=ringObject.transform.InverseTransformPoint(p);
                        colors[ix]=liquid.ContainsXZ(p)?tint:new Color32(0,0,0,0);
                    }
                }
                rings[r]=ring;
            }
            if(!dirty) return;
            dirty=false;
            mesh.vertices=vertices;
            mesh.colors32=colors;
            mesh.RecalculateBounds();
            UpdateRippleBounds();
            ringObject.SetActive(any);
            PublishSurfaceRipples();
        }
        void PublishSurfaceRipples()
        {
            if(liquid==null) liquid=GetComponent<PSXLiquidVolume>();
            var surface=liquid!=null?liquid.surfaceRenderer:null;
            if(surface==null) surface=GetComponent<Renderer>();
            if(surface==null) return;
            int count=0;
            for(int i=0;i<rings.Length && count<shaderRippleData.Length;i++)
            {
                if(!rings[i].active) continue;
                var ring=rings[i];
                shaderRippleData[count]=new Vector4(ring.center.x,ring.center.z,ring.age,ring.radius);
                shaderRippleStrength[count]=new Vector4(ring.strength,ring.aspect,ring.direction.x,ring.direction.y);
                count++;
            }
            for(int i=count;i<shaderRippleData.Length;i++)
            {
                shaderRippleData[i]=Vector4.zero;
                shaderRippleStrength[i]=Vector4.zero;
            }
            if(waterBlock==null) waterBlock=new MaterialPropertyBlock();
            surface.GetPropertyBlock(waterBlock);
            waterBlock.SetVectorArray(RippleDataId,shaderRippleData);
            waterBlock.SetVectorArray(RippleStrengthId,shaderRippleStrength);
            waterBlock.SetFloat(RippleCountId,count);
            waterBlock.SetVector(RippleSettingsId,new Vector4(Mathf.Max(0,expansionSpeed),Mathf.Max(.05f,rippleLifetime),Mathf.Max(.005f,ringWidth),deformSurfaceVertices?Mathf.Max(0,interactionWaveHeight):0f));
            surface.SetPropertyBlock(waterBlock);
        }
        void ClearSurfaceRipples()
        {
            if(liquid==null) liquid=GetComponent<PSXLiquidVolume>();
            var surface=liquid!=null?liquid.surfaceRenderer:null;
            if(surface==null) surface=GetComponent<Renderer>();
            if(surface==null) return;
            if(waterBlock==null) waterBlock=new MaterialPropertyBlock();
            surface.GetPropertyBlock(waterBlock);
            waterBlock.SetFloat(RippleCountId,0);
            waterBlock.SetVectorArray(RippleDataId,new Vector4[8]);
            waterBlock.SetVectorArray(RippleStrengthId,new Vector4[8]);
            surface.SetPropertyBlock(waterBlock);
        }
        void OnDisable()
        {
            ClearSurfaceRipples();
            if(ringObject!=null)
            {
                ringObject.SetActive(false);
                Destroy(ringObject);
            }
            if(splashObject!=null)
            {
                splashObject.SetActive(false);
                Destroy(splashObject);
            }
            if(mesh!=null) Destroy(mesh);
            rings=null;
            mesh=null;
            ps=null;
            ringObject=null;
            ringRenderer=null;
            splashObject=null;
            if(runtimeRippleMaterial!=null)
            {
                Destroy(runtimeRippleMaterial);
                runtimeRippleMaterial=null;
            }
            rippleBlock=null;
            dirty=false;
        }
    }
}
