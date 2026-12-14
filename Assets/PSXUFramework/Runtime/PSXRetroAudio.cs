using UnityEngine.Scripting.APIUpdating;
using System;
using UnityEngine;
namespace EB.PSXFramework
{
    [MovedFrom("PSXFramework")]
    public enum PSXAudioPreset
    {
        Clean, PSX, EightBit, Radio, Tape, Underwater, Custom
    }
    [DisallowMultipleComponent, AddComponentMenu("PSX Ultimate Framework/Media/Retro Audio")]
    [MovedFrom("PSXFramework")]
    public sealed class PSXRetroAudio:MonoBehaviour
    {
        [Header("Preset and mix"), Tooltip("Select an audio preset, or Custom for manual controls.")]
        public PSXAudioPreset preset=PSXAudioPreset.PSX;
        [Range(0,1), Tooltip("Dry/wet mix; zero bypasses the DSP.")] public float mix=1;
        [Header("Digital degradation"), Range(2,16), Tooltip("Quantization resolution in bits.")] public int bitDepth=12;
        [Range(1000,48000), Tooltip("Sample-and-hold rate, not the device output rate.")] public int sampleRate=22050;
        [Header("Filters"), Range(0,12000), Tooltip("High-pass cutoff; zero disables this filter.")] public float highPassHz=0;
        [Range(100,22000), Tooltip("Low-pass cutoff for muffled audio.")] public float lowPassHz=9000;
        [Header("Saturation and output"), Range(0,1), Tooltip("Pre-quantization saturation.")] public float drive=.08f;
        [Range(0,.2f), Tooltip("Signal-relative, curved noise level. Zero disables it; silence does not produce hiss.")] public float noise=0;
        [Range(0,1.5f), Tooltip("Processed signal output gain.")] public float outputGain=1;
        // A complete immutable snapshot is published from the main thread. No Unity calls or allocation in DSP callback.
        sealed class Settings
        {
            public readonly int rate,outputRate,bits;
            public readonly float wet,hp,lp,drive,noise,gain;
            public Settings(int r,int o,int b,float w,float h,float l,float d,float n,float g)
            {
                rate=r;
                outputRate=o;
                bits=b;
                wet=w;
                hp=h;
                lp=l;
                drive=d;
                noise=n;
                gain=g;
            }
            public bool Matches(int r,int o,int b,float w,float h,float l,float d,float n,float g)=>rate==r&&outputRate==o&&bits==b&&wet==w&&hp==h&&lp==l&&drive==d&&noise==n&&gain==g;
        }
        volatile Settings settings;
        const int MaxChannels=32;
        readonly float[] held=new float[MaxChannels], low=new float[MaxChannels], high=new float[MaxChannels], envelope=new float[MaxChannels], noiseFilter=new float[MaxChannels];
        double phase=1;
        int lastChannels,lastRate;
        uint rng=123456789u;
        PSXAudioPreset applied=(PSXAudioPreset)(-1);
        int hardwareRate=48000;
        void OnEnable()
        {
            hardwareRate=AudioSettings.outputSampleRate;
            AudioSettings.OnAudioConfigurationChanged+=AudioChanged;
            applied=preset;
            Publish();
        }
        void OnDisable()
        {
            AudioSettings.OnAudioConfigurationChanged-=AudioChanged;
            settings=null;
        }
        void AudioChanged(bool changed)
        {
            hardwareRate=AudioSettings.outputSampleRate;
            Publish();
        }
        void Update()
        {
            if(preset!=applied)
            {
                ApplyPreset(preset);
            }
            Publish();
        }
        public void ApplyPreset(PSXAudioPreset p)
        {
            preset=applied=p;
            switch(p)
            {
                case PSXAudioPreset.Clean:mix=0;
                bitDepth=16;
                sampleRate=48000;
                highPassHz=0;
                lowPassHz=22000;
                drive=noise=0;
                break;
                case PSXAudioPreset.PSX:mix=1;
                bitDepth=12;
                sampleRate=22050;
                highPassHz=0;
                lowPassHz=9000;
                drive=.08f;
                noise=0;
                break;
                case PSXAudioPreset.EightBit:mix=1;
                bitDepth=8;
                sampleRate=11025;
                highPassHz=0;
                lowPassHz=5000;
                drive=.12f;
                noise=.015f;
                break;
                case PSXAudioPreset.Radio:mix=1;
                bitDepth=8;
                sampleRate=12000;
                highPassHz=400;
                lowPassHz=3100;
                drive=.35f;
                noise=.055f;
                break;
                case PSXAudioPreset.Tape:mix=1;
                bitDepth=12;
                sampleRate=24000;
                highPassHz=70;
                lowPassHz=5500;
                drive=.18f;
                noise=.035f;
                break;
                case PSXAudioPreset.Underwater:mix=1;
                bitDepth=12;
                sampleRate=16000;
                highPassHz=0;
                lowPassHz=650;
                drive=.02f;
                noise=0;
                break;
            }
            if(Application.isPlaying)Publish();
        }
        void Publish()
        {
            int o=Mathf.Max(1000,hardwareRate),r=Mathf.Clamp(sampleRate,1000,o),b=Mathf.Clamp(bitDepth,2,16);
            float w=Mathf.Clamp01(mix),h=Mathf.Clamp(highPassHz,0,o*.45f),l=Mathf.Clamp(lowPassHz,100,o*.45f),d=Mathf.Clamp01(drive),n=Mathf.Clamp(noise,0,.2f),g=Mathf.Clamp(outputGain,0,1.5f);
            var s=settings;
            if(s==null||!s.Matches(r,o,b,w,h,l,d,n,g))settings=new Settings(r,o,b,w,h,l,d,n,g);
        }
        static float Clamp(float x)=>x<-1?-1:x>1?1:x;
        float RandomSigned()
        {
            rng^=rng<<13;
            rng^=rng>>17;
            rng^=rng<<5;
            return (rng&0xFFFFFF)/8388607.5f-1f;
        }
        void OnAudioFilterRead(float[] data,int channels)
        {
            var s=settings;
            if(s==null||channels<1||channels>MaxChannels)return;
            if(lastChannels!=channels||lastRate!=s.outputRate)
            {
                Array.Clear(held,0,MaxChannels);
                Array.Clear(low,0,MaxChannels);
                Array.Clear(high,0,MaxChannels);
                Array.Clear(envelope,0,MaxChannels);
                Array.Clear(noiseFilter,0,MaxChannels);
                phase=1;
                lastChannels=channels;
                lastRate=s.outputRate;
            }
            if(s.wet<=0)
            {
                phase=1;
                Array.Clear(envelope,0,MaxChannels);
                Array.Clear(noiseFilter,0,MaxChannels);
                return;
            }
            float a=(float)(1-Math.Exp(-2*Math.PI*s.lp/s.outputRate)),h=(float)(1-Math.Exp(-2*Math.PI*s.hp/s.outputRate));
            // Peak noise is capped relative to the source envelope, with a quadratic control.
            float release=(float)Math.Exp(-1.0/(.025*s.outputRate));
            float noiseScale=2*s.noise*s.noise;
            float levels=(1<<(s.bits-1))-1, pre=1+s.drive*8;
            double step=(double)s.rate/s.outputRate;
            for(int i=0;i+channels<=data.Length;i+=channels)
            {
                bool take=phase>=1;
                if(take)phase-=Math.Floor(phase);
                phase+=step;
                for(int c=0;c<channels;c++)
                {
                    float dry=data[i+c];
                    if(take)
                    {
                        float x=Clamp(dry*pre);
                        held[c]=(float)Math.Round(x*levels)/levels;
                    }
                    float v=held[c];
                    if(s.hp>0)
                    {
                        high[c]+=h*(v-high[c]);
                        v-=high[c];
                    }
                    else high[c]=0;
                    low[c]+=a*(v-low[c]);
                    // Track the original source before saturation. Noise follows quiet signals and decays in silence.
                    envelope[c]=Math.Max(Math.Abs(dry),envelope[c]*release);
                    float hiss=0;
                    if(noiseScale>0 && envelope[c]>.0001f)
                    {
                        noiseFilter[c]+=a*(RandomSigned()-noiseFilter[c]);
                        hiss=noiseFilter[c]*noiseScale*Math.Max(0,envelope[c]-.0001f);
                    }
                    else noiseFilter[c]=0;
                    v=Clamp((low[c]+hiss)*s.gain);
                    data[i+c]=dry+(v-dry)*s.wet;
                }
            }
        }
    }
}
