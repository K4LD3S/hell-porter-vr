using UnityEngine.Scripting.APIUpdating;
using UnityEngine;
namespace EB.PSXFramework
{
    // Optional test-only component; no gameplay or external assets.
    [AddComponentMenu("PSX Ultimate Framework/Media/Demo Motion")]
    [MovedFrom("PSXFramework")]
    public sealed class PSXMediaDemoMotion:MonoBehaviour
    {
        [Header("Test motion")]
        [Tooltip("Rotation speed, movement amplitude and frequency of the demo cube.")]
        public float rotationSpeed=90,amplitude=1.2f,frequency=.7f;
        [Tooltip("Generate an original test tone in Play Mode.")]
        public bool generateTestSound=true;
        Vector3 origin;
        Quaternion rotation;
        double started;
        AudioSource source;
        AudioClip clip;
        void OnEnable()
        {
            origin=transform.localPosition;
            rotation=transform.localRotation;
            started=Time.unscaledTimeAsDouble;
            if(!generateTestSound||!TryGetComponent(out source))return;
            const int sr=22050,len=sr*4;
            float[] wave=new float[len];
            for(int i=0;i<len;i++)
            {
                double t=(double)i/sr,beat=t%.5,env=System.Math.Exp(-beat*8)*System.Math.Min(1,beat*100);
                double f=220*System.Math.Pow(2,((i/(sr/2))%8)*2/12.0);
                wave[i]=(float)(env*(System.Math.Sin(t*f*2*System.Math.PI)*.20+System.Math.Sin(t*f*4*System.Math.PI)*.05));
            }
            clip=AudioClip.Create("PSX original test tone",len,1,sr,false);
            clip.SetData(wave,0);
            source.clip=clip;
            source.loop=true;
            source.Play();
        }
        void Update()
        {
            float t=(float)(Time.unscaledTimeAsDouble-started);
            transform.localPosition=origin+Vector3.right*Mathf.Sin(t*frequency*2*Mathf.PI)*amplitude;
            transform.localRotation=rotation*Quaternion.Euler(t*rotationSpeed*.5f,t*rotationSpeed,0);
        }
        void OnDisable()
        {
            if(source!=null&&source.clip==clip)
            {
                source.Stop();
                source.clip=null;
            }
            if(clip!=null)Destroy(clip);
            clip=null;
        }
    }
}
