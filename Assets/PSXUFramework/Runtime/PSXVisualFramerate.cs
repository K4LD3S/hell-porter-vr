using UnityEngine.Scripting.APIUpdating;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
namespace EB.PSXFramework
{
    [DisallowMultipleComponent, RequireComponent(typeof(Camera))]
    [AddComponentMenu("PSX Ultimate Framework/Media/Visual Framerate")]
    [MovedFrom("PSXFramework")]
    public sealed class PSXVisualFramerate : MonoBehaviour
    {
        [Header("Frame pacing")]
        [Range(1,60), Tooltip("Displayed scene updates per second. Simulation, input and UI continue normally.")] public int framesPerSecond=15;
        RTHandle history;
        bool valid;
        double nextCapture;
        int previousRate;
        int lastCaptureFrame=-1;
        public int LastCaptureFrame => lastCaptureFrame;
        public void ResetHistory()
        {
            valid=false;
            nextCapture=0;
            lastCaptureFrame=-1;
        }
        void OnDisable()
        {
            history?.Release();
            history=null;
            ResetHistory();
        }
        void OnDestroy()
        {
            OnDisable();
        }
        internal void Record(RenderGraph graph, ContextContainer frameData)
        {
            var buffers=frameData.Get<UniversalResourceData>();
            if(buffers.isActiveTargetBackBuffer||!buffers.activeColorTexture.IsValid())
            {
                ResetHistory();
                return;
            }
            var camera=frameData.Get<UniversalCameraData>();
            var src=buffers.activeColorTexture;
            var sourceDesc=graph.GetTextureDesc(src);
            var d=camera.cameraTargetDescriptor;
            // This initial implementation supports a single, fixed-resolution 2D base camera.
            if(d.dimension!=TextureDimension.Tex2D||d.volumeDepth!=1||d.useDynamicScale||d.msaaSamples>1||sourceDesc.msaaSamples!=MSAASamples.None)
            {
                ResetHistory();
                return;
            }
            if(sourceDesc.width>0&&sourceDesc.height>0)
            {
                d.width=sourceDesc.width;
                d.height=sourceDesc.height;
            }
            d.graphicsFormat=sourceDesc.colorFormat;
            d.depthBufferBits=0;
            d.depthStencilFormat=UnityEngine.Experimental.Rendering.GraphicsFormat.None;
            d.msaaSamples=1;
            d.bindMS=false;
            d.useMipMap=false;
            d.autoGenerateMips=false;
            d.enableRandomWrite=false;
            d.memoryless=RenderTextureMemoryless.None;
            if(RenderingUtils.ReAllocateHandleIfNeeded(ref history,d,FilterMode.Point,TextureWrapMode.Clamp,name:"PSX Visual Frame History"))ResetHistory();
            if(history==null||history.rt==null)
            {
                ResetHistory();
                return;
            }
            int rate=Mathf.Clamp(framesPerSecond,1,60);
            if(previousRate!=rate)
            {
                previousRate=rate;
                ResetHistory();
            }
            double now=Time.unscaledTimeAsDouble, interval=1.0/rate;
            bool capture=!valid||now>=nextCapture;
            var held=graph.ImportTexture(history);
            if(capture)
            {
                // Imported history is written only on capture frames. The live source is already the correct output.
                graph.AddBlitPass(src,held,Vector2.one,Vector2.zero,passName:"PSX Capture Visual Frame");
                if(!valid)nextCapture=now+interval;
                else nextCapture+=interval*(System.Math.Floor(System.Math.Max(0,now-nextCapture)/interval)+1);
                valid=true;
                lastCaptureFrame=Time.frameCount;
            }
            else
            {
                var outputDesc=sourceDesc;
                outputDesc.name="PSX Held Visual Frame";
                outputDesc.clearBuffer=false;
                outputDesc.depthBufferBits=DepthBits.None;
                outputDesc.msaaSamples=MSAASamples.None;
                outputDesc.bindTextureMS=false;
                var output=graph.CreateTexture(outputDesc);
                graph.AddBlitPass(held,output,Vector2.one,Vector2.zero,passName:"PSX Present Held Frame");
                buffers.cameraColor=output;
            }
        }
    }
    // Stateless pass; history belongs to the individual camera component, not the renderer asset.
    internal sealed class PSXVisualFrameratePass : ScriptableRenderPass
    {
        internal PSXVisualFrameratePass()
        {
            renderPassEvent=RenderPassEvent.BeforeRenderingPostProcessing;
            requiresIntermediateTexture=true;
        }
        public override void RecordRenderGraph(RenderGraph graph,ContextContainer frameData)
        {
            var c=frameData.Get<UniversalCameraData>().camera;
            if(c!=null&&c.TryGetComponent<PSXVisualFramerate>(out var limiter)&&limiter.isActiveAndEnabled)limiter.Record(graph,frameData);
        }
    }
}
