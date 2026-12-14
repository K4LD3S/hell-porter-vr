using UnityEngine.Scripting.APIUpdating;
using System.Collections.Generic;
using UnityEngine;
namespace EB.PSXFramework
{
    // A small, global, opt-in lighting budget for PSX materials. No real Unity Light is required.
    [ExecuteAlways, DisallowMultipleComponent, AddComponentMenu("PSX Ultimate Framework/Lighting/Fake Light")]
    [MovedFrom("PSXFramework")]
    public sealed class PSXFakeLight : MonoBehaviour
    {
        public enum Shape
        {
            Point, Spot
        }
        public const int MaxLights = 8;
        [Tooltip("Color and optional HDR intensity of the artificial light.")]
        [Header("Appearance"), ColorUsage(false, true)] public Color color = new Color(1f, .76f, .42f);
        [Tooltip("Brightness of the fake light contribution.")]
        [Min(0)] public float intensity = 1.5f;
        [Tooltip("Maximum influence distance of the fake light.")]
        [Min(.01f)] public float range = 6f;
        [Range(0,1), Tooltip("0 = Lambert; 1 = no normal dependence.")] public float normalWrap = .15f;
        [Tooltip("Procedural particle silhouette.")]
        [Header("Shape")] public Shape shape = Shape.Point;
        [Tooltip("Outer cone angle in degrees for a spot light.")]
        [Range(1,179)] public float outerAngle = 65f;
        [Tooltip("Inner cone as a fraction of the outer cone.")]
        [Range(0,1)] public float innerFraction = .65f;
        [Tooltip("Higher priority is preferred when competing for a limited active slot or region.")]
        [Header("Budget and animation")] public int priority;
        [Tooltip("Optional component that animates the light intensity.")]
        public PSXLightFlicker flicker;
        static readonly List<PSXFakeLight> Active = new List<PSXFakeLight>();
        static readonly PSXFakeLight[] Selected = new PSXFakeLight[MaxLights];
        static readonly Vector4[] Positions = new Vector4[MaxLights], Colors = new Vector4[MaxLights], Directions = new Vector4[MaxLights], Options = new Vector4[MaxLights];
        static readonly int CountId = Shader.PropertyToID("_PSXFakeLightCount"), PositionId = Shader.PropertyToID("_PSXFakeLightPositionRange"), ColorId = Shader.PropertyToID("_PSXFakeLightColor"), DirectionId = Shader.PropertyToID("_PSXFakeLightDirectionOuter"), OptionId = Shader.PropertyToID("_PSXFakeLightOptions");
        public static int PublishedCount
        {
            get;
            private set;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Active.Clear();
            System.Array.Clear(Selected,0,Selected.Length);
            PublishedCount=0;
            Shader.SetGlobalFloat(CountId,0);
        }
        void Register()
        {
            if (!Active.Contains(this)) Active.Add(this);
        }
        void OnEnable()
        {
            Register();
            Publish();
        }
        void OnDisable()
        {
            Active.Remove(this);
            Publish();
        }
        void LateUpdate()
        {
            Register();
            // One upload per frame from the first live controller, regardless of number of lights.
            while (Active.Count>0 && (Active[0]==null || !Active[0].isActiveAndEnabled)) Active.RemoveAt(0);
            if (Active.Count>0 && Active[0]==this) Publish();
        }
        static void Publish()
        {
            int count=0;
            for(int i=0;i<Active.Count;i++)
            {
                var light=Active[i];
                if(light==null || !light.isActiveAndEnabled || light.intensity<=0 || light.range<=0) continue;
                int insert=count;
                while(insert>0 && Selected[insert-1].priority<light.priority) insert--;
                if(insert>=MaxLights) continue;
                for(int j=Mathf.Min(count,MaxLights-1);j>insert;j--) Selected[j]=Selected[j-1];
                Selected[insert]=light;
                count=Mathf.Min(count+1,MaxLights);
            }
            for(int i=0;i<count;i++)
            {
                var l=Selected[i];
                var p=l.transform.position;
                var d=l.transform.forward;
                var c=QualitySettings.activeColorSpace==ColorSpace.Linear?l.color.linear:l.color;
                float gain=Mathf.Max(0,l.intensity)*(l.flicker!=null && l.flicker.isActiveAndEnabled?l.flicker.Evaluate():1f);
                float halfAngle=Mathf.Clamp(l.outerAngle,1,179)*.5f*Mathf.Deg2Rad;
                Positions[i]=new Vector4(p.x,p.y,p.z,Mathf.Max(.01f,l.range));
                Colors[i]=new Vector4(c.r*gain,c.g*gain,c.b*gain,Mathf.Clamp01(l.normalWrap));
                Directions[i]=new Vector4(d.x,d.y,d.z,Mathf.Cos(halfAngle));
                Options[i]=new Vector4(l.shape==Shape.Spot?1:0,Mathf.Cos(halfAngle*Mathf.Clamp01(l.innerFraction)),0,0);
            }
            for(int i=count;i<MaxLights;i++) Selected[i]=null;
            if(count>0)
            {
                Shader.SetGlobalVectorArray(PositionId,Positions);
                Shader.SetGlobalVectorArray(ColorId,Colors);
                Shader.SetGlobalVectorArray(DirectionId,Directions);
                Shader.SetGlobalVectorArray(OptionId,Options);
            }
            Shader.SetGlobalFloat(CountId,count);
            PublishedCount=count;
        }
        void OnDrawGizmosSelected()
        {
            Gizmos.color=color;
            Gizmos.DrawWireSphere(transform.position,Mathf.Max(.01f,range));
            if(shape==Shape.Spot) Gizmos.DrawLine(transform.position,transform.position+transform.forward*range);
        }
    }
}
