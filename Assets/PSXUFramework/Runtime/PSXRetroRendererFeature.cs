using UnityEngine.Scripting.APIUpdating;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
namespace EB.PSXFramework
{
    [MovedFrom("PSXFramework")]
    public sealed class PSXRetroRendererFeature : ScriptableRendererFeature
    {
        [Header("Renderer settings"), SerializeField, Tooltip("Retro Screen shader. Assigned by default when adding this feature.")] private Shader screenShader;
        private Material screenMaterial;
        private Material fogMaterial;
        private RetroPass pass;
        private FogPass fogPass;
        private StylePass stylePass;
        private AnalogPass analogPass;
        private VHSPass vhsPass;
        private ScreenEffectsPass screenEffectsPass;
        private PSXVisualFrameratePass visualFrameratePass;
        [SerializeField, Tooltip("Copies opaque depth before water. Disable on renderers that never draw PSX water to save a full-screen pass.")] private bool waterDepthCapture = true;
        private WaterDepthPass waterDepthPass;
        private int waterDepthShaderPass = -1;
        public void SetShader(Shader shader)
        {
            screenShader = shader;
        }
        public override void Create()
        {
            CoreUtils.Destroy(screenMaterial);
            CoreUtils.Destroy(fogMaterial);
            if (screenShader == null) screenShader = Shader.Find("PSX Framework/Retro Screen");
            screenMaterial = screenShader != null ? CoreUtils.CreateEngineMaterial(screenShader) : null;
            fogMaterial = screenShader != null ? CoreUtils.CreateEngineMaterial(screenShader) : null;
            visualFrameratePass = new PSXVisualFrameratePass();
            waterDepthShaderPass = screenMaterial != null ? screenMaterial.FindPass("WaterDepthCapture") : -1;
            waterDepthPass = new WaterDepthPass
            {
                renderPassEvent = (RenderPassEvent)((int)RenderPassEvent.BeforeRenderingTransparents - 1), requiresIntermediateTexture = true
            };
            waterDepthPass.ConfigureInput(ScriptableRenderPassInput.Depth);
            fogPass = new FogPass
            {
                renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing, requiresIntermediateTexture = true
            };
            fogPass.ConfigureInput(ScriptableRenderPassInput.Depth);
            stylePass = new StylePass
            {
                renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing, requiresIntermediateTexture = true
            };
            vhsPass = new VHSPass
            {
                renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing, requiresIntermediateTexture = true
            };
            screenEffectsPass = new ScreenEffectsPass
            {
                renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing, requiresIntermediateTexture = true
            };
            analogPass = new AnalogPass
            {
                renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing, requiresIntermediateTexture = true
            };
            pass = new RetroPass
            {
                renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing, requiresIntermediateTexture = true
            };
        }
        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (screenMaterial == null || !screenMaterial.shader.isSupported || pass == null) return;
            var camera = renderingData.cameraData;
            // Water is a scene material, not a volume effect. Capture before transparents even
            // when post-processing is disabled. Do not touch the validated Fog path.
            if (waterDepthCapture && waterDepthShaderPass >= 0 && waterDepthPass != null && camera.renderType == CameraRenderType.Base &&
            (camera.cameraType == CameraType.Game || camera.cameraType == CameraType.SceneView))
            {
                waterDepthPass.Prepare(screenMaterial, waterDepthShaderPass);
                renderer.EnqueuePass(waterDepthPass);
            }
            if (!camera.postProcessEnabled || (camera.cameraType != CameraType.Game && camera.cameraType != CameraType.SceneView) ||
            camera.renderType != CameraRenderType.Base || !camera.resolveFinalTarget) return;
            var stack = VolumeManager.instance.stack;
            var fog = stack.GetComponent<PSXFogVolume>();
            // A zone is a scene object, not a distance fog intensity override.
            bool localFog = fog != null && fog.localInfluence.value > .0001f && PSXLocalFog.HasZone(camera.camera);
            if (fogMaterial != null && fog != null && (fog.IsActive() || localFog))
            {
                fogPass.ConfigureInput(ScriptableRenderPassInput.Depth);
                fogPass.Prepare(fogMaterial, fog, waterDepthCapture);
                renderer.EnqueuePass(fogPass);
                // Keep the depth diagnostic readable, without pixelation or quantization.
                if (fog.IsActive() && fog.depthPreview.value) return;
            }
            if (stylePass.Prepare(screenMaterial, stack)) renderer.EnqueuePass(stylePass);
            var effect = stack.GetComponent<PSXRetroVolume>();
            if (effect != null && effect.IsActive())
            {
                pass.Prepare(screenMaterial, effect);
                renderer.EnqueuePass(pass);
            }
            if (vhsPass.Prepare(screenMaterial, stack)) renderer.EnqueuePass(vhsPass);
            if (analogPass.Prepare(screenMaterial, stack)) renderer.EnqueuePass(analogPass);
            if (screenEffectsPass != null && screenEffectsPass.Prepare(screenMaterial, stack)) renderer.EnqueuePass(screenEffectsPass);
            if (Application.isPlaying && camera.cameraType == CameraType.Game && visualFrameratePass != null && camera.camera.TryGetComponent<PSXVisualFramerate>(out var frameHold) && frameHold.isActiveAndEnabled) renderer.EnqueuePass(visualFrameratePass);
        }
        protected override void Dispose(bool disposing)
        {
            CoreUtils.Destroy(screenMaterial);
            CoreUtils.Destroy(fogMaterial);
            screenMaterial = null;
            fogMaterial = null;
            fogPass = null;
            pass = null;
            vhsPass = null;
            visualFrameratePass = null;
            stylePass = null;
            analogPass = null;
            screenEffectsPass = null;
            waterDepthPass = null;
            waterDepthShaderPass = -1;
        }
        // A separate color texture is intentional: the transparent draw can still use/write
        // the real depth attachment, without sampling that same attachment simultaneously.
        private sealed class WaterDepthPass : ScriptableRenderPass
        {
            private static readonly int WaterDepthId = Shader.PropertyToID("_PSXWaterDepthCapture");
            private Material material;
            private int shaderPass;
            private bool warned;
            public void Prepare(Material m, int index)
            {
                material = m;
                shaderPass = index;
            }
            private sealed class CaptureData
            {
                public TextureHandle depth;
                public Material material;
                public int shaderPass;
                public bool valid;
            }
            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
            {
                var buffers = frameData.Get<UniversalResourceData>();
                if (material == null || shaderPass < 0 || buffers.isActiveTargetBackBuffer || !buffers.activeColorTexture.IsValid()) return;
                var depth = buffers.activeDepthTexture;
                bool attachment = depth.IsValid() && graph.GetTextureDesc(depth).msaaSamples == MSAASamples.None;
                if (!attachment) depth = buffers.cameraDepthTexture;
                bool valid = depth.IsValid() && graph.GetTextureDesc(depth).msaaSamples == MSAASamples.None;
                if (!valid && !warned)
                Debug.LogWarning("PSX Water: opaque depth unavailable before transparents. Enable Depth Texture, After Opaques and disable MSAA for diagnosis.");
                warned = !valid;
                var desc = graph.GetTextureDesc(buffers.activeColorTexture);
                desc.name = "PSX Water Linear Depth";
                desc.depthBufferBits = DepthBits.None;
                desc.colorFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.R32_SFloat;
                desc.msaaSamples = MSAASamples.None;
                desc.bindTextureMS = false;
                desc.useMipMap = false;
                desc.autoGenerateMips = false;
                desc.enableRandomWrite = false;
                desc.filterMode = FilterMode.Point;
                desc.wrapMode = TextureWrapMode.Clamp;
                desc.clearBuffer = !valid;
                desc.clearColor = Color.black;
                var output = graph.CreateTexture(desc);
                string name = !valid ? "PSX Water Depth [Unavailable]" : attachment ? "PSX Water Depth [Opaque Attachment]" : "PSX Water Depth [URP Copy]";
                using (var builder = graph.AddRasterRenderPass<CaptureData>(name, out var data))
                {
                    data.depth = depth;
                    data.material = material;
                    data.shaderPass = shaderPass;
                    data.valid = valid;
                    if (valid) builder.UseTexture(depth, AccessFlags.Read);
                    builder.SetRenderAttachment(output, 0, AccessFlags.Write);
                    // URP's transparent DrawObjects pass declares use of global textures.
                    builder.SetGlobalTextureAfterPass(output, WaterDepthId);
                    builder.AllowPassCulling(false);
                    builder.SetRenderFunc(static (CaptureData d, RasterGraphContext context) =>
                    {
                    var props = new MaterialPropertyBlock();
                    props.SetFloat("_PSXWaterCaptureValid", d.valid ? 1f : 0f);
                    if (d.valid) props.SetTexture("_PSXWaterDepthSource", (Texture)d.depth);
                    props.SetVector("_BlitScaleBias", new Vector4(1, 1, 0, 0));
                    context.cmd.DrawProcedural(Matrix4x4.identity, d.material, d.shaderPass, MeshTopology.Triangles, 3, 1, props);
                    });
                }
            }
        }
        private sealed class FogPass : ScriptableRenderPass
        {
            private Material material;
            private Vector4 distances, height, advanced, noiseSettings;
            private Color groundColor;
            private Vector4 options;
            private Color color;
            private bool includeWater;
            private Vector4 localSettings;
            private static readonly ShaderTagId WaterFogTag = new ShaderTagId("PSXWaterFogDepth");
            public void Prepare(Material m, PSXFogVolume f, bool waterCaptureEnabled)
            {
                material = m;
                color = f.fogColor.value;
                includeWater = waterCaptureEnabled;
                float near = Mathf.Min(f.startDistance.value, f.endDistance.value);
                float far = Mathf.Max(f.startDistance.value, f.endDistance.value);
                distances = new Vector4(near, Mathf.Max(near+.01f, far), f.IsActive() ? f.intensity.value : 0f, f.dither.value);
                options = new Vector4(f.skyFog.value, f.IsActive() && f.depthPreview.value ? 1f : 0f, 0, f.horizonMatch.value);
                height = new Vector4(f.fogHeight.value,f.heightFalloff.value,f.heightInfluence.value,0);
                advanced = new Vector4(f.exponentialBlend.value,f.exponentialDensity.value,f.groundDensity.value,f.groundTop.value);
                noiseSettings = new Vector4(f.groundThickness.value,f.noiseStrength.value,f.noiseScale.value,f.noiseSpeed.value);
                groundColor = f.groundColor.value;
                localSettings = new Vector4(f.localInfluence.value,f.advancedDistance.value,0,0);
            }
            private sealed class FogDrawData
            {
                public TextureHandle colorInput, depthInput, waterSurface;
                public bool hasWaterSurface;
                public Material material;
                public Vector4 distances, height, options, advanced, noiseSettings, localSettings;
                public Color groundColor;
                public Vector4[] spheres, zoneColors, zoneSettings;
                public Color color;
            }
            // Draw only the dedicated water depth passes against the current scene depth.
            // The main camera depth stays read-only: transparent water still blends normally.
            private sealed class WaterSurfaceData
            {
                public RendererListHandle list;
            }
            private TextureHandle RecordWaterSurface(RenderGraph graph, ContextContainer frameData, UniversalResourceData buffers)
            {
                var sceneDepth = buffers.activeDepthTexture;
                if (!includeWater || !sceneDepth.IsValid() || graph.GetTextureDesc(sceneDepth).msaaSamples != MSAASamples.None)
                return default;
                var cameraData = frameData.Get<UniversalCameraData>();
                var renderingData = frameData.Get<UniversalRenderingData>();
                var lightData = frameData.Get<UniversalLightData>();
                // PSX water is drawn in the transparent queue, including its opaque variant.
                // Back-to-front matches the visible frontmost surface in overlapping meshes.
                var drawing = RenderingUtils.CreateDrawingSettings(WaterFogTag, renderingData, cameraData, lightData, SortingCriteria.CommonTransparent);
                var filtering = new FilteringSettings(RenderQueueRange.transparent, cameraData.camera.cullingMask);
                var list = graph.CreateRendererList(new RendererListParams(renderingData.cullResults, drawing, filtering));
                // Match the camera color and its single-sample depth attachment.
                var desc = graph.GetTextureDesc(buffers.activeColorTexture);
                desc.name = "PSX Fog Water Surface Depth";
                desc.depthBufferBits = DepthBits.None;
                desc.colorFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.R32_SFloat;
                desc.msaaSamples = MSAASamples.None;
                desc.bindTextureMS = false;
                desc.useMipMap = false;
                desc.autoGenerateMips = false;
                desc.enableRandomWrite = false;
                desc.filterMode = FilterMode.Point;
                desc.wrapMode = TextureWrapMode.Clamp;
                desc.clearBuffer = true;
                desc.clearColor = Color.clear;
                var surface = graph.CreateTexture(desc);
                using (var builder = graph.AddRasterRenderPass<WaterSurfaceData>("PSX Fog Water Surface", out var data))
                {
                    data.list = list;
                    builder.UseRendererList(list);
                    builder.SetRenderAttachment(surface, 0, AccessFlags.Write);
                    builder.SetRenderAttachmentDepth(sceneDepth, AccessFlags.Read);
                    builder.AllowPassCulling(false);
                    builder.SetRenderFunc(static (WaterSurfaceData d, RasterGraphContext context) =>
                    {
                    context.cmd.DrawRendererList(d.list);
                    });
                }
                return surface;
            }
            private bool warnedMissingDepth;
            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
            {
                var buffers = frameData.Get<UniversalResourceData>();
                if (buffers.isActiveTargetBackBuffer || !buffers.activeColorTexture.IsValid() || material == null) return;
                var input = buffers.activeColorTexture;
                // Prefer the actual depth attachment when it is single-sampled. This
                // avoids depending on URP's global camera-depth binding or a stale copy.
                var depth = buffers.activeDepthTexture;
                bool useAttachment = depth.IsValid() && graph.GetTextureDesc(depth).msaaSamples == MSAASamples.None;
                if (!useAttachment) depth = buffers.cameraDepthTexture;
                if (!depth.IsValid() || graph.GetTextureDesc(depth).msaaSamples != MSAASamples.None)
                {
                    if (!warnedMissingDepth)
                    {
                        Debug.LogWarning("PSX Fog: no readable single-sample depth texture. Enable Depth Texture in the active URP asset, disable MSAA for diagnosis, and check the active renderer.");
                        warnedMissingDepth = true;
                    }
                    return;
                }
                warnedMissingDepth = false;
                var waterSurface = RecordWaterSurface(graph, frameData, buffers);
                var desc = graph.GetTextureDesc(input);
                desc.name = "PSX Fog Output";
                desc.clearBuffer = false;
                desc.msaaSamples = MSAASamples.None;
                var output = graph.CreateTexture(desc);
                string passName = useAttachment ? "PSX Fog [Active Depth]" : "PSX Fog [Camera Depth Copy]";
                using (var builder = graph.AddRasterRenderPass<FogDrawData>(passName, out var data))
                {
                    data.colorInput = input;
                    data.depthInput = depth;
                    data.waterSurface = waterSurface;
                    data.hasWaterSurface = waterSurface.IsValid();
                    data.material = material;
                    data.distances = distances;
                    data.height = height;
                    data.advanced = advanced;
                    data.noiseSettings = noiseSettings;
                    data.groundColor = groundColor;
                    data.localSettings = localSettings;
                    if(localSettings.x > .0001f && PSXLocalFog.HasZone(frameData.Get<UniversalCameraData>().camera))
                    {
                        data.spheres = new Vector4[PSXLocalFog.MaxZones];
                        data.zoneColors = new Vector4[PSXLocalFog.MaxZones];
                        data.zoneSettings = new Vector4[PSXLocalFog.MaxZones];
                        data.localSettings.z = PSXLocalFog.Collect(frameData.Get<UniversalCameraData>().camera,data.spheres,data.zoneColors,data.zoneSettings);
                    }
                    else
                    {
                        data.spheres = null;
                        data.zoneColors = null;
                        data.zoneSettings = null;
                    }
                    data.options = options;
                    data.options.z = data.hasWaterSurface ? 1f : 0f;
                    data.color = color;
                    builder.UseTexture(data.colorInput, AccessFlags.Read);
                    builder.UseTexture(data.depthInput, AccessFlags.Read);
                    if (data.hasWaterSurface) builder.UseTexture(data.waterSurface, AccessFlags.Read);
                    builder.SetRenderAttachment(output, 0, AccessFlags.Write);
                    builder.SetRenderFunc(static (FogDrawData d, RasterGraphContext context) =>
                    {
                    // Resolve graph handles only while this pass executes. Both
                    // resources are explicitly declared above, and bound locally.
                    var props = new MaterialPropertyBlock();
                    props.SetTexture("_BlitTexture", (Texture)d.colorInput);
                    props.SetTexture("_PSXFogDepth", (Texture)d.depthInput);
                    props.SetTexture("_PSXFogWaterDepth", d.hasWaterSurface ? (Texture)d.waterSurface : (Texture)d.depthInput);
                    props.SetVector("_BlitScaleBias", new Vector4(1, 1, 0, 0));
                    props.SetVector("_FogDistances", d.distances);
                    props.SetVector("_FogHeight", d.height);
                    props.SetVector("_FogOptions", d.options);
                    props.SetColor("_FogColor", d.color);
                    props.SetVector("_PSXFogAdvanced",d.advanced);
                    props.SetVector("_PSXFogNoise",d.noiseSettings);
                    props.SetColor("_PSXGroundFogColor",d.groundColor);
                    props.SetVector("_PSXLocalFogSettings",d.localSettings);
                    if(d.localSettings.z > 0) {
                    props.SetVectorArray("_PSXLocalSpheres",d.spheres);
                    props.SetVectorArray("_PSXLocalColors",d.zoneColors);
                    props.SetVectorArray("_PSXLocalParams",d.zoneSettings);
                    }
                    context.cmd.DrawProcedural(Matrix4x4.identity, d.material, 1, MeshTopology.Triangles, 3, 1, props);
                    });
                }
                buffers.cameraColor = output;
            }
        }
        // Cached identifiers avoid repeated string-to-property lookups.
        private static readonly int CRTProperty = Shader.PropertyToID("_CRT");
        private static readonly int CRTBrightnessProperty = Shader.PropertyToID("_CRTBrightness");
        private static readonly int CRTDisplayProperty = Shader.PropertyToID("_CRTDisplay");
        private static readonly int PixelModeProperty = Shader.PropertyToID("_PixelMode");
        private static readonly int PixelScaleProperty = Shader.PropertyToID("_PixelScale");
        private static readonly int StyleBleachProperty = Shader.PropertyToID("_StyleBleach");
        private static readonly int StyleBloomProperty = Shader.PropertyToID("_StyleBloom");
        private static readonly int StyleGrainProperty = Shader.PropertyToID("_StyleGrain");
        private static readonly int StyleRGBSplitProperty = Shader.PropertyToID("_StyleRGBSplit");
        private static readonly int StyleVignetteProperty = Shader.PropertyToID("_StyleVignette");
        private static readonly int StyleVignetteColorProperty = Shader.PropertyToID("_StyleVignetteColor");
        private static readonly int VHSProperty = Shader.PropertyToID("_VHS");
        private static readonly int VHSColorProperty = Shader.PropertyToID("_VHSColor");
        private static readonly int VHSNoiseProperty = Shader.PropertyToID("_VHSNoise");
        private static readonly int VHSSpeedProperty = Shader.PropertyToID("_VHSSpeed");
        private sealed class StylePass : ScriptableRenderPass
        {
            private Material material;
            private MaterialPropertyBlock values;
            public bool Prepare(Material m, VolumeStack stack)
            {
                material = m;
                var v0 = stack.GetComponent<PSXBloomVolume>();
                var v1 = stack.GetComponent<PSXVignetteVolume>();
                var v2 = stack.GetComponent<PSXRGBSplitVolume>();
                var v3 = stack.GetComponent<PSXBleachVolume>();
                bool a0 = v0 != null && v0.IsActive();
                bool a1 = v1 != null && v1.IsActive();
                bool a2 = v2 != null && v2.IsActive() && v2.offset.value > 0f;
                bool a3 = v3 != null && v3.IsActive();
                if (!(a0 || a1 || a2 || a3))
                {
                    values = null;
                    return false;
                }
                // Each recorded blit keeps its own block; do not mutate one across cameras.
                values = new MaterialPropertyBlock();
                values.SetVector(StyleBloomProperty, a0 ? new Vector4(v0.intensity.value,v0.threshold.value,v0.radius.value,(float)v0.quality.value) : Vector4.zero);
                values.SetVector(StyleVignetteProperty, a1 ? new Vector4(v1.intensity.value,v1.radius.value,v1.softness.value,0) : Vector4.zero);
                values.SetVector(StyleRGBSplitProperty, a2 ? new Vector4(v2.intensity.value,v2.offset.value,v2.angle.value,(float)v2.mode.value) : Vector4.zero);
                values.SetVector(StyleBleachProperty, a3 ? new Vector4(v3.intensity.value,v3.contrast.value,v3.desaturation.value,0) : Vector4.zero);
                if (a1) values.SetColor(StyleVignetteColorProperty, v1.color.value);
                return true;
            }
            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
            {
                var buffers = frameData.Get<UniversalResourceData>();
                if (buffers.isActiveTargetBackBuffer || material == null || !buffers.activeColorTexture.IsValid()) return;
                var input = buffers.activeColorTexture;
                var desc = graph.GetTextureDesc(input);
                desc.name = "PSX Style Output";
                desc.clearBuffer = false;
                desc.msaaSamples = MSAASamples.None;
                desc.depthBufferBits = DepthBits.None;
                desc.bindTextureMS = false;
                desc.useMipMap = false;
                desc.autoGenerateMips = false;
                var output = graph.CreateTexture(desc);
                var operation = new RenderGraphUtils.BlitMaterialParameters(input, output, material, 2);
                operation.propertyBlock = values;
                graph.AddBlitPass(operation, "PSX Retro Post Processing");
                buffers.cameraColor = output;
            }
        }
        private sealed class AnalogPass : ScriptableRenderPass
        {
            private Material material;
            private MaterialPropertyBlock values;
            public bool Prepare(Material m, VolumeStack stack)
            {
                material = m;
                var crt = stack.GetComponent<PSXCRTVolume>();
                var grain = stack.GetComponent<PSXGrainVolume>();
                bool a = crt != null && crt.IsActive(), b = grain != null && grain.IsActive();
                if (!a && !b)
                {
                    values = null;
                    return false;
                }
                values = new MaterialPropertyBlock();
                values.SetVector(CRTProperty, a ? new Vector4(crt.intensity.value,crt.scanlines.value,crt.lineCount.value,crt.curvature.value) : Vector4.zero);
                values.SetVector(CRTDisplayProperty, a ? new Vector4(crt.phosphorMask.value,crt.maskPitch.value,crt.chromaticAberration.value,crt.flicker.value) : Vector4.zero);
                values.SetFloat(CRTBrightnessProperty, a ? crt.brightness.value : 1f);
                values.SetVector(StyleGrainProperty, b ? new Vector4(grain.intensity.value,grain.size.value,grain.speed.value,0) : Vector4.zero);
                return true;
            }
            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
            {
                var buffers = frameData.Get<UniversalResourceData>();
                if (buffers.isActiveTargetBackBuffer || material == null || !buffers.activeColorTexture.IsValid()) return;
                var input = buffers.activeColorTexture;
                var desc = graph.GetTextureDesc(input);
                desc.name = "PSX Analog Output";
                desc.clearBuffer = false;
                desc.msaaSamples = MSAASamples.None;
                desc.depthBufferBits = DepthBits.None;
                desc.bindTextureMS = false;
                desc.useMipMap = false;
                desc.autoGenerateMips = false;
                var output = graph.CreateTexture(desc);
                var operation = new RenderGraphUtils.BlitMaterialParameters(input, output, material, 3);
                operation.propertyBlock = values;
                graph.AddBlitPass(operation, "PSX CRT and Fine Grain");
                buffers.cameraColor = output;
            }
        }
        private sealed class VHSPass : ScriptableRenderPass
        {
            private Material material;
            private MaterialPropertyBlock values;
            public bool Prepare(Material m, VolumeStack stack)
            {
                material = m;
                var v = stack.GetComponent<PSXVHSVolume>();
                if (v == null || !v.IsActive())
                {
                    values = null;
                    return false;
                }
                values = new MaterialPropertyBlock();
                values.SetVector(VHSProperty, new Vector4(v.intensity.value,v.horizontalJitter.value,v.tracking.value,v.trackingSpeed.value));
                values.SetVector(VHSColorProperty, new Vector4(v.chromaBleed.value,v.chromaOffset.value,v.desaturation.value,v.trackingWidth.value));
                values.SetVector(VHSNoiseProperty, new Vector4(v.tapeNoise.value,v.dropouts.value,v.glitch.value,v.signalFlicker.value));
                values.SetFloat(VHSSpeedProperty, v.speed.value);
                return true;
            }
            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
            {
                var buffers = frameData.Get<UniversalResourceData>();
                if (buffers.isActiveTargetBackBuffer || material == null || !buffers.activeColorTexture.IsValid()) return;
                var input = buffers.activeColorTexture;
                var desc = graph.GetTextureDesc(input);
                desc.name = "PSX VHS Output";
                desc.clearBuffer = false;
                desc.msaaSamples = MSAASamples.None;
                desc.depthBufferBits = DepthBits.None;
                desc.bindTextureMS = false;
                desc.useMipMap = false;
                desc.autoGenerateMips = false;
                var output = graph.CreateTexture(desc);
                var operation = new RenderGraphUtils.BlitMaterialParameters(input, output, material, 4);
                operation.propertyBlock = values;
                graph.AddBlitPass(operation, "PSX VHS Signal");
                buffers.cameraColor = output;
            }
        }
        private sealed class ScreenEffectsPass : ScriptableRenderPass
        {
            private static readonly int MosaicSettingsId = Shader.PropertyToID("_MosaicSettings");
            private static readonly int MosaicColorId = Shader.PropertyToID("_MosaicColor");
            private static readonly int WobbleSettingsId = Shader.PropertyToID("_WobbleSettings");
            private static readonly int DamageSettingsId = Shader.PropertyToID("_DamageSettings");
            private static readonly int DamageColorId = Shader.PropertyToID("_DamageColor");
            private static readonly int DamageTextureSettingsId = Shader.PropertyToID("_DamageTextureSettings");
            private static readonly int DamageTextureId = Shader.PropertyToID("_DamageTexture");
            private Material material;
            private MaterialPropertyBlock values;

            public bool Prepare(Material target, VolumeStack stack)
            {
                material = target;
                var effect = stack.GetComponent<PSXScreenEffectsVolume>();
                if (effect == null || !effect.IsActive())
                {
                    values = null;
                    return false;
                }

                bool hasDamageTexture = effect.damageTexture.value != null;
                values = new MaterialPropertyBlock();
                values.SetVector(MosaicSettingsId, new Vector4(
                    effect.mosaicIntensity.value,
                    effect.mosaicCellSize.value,
                    (float)effect.mosaicShape.value,
                    effect.mosaicGap.value));
                values.SetColor(MosaicColorId, effect.mosaicBackground.value);
                values.SetVector(WobbleSettingsId, new Vector4(
                    effect.wobbleIntensity.value,
                    effect.wobbleSpeed.value,
                    effect.wobbleFrequency.value,
                    0f));
                values.SetVector(DamageSettingsId, new Vector4(
                    effect.damageIntensity.value,
                    effect.damagePulseSpeed.value,
                    effect.damageLoop.value ? 1f : 0f,
                    hasDamageTexture ? 1f : 0f));
                values.SetColor(DamageColorId, effect.damageColor.value);
                values.SetVector(DamageTextureSettingsId, new Vector4(
                    effect.damageTextureBlend.value,
                    effect.damageTextureTiling.value,
                    effect.damagePixelSize.value,
                    0f));
                values.SetTexture(DamageTextureId, hasDamageTexture ? effect.damageTexture.value : Texture2D.whiteTexture);
                return true;
            }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
            {
                var buffers = frameData.Get<UniversalResourceData>();
                if (buffers.isActiveTargetBackBuffer || material == null || values == null || !buffers.activeColorTexture.IsValid()) return;
                var input = buffers.activeColorTexture;
                var desc = graph.GetTextureDesc(input);
                desc.name = "PSX Screen Effects Output";
                desc.clearBuffer = false;
                desc.msaaSamples = MSAASamples.None;
                desc.depthBufferBits = DepthBits.None;
                desc.bindTextureMS = false;
                desc.useMipMap = false;
                desc.autoGenerateMips = false;
                var output = graph.CreateTexture(desc);
                var operation = new RenderGraphUtils.BlitMaterialParameters(input, output, material, 6);
                operation.propertyBlock = values;
                graph.AddBlitPass(operation, "PSX Mosaic, Wobble and Damage");
                buffers.cameraColor = output;
            }
        }

        private sealed class RetroPass : ScriptableRenderPass
        {
            private Material material;
            private float pixelMode, pixelScale;
            private float intensity, pixels, bits, dither, pixelation, quantization, pattern, patternScale;
            private static readonly int StrengthId = Shader.PropertyToID("_Strength");
            private static readonly int PixelsId = Shader.PropertyToID("_Pixels");
            private static readonly int BitsId = Shader.PropertyToID("_Bits");
            private static readonly int DitherId = Shader.PropertyToID("_Dither");
            private static readonly int PixelationId = Shader.PropertyToID("_Pixelation");
            private static readonly int QuantizationId = Shader.PropertyToID("_Quantization");
            private static readonly int PatternId = Shader.PropertyToID("_DitherPattern");
            private static readonly int PatternScaleId = Shader.PropertyToID("_DitherScale");
            public void Prepare(Material target, PSXRetroVolume effect)
            {
                material = target;
                intensity = effect.intensity.value;
                pixels = effect.verticalPixels.value;
                pixelMode = (float)effect.pixelMode.value;
                pixelScale = effect.pixelScalePrecision.value;
                bits = effect.colorBitsPrecision.value;
                dither = effect.dithering.value;
                pixelation = effect.pixelation.value;
                quantization = effect.quantization.value;
                pattern = (float)effect.ditherPattern.value;
                patternScale = effect.ditherScale.value;
                requiresIntermediateTexture = true;
            }
            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
            {
                var buffers = frameData.Get<UniversalResourceData>();
                if (buffers.isActiveTargetBackBuffer || material == null) return;
                var input = buffers.activeColorTexture;
                if (!input.IsValid()) return;
                var descriptor = graph.GetTextureDesc(input);
                descriptor.name = "PSX Retro Screen Output";
                descriptor.clearBuffer = false;
                descriptor.msaaSamples = MSAASamples.None;
                descriptor.depthBufferBits = DepthBits.None;
                descriptor.bindTextureMS = false;
                descriptor.useMipMap = false;
                descriptor.autoGenerateMips = false;
                var output = graph.CreateTexture(descriptor);
                // Each recorded pass owns its values; no mutable shared material parameters.
                var values = new MaterialPropertyBlock();
                values.SetFloat(StrengthId, intensity);
                values.SetFloat(PixelsId, pixels);
                values.SetFloat(PixelModeProperty, pixelMode);
                values.SetFloat(PixelScaleProperty, pixelScale);
                values.SetFloat(BitsId, bits);
                values.SetFloat(DitherId, dither);
                values.SetFloat(PixelationId, pixelation);
                values.SetFloat(QuantizationId, quantization);
                values.SetFloat(PatternId, pattern);
                values.SetFloat(PatternScaleId, patternScale);
                var operation = new RenderGraphUtils.BlitMaterialParameters(input, output, material, 0);
                operation.propertyBlock = values;
                graph.AddBlitPass(operation, "PSX Retro Screen");
                buffers.cameraColor = output;
            }
        }
    }
}
