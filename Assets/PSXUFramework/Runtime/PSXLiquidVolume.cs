using UnityEngine.Scripting.APIUpdating;
using System.Collections.Generic;
using UnityEngine;

namespace EB.PSXFramework {
    /// <summary>Horizontal environmental liquid region; no collider or trigger required.</summary>
    [DisallowMultipleComponent, AddComponentMenu("PSX Ultimate Framework/Liquids/Liquid Volume")]
    [MovedFrom("PSXFramework")]
    public sealed class PSXLiquidVolume : MonoBehaviour {
        public enum LiquidKind { Water, Lava, Custom }
        [Header("Surface and bounds")]
        [Tooltip("Select water, lava or custom liquid properties.")]
        public LiquidKind kind = LiquidKind.Water;
        [Tooltip("Renderer of the horizontal water or lava mesh. Uses its local XZ bounds when enabled.")]
        public Renderer surfaceRenderer;
        [Tooltip("Use the assigned surface renderer bounds for the liquid region.")]
        public bool useRendererBounds = true;
        [Tooltip("Local XZ dimensions, when renderer bounds are disabled.")]
        public Vector2 size = new Vector2(10,10);
        [Tooltip("Local XZ center of the manual liquid bounds.")]
        public Vector2 center;
        [Tooltip("Local Y of the undeformed surface. For a Unity Plane, use zero.")]
        public float surfaceOffset;
        [Min(.01f), Tooltip("World-space depth of the simulation region. Add physical terrain separately.")]
        public float depth = 5;
        [Tooltip("Higher priority is preferred when competing for a limited active slot or region.")]
        public int priority;
        [Header("Waves")]
        [Tooltip("Read _WaveHeight, _WaveSpeed and _WaveFrequency from the surface shared material.")]
        public bool readMaterialWaves = true;
        [Tooltip("Amplitude of the surface waves in world units.")]
        [Min(0)] public float waveHeight = .055f;
        [Tooltip("Animation rate of the waves.")]
        [Min(0)] public float waveSpeed = .45f;
        [Tooltip("Spatial wave frequency.")]
        [Min(0)] public float waveFrequency = 1.5f;
        [Header("Liquid properties")]
        [Min(.01f), Tooltip("Relative density: water = 1. A body with lower density floats.")]
        public float density = 1;
        [Min(0), Tooltip("Linear velocity damping per second while immersed.")]
        public float drag = 2.5f;
        [Tooltip("Rotational damping while immersed.")]
        [Min(0)] public float angularDrag = 2;
        [Tooltip("World-space XZ current in units per second.")]
        public Vector2 current;
        [Tooltip("Multiplier for the global wind contribution.")]
        [Min(0)] public float windInfluence = .08f;
        [Header("Optional effects")]
        [Tooltip("Optional surface effects module for this liquid.")]
        public PSXLiquidEffects effects;

        static readonly List<PSXLiquidVolume> active = new List<PSXLiquidVolume>();
        static readonly int HeightId = Shader.PropertyToID("_WaveHeight"), SpeedId = Shader.PropertyToID("_WaveSpeed"), FrequencyId = Shader.PropertyToID("_WaveFrequency");
        public Vector3 CurrentVelocity { get { var v=current+PSXGlobalWind.CurrentVelocity*windInfluence; return new Vector3(v.x,0,v.y); } }
        Transform SurfaceTransform => surfaceRenderer != null ? surfaceRenderer.transform : transform;
        void Reset() { surfaceRenderer=GetComponent<Renderer>(); effects=GetComponent<PSXLiquidEffects>(); }
        void OnEnable() { waveFrame=-1; if(!active.Contains(this)) active.Add(this); }
        void OnDisable() { active.Remove(this); }
        // Do not clear the list on subsystem registration: with scene/domain reload disabled,
        // surviving enabled components may not receive OnEnable again. Prune dead entries on lookup.
        void GetFootprint(out Vector2 c, out Vector2 s) {
            c=center; s=new Vector2(Mathf.Max(.01f,size.x),Mathf.Max(.01f,size.y));
            if(useRendererBounds && surfaceRenderer!=null) { var b=surfaceRenderer.localBounds; c+=new Vector2(b.center.x,b.center.z); s=new Vector2(Mathf.Max(.01f,b.size.x),Mathf.Max(.01f,b.size.z)); }
        }
        /// <summary>Returns the world-space XZ bounds used to clip surface interaction effects.</summary>
        public void GetLocalBoundsXZ(out Vector2 min, out Vector2 max)
        {
            GetFootprint(out var c, out var s);
            min = new Vector2(c.x - s.x * .5f, c.y - s.y * .5f);
            max = new Vector2(c.x + s.x * .5f, c.y + s.y * .5f);
        }
        public Matrix4x4 SurfaceWorldToLocalMatrix => SurfaceTransform.worldToLocalMatrix;

        public void GetWorldBoundsXZ(out Vector2 min, out Vector2 max)
        {
            GetFootprint(out var c, out var s);
            var t = SurfaceTransform;
            Vector3 a = t.TransformPoint(new Vector3(c.x - s.x * .5f, surfaceOffset, c.y - s.y * .5f));
            Vector3 b = t.TransformPoint(new Vector3(c.x + s.x * .5f, surfaceOffset, c.y - s.y * .5f));
            Vector3 d = t.TransformPoint(new Vector3(c.x - s.x * .5f, surfaceOffset, c.y + s.y * .5f));
            Vector3 e = t.TransformPoint(new Vector3(c.x + s.x * .5f, surfaceOffset, c.y + s.y * .5f));

            min = new Vector2(
                Mathf.Min(a.x, b.x, d.x, e.x),
                Mathf.Min(a.z, b.z, d.z, e.z));
            max = new Vector2(
                Mathf.Max(a.x, b.x, d.x, e.x),
                Mathf.Max(a.z, b.z, d.z, e.z));
        }
        int waveFrame=-1; float cachedHeight,cachedSpeed,cachedFrequency;
        void GetWaves(out float h,out float speed,out float frequency) {
            if(Application.isPlaying && waveFrame==Time.frameCount) {h=cachedHeight;speed=cachedSpeed;frequency=cachedFrequency;return;}
            ReadWaves(out h,out speed,out frequency);
            waveFrame=Time.frameCount;cachedHeight=h;cachedSpeed=speed;cachedFrequency=frequency;
        }
        void ReadWaves(out float h,out float speed,out float frequency) {
            h=waveHeight; speed=waveSpeed; frequency=waveFrequency;
            if(!readMaterialWaves || surfaceRenderer==null) return;
            var m=surfaceRenderer.sharedMaterial;
            if(m==null) return;
            if(m.HasProperty(HeightId)) h=m.GetFloat(HeightId);
            if(m.HasProperty(SpeedId)) speed=m.GetFloat(SpeedId);
            if(m.HasProperty(FrequencyId)) frequency=m.GetFloat(FrequencyId);
        }
        public bool IsHorizontal => Vector3.Dot(SurfaceTransform.up,Vector3.up)>.9999f;
        public float BaseHeight => SurfaceTransform.TransformPoint(new Vector3(0,surfaceOffset,0)).y;
        public bool ContainsXZ(Vector3 world) {
            if(!IsHorizontal) return false;
            var t=SurfaceTransform; var p=t.InverseTransformPoint(new Vector3(world.x,BaseHeight,world.z));
            GetFootprint(out var c,out var s);
            return Mathf.Abs(p.x-c.x)<=s.x*.5f && Mathf.Abs(p.z-c.y)<=s.y*.5f;
        }
        /// <summary>Analytic surface matching the water/lava vertex shader, before vertex snapping.</summary>
        public float SurfaceHeight(Vector3 world, float time) {
            GetWaves(out float h,out float speed,out float frequency);
            float phase=time*speed;
            return BaseHeight+h*.5f*(Mathf.Sin(world.x*frequency+phase)+Mathf.Cos(world.z*frequency*.8f-phase));
        }
        public bool TrySample(Vector3 point,float time,float aboveAllowance,out float signedDepth) {
            signedDepth=0;
            if(!isActiveAndEnabled || !ContainsXZ(point)) return false;
            signedDepth=SurfaceHeight(point,time)-point.y;
            return signedDepth>=-Mathf.Max(0,aboveAllowance) && point.y>=BaseHeight-Mathf.Max(.01f,depth);
        }
        public static bool TryFind(Vector3 point,float time,float aboveAllowance,out PSXLiquidVolume volume,out float signedDepth) {
            volume=null; signedDepth=0;
            for(int i=active.Count-1;i>=0;i--) {
                var candidate=active[i];
                if(candidate==null) { active.RemoveAt(i); continue; }
                if(!candidate.TrySample(point,time,aboveAllowance,out float d)) continue;
                if(volume==null || candidate.priority>volume.priority || (candidate.priority==volume.priority && d>signedDepth)) { volume=candidate; signedDepth=d; }
            }
            return volume!=null;
        }
        void OnDrawGizmosSelected() {
            var old=Gizmos.matrix; var t=SurfaceTransform; GetFootprint(out var c,out var s);
            float localDepth=Mathf.Max(.01f,depth)/Mathf.Max(.001f,t.TransformVector(Vector3.up).magnitude);
            Gizmos.matrix=t.localToWorldMatrix; Gizmos.color=IsHorizontal?new Color(.25f,.8f,1,.8f):Color.red;
            Gizmos.DrawWireCube(new Vector3(c.x,surfaceOffset-localDepth*.5f,c.y),new Vector3(s.x,localDepth,s.y)); Gizmos.matrix=old;
        }
    }
}
