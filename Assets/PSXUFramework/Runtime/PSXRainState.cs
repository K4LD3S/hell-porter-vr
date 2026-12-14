using System.Collections.Generic;
using UnityEngine;
namespace EB.PSXFramework
{
    // Global visual signal only. No rain collision or per-drop allocation.
    internal static class PSXRainState
    {
        static readonly List<PSXAtmosphericEmitter> emitters = new List<PSXAtmosphericEmitter>();
        static readonly int RainId = Shader.PropertyToID("_PSXGlobalRain");
        static float last = -1f;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            emitters.Clear();
            last = 0;
            Shader.SetGlobalFloat(RainId, 0);
        }
        internal static void Register(PSXAtmosphericEmitter e)
        {
            if (!emitters.Contains(e)) emitters.Add(e);
            Publish();
        }
        internal static void Remove(PSXAtmosphericEmitter e)
        {
            emitters.Remove(e);
            Publish();
        }
        internal static void Publish()
        {
            float rain = 0;
            for(int i=emitters.Count-1;i>=0;i--)
            {
                var e=emitters[i];
                if(e==null || !e.isActiveAndEnabled)
                {
                    emitters.RemoveAt(i);
                    continue;
                }
                if(e.preset==PSXAtmosphericPreset.Rain && e.affectGlobalRain)
                rain=Mathf.Max(rain,Mathf.Clamp01(e.intensity)*Mathf.Clamp01(e.particlesPerSecond/650f));
            }
            if(!Mathf.Approximately(last,rain))
            {
                last=rain;
                Shader.SetGlobalFloat(RainId,rain);
            }
        }
    }
}
