using UnityEngine.Scripting.APIUpdating;
using UnityEngine;
namespace EB.PSXFramework
{
    [DisallowMultipleComponent, AddComponentMenu("PSX Ultimate Framework/Lighting/Light Flicker")]
    [MovedFrom("PSXFramework")]
    public sealed class PSXLightFlicker : MonoBehaviour
    {
        public enum Pattern
        {
            Smooth, Fluorescent, Pulse, Broken
        }
        [Tooltip("Animation pattern of the flicker.")]
        [Header("Animation")] public Pattern pattern=Pattern.Fluorescent;
        [Tooltip("Intensity variation of the flicker pattern.")]
        [Range(0,1)] public float amount=.65f;
        [Tooltip("Flicker animation frequency.")]
        [Min(.01f)] public float speed=7f;
        [Tooltip("Offsets the flicker animation phase.")]
        public float phase=0f;
        [Tooltip("Optional native Unity Light affected by flicker.")]
        [Header("Optional targets")] public Light targetLight;
        [Tooltip("Visual effect renderers receiving the flicker multiplier.")]
        public Renderer[] effectRenderers=new Renderer[0];
        static readonly int Multiplier=Shader.PropertyToID("_PSXLightMultiplier");
        MaterialPropertyBlock block;
        Light capturedLight;
        float baseIntensity;
        public float Evaluate()
        {
            if(!Application.isPlaying || !isActiveAndEnabled) return 1f;
            float t=Time.time*Mathf.Max(.01f,speed)+phase;
            float n=Mathf.PerlinNoise(t,17.37f), v;
            switch(pattern)
            {
                case Pattern.Pulse: v=.5f+.5f*Mathf.Sin(t*6.2831853f);
                break;
                case Pattern.Broken: v=Mathf.PerlinNoise(Mathf.Floor(t)*.71f,3.19f)>.48f?1f:0f;
                break;
                case Pattern.Fluorescent: v=n>.38f?1f:.1f+.35f*n;
                break;
                default: v=n;
                break;
            }
            return Mathf.Lerp(1f,Mathf.Clamp01(v),Mathf.Clamp01(amount));
        }
        void OnEnable()
        {
            Capture();
        }
        void Capture()
        {
            if(capturedLight==targetLight) return;
            if(capturedLight!=null) capturedLight.intensity=baseIntensity;
            capturedLight=targetLight;
            if(capturedLight!=null) baseIntensity=capturedLight.intensity;
        }
        void LateUpdate()
        {
            Capture();
            Apply(Evaluate());
        }
        void Apply(float value)
        {
            if(capturedLight!=null) capturedLight.intensity=baseIntensity*value;
            if(effectRenderers==null) return;
            if(block==null) block=new MaterialPropertyBlock();
            foreach(var r in effectRenderers) if(r!=null)
            {
                r.GetPropertyBlock(block);
                block.SetFloat(Multiplier,value);
                r.SetPropertyBlock(block);
            }
        }
        void OnDisable()
        {
            Apply(1);
            capturedLight=null;
        }
    }
}
