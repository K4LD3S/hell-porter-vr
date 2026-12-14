using UnityEngine.Scripting.APIUpdating;
using UnityEngine;
namespace EB.PSXFramework
{
    // A flat, collider-aligned decal approximation. No extra render pass or depth capture.
    [ExecuteAlways, DisallowMultipleComponent, AddComponentMenu("PSX Ultimate Framework/Lighting/Light or Shadow Projection")]
    [MovedFrom("PSXFramework")]
    public sealed class PSXLightProjection : MonoBehaviour
    {
        public enum CastDirection
        {
            Down, Forward
        }
        [Tooltip("Child renderer used for the flat projected light or shadow.")]
        [Header("Receiver")] public Renderer projectionRenderer;
        [Tooltip("Choose a downward or forward cast.")]
        public CastDirection direction=CastDirection.Down;
        [Tooltip("Only colliders on these layers receive the projection.")]
        public LayerMask receiverLayers=~0;
        [Tooltip("Maximum raycast distance.")]
        [Min(.01f)] public float maxDistance=8f;
        [Tooltip("Local-space offset from which the projection ray is cast.")]
        public Vector3 localOriginOffset=Vector3.zero;
        [Tooltip("Small offset from the surface, or local surface height for liquids.")]
        [Min(0)] public float surfaceOffset=.015f;
        [Tooltip("Base radius of the effect in world units.")]
        [Header("Shape and falloff")] [Min(.01f)] public float radius=.65f;
        [Tooltip("Ratio between the projection axes.")]
        [Min(.01f)] public float aspect=1f;
        [Tooltip("Additional projection size per unit of distance.")]
        [Min(0)] public float spreadPerUnit=.12f;
        [Tooltip("Amount of fading as the distance increases.")]
        [Range(0,1)] public float distanceFade=.7f;
        [Tooltip("Minimum alignment with the receiving surface normal.")]
        [Range(0,1)] public float minimumFacing=.25f;
        readonly RaycastHit[] hits=new RaycastHit[32];
        MaterialPropertyBlock block;
        static readonly int Fade=Shader.PropertyToID("_PSXProjectionFade");
        void OnEnable()
        {
            Refresh();
        }
        void LateUpdate()
        {
            Refresh();
        }
        void OnDisable()
        {
            if(projectionRenderer!=null && projectionRenderer.transform!=transform) projectionRenderer.enabled=false;
        }
        public void Refresh()
        {
            if(projectionRenderer==null || projectionRenderer.transform==transform) return;
            if(!Application.isPlaying) Physics.SyncTransforms();
            var origin=transform.TransformPoint(localOriginOffset);
            var dir=direction==CastDirection.Down?Vector3.down:transform.forward;
            float limit=Mathf.Max(.01f,maxDistance);
            int count=Physics.RaycastNonAlloc(origin,dir,hits,limit,receiverLayers,QueryTriggerInteraction.Ignore);
            int best=-1;
            float nearest=float.PositiveInfinity;
            for(int i=0;i<count;i++)
            {
                var hit=hits[i];
                if(hit.collider==null) continue;
                var t=hit.collider.transform;
                if(t==transform || t.IsChildOf(transform)) continue;
                if(hit.distance<nearest)
                {
                    nearest=hit.distance;
                    best=i;
                }
            }
            if(best<0 || Vector3.Dot(hits[best].normal,-dir)<minimumFacing)
            {
                projectionRenderer.enabled=false;
                return;
            }
            var h=hits[best];
            var tr=projectionRenderer.transform;
            var rotation=Quaternion.FromToRotation(Vector3.forward,h.normal);
            var pos=h.point+h.normal*Mathf.Max(0,surfaceOffset);
            if((tr.position-pos).sqrMagnitude>1e-10f || Quaternion.Angle(tr.rotation,rotation)>.001f) tr.SetPositionAndRotation(pos,rotation);
            float r=Mathf.Max(.01f,radius+nearest*Mathf.Max(0,spreadPerUnit));
            var parent=tr.parent;
            float sx=parent!=null?parent.TransformVector(tr.localRotation*Vector3.right).magnitude:1f;
            float sy=parent!=null?parent.TransformVector(tr.localRotation*Vector3.up).magnitude:1f;
            var scale=new Vector3(2*r/Mathf.Max(.0001f,sx),2*r*Mathf.Max(.01f,aspect)/Mathf.Max(.0001f,sy),1);
            if((tr.localScale-scale).sqrMagnitude>1e-10f) tr.localScale=scale;
            if(block==null) block=new MaterialPropertyBlock();
            projectionRenderer.GetPropertyBlock(block);
            block.SetFloat(Fade,1-Mathf.Clamp01(distanceFade)*Mathf.Clamp01(nearest/limit));
            projectionRenderer.SetPropertyBlock(block);
            projectionRenderer.enabled=true;
        }
        void OnDrawGizmosSelected()
        {
            Gizmos.color=Color.yellow;
            var origin=transform.TransformPoint(localOriginOffset);
            Gizmos.DrawLine(origin,origin+(direction==CastDirection.Down?Vector3.down:transform.forward)*maxDistance);
        }
    }
}
