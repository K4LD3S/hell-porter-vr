using System.Collections.Generic;
using UnityEngine;

#if UNITY_6000_5_OR_NEWER
using PSXCameraContextId = UnityEngine.EntityId;
#else
using PSXCameraContextId = System.Int32;
#endif
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace EB.PSXFramework
{
    /// <summary>Renders an optional planar reflection for a PSX water surface.</summary>
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(Renderer))]
    [AddComponentMenu("PSX Ultimate Framework/Liquids/Water Reflection")]
    public sealed class PSXWaterReflection : MonoBehaviour
    {
        [Header("Reflection")]
        [Tooltip("Render a planar reflection when the water material has Enable Reflections turned on.")]
        public bool reflectionsEnabled = true;
        [Range(128, 2048), Tooltip("Resolution of the reflection texture. 512 is a good starting point.")]
        public int resolution = 512;
        [Tooltip("Layers included in the reflection camera.")]
        public LayerMask reflectionLayers = -1;
        [Tooltip("Optional layers to exclude, such as a dedicated Water layer.")]
        public LayerMask excludeLayers;
        [Min(.001f), Tooltip("Small offset used to avoid clipping at the water plane.")]
        public float clipPlaneOffset = .07f;
        [Tooltip("Allow the Scene View camera to update the reflection while editing.")]
        public bool includeSceneView = true;

        [Header("Advanced URP")]
        [Min(-1), Tooltip("Renderer List index used by the reflection camera. -1 uses the default renderer from the active URP Asset. Set the matching index if your main camera uses a custom renderer.")]
        public int reflectionRendererIndex = -1;

        const string ReflectionTextureName = "_PSXWaterReflectionTex";
        static readonly int ReflectionTextureId = Shader.PropertyToID(ReflectionTextureName);
        static bool renderingReflection;
        bool warnedUnsupportedRequest;
        Renderer targetRenderer;
        readonly HashSet<Camera> pendingCameras = new HashSet<Camera>();
        readonly List<Camera> pendingBuffer = new List<Camera>();
        MaterialPropertyBlock propertyBlock;
        readonly Dictionary<PSXCameraContextId, ReflectionContext> contexts = new Dictionary<PSXCameraContextId, ReflectionContext>();

        sealed class ReflectionContext
        {
            public Camera camera;
            public RenderTexture texture;
            public int lastFrame = -1;
        }

        void OnEnable()
        {
            targetRenderer = GetComponent<Renderer>();
            if (propertyBlock == null) propertyBlock = new MaterialPropertyBlock();
            pendingCameras.Clear();
            pendingBuffer.Clear();
        }

        void OnWillRenderObject()
        {
            if (!isActiveAndEnabled || !reflectionsEnabled || renderingReflection) return;
            if (targetRenderer == null) targetRenderer = GetComponent<Renderer>();
            if (targetRenderer == null || !targetRenderer.enabled || !HasReflectionMaterial()) return;

            Camera source = Camera.current;
            if (source == null || source.cameraType == CameraType.Reflection) return;
            if (source.cameraType != CameraType.Game && source.cameraType != CameraType.SceneView) return;
            if (source.cameraType == CameraType.SceneView && !includeSceneView) return;

            var sourceData = source.GetComponent<UniversalAdditionalCameraData>();
            if (sourceData != null && sourceData.renderType != CameraRenderType.Base) return;

            // Queue the visible camera. SubmitRenderRequest is processed in LateUpdate,
            // after the current render loop has returned to normal script execution.
            pendingCameras.Add(source);
        }

        void LateUpdate()
        {
            if (!isActiveAndEnabled || renderingReflection || pendingCameras.Count == 0) return;

            pendingBuffer.Clear();
            foreach (Camera camera in pendingCameras)
            {
                if (camera != null) pendingBuffer.Add(camera);
            }
            pendingCameras.Clear();

            for (int i = 0; i < pendingBuffer.Count; i++)
            {
                Camera source = pendingBuffer[i];
                if (source != null) RenderReflection(source);
            }
            pendingBuffer.Clear();
        }

        bool HasReflectionMaterial()
        {
            var materials = targetRenderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                var material = materials[i];
                if (material != null && material.HasProperty("_EnableReflections") && material.GetFloat("_EnableReflections") > .5f)
                    return true;
            }
            return false;
        }

        ReflectionContext GetContext(Camera source)
        {
            // Unity 6.5 replaces InstanceID with the 64-bit EntityId API.
            // Keep the legacy branch for older Unity 6 releases.
            #if UNITY_6000_5_OR_NEWER
            PSXCameraContextId id = source.GetEntityId();
            #else
            PSXCameraContextId id = source.GetInstanceID();
            #endif
            if (!contexts.TryGetValue(id, out var context))
            {
                context = new ReflectionContext();
                var go = new GameObject("PSX Water Reflection Camera") { hideFlags = HideFlags.HideAndDontSave };
                context.camera = go.AddComponent<Camera>();
                context.camera.enabled = false;
                contexts.Add(id, context);
            }
            int size = Mathf.Clamp(Mathf.ClosestPowerOfTwo(resolution), 128, 2048);
            float aspect = Mathf.Max(.1f, source.aspect);
            int width = aspect >= 1f ? size : Mathf.Max(64, Mathf.RoundToInt(size * aspect));
            int height = aspect >= 1f ? Mathf.Max(64, Mathf.RoundToInt(size / aspect)) : size;
            if (context.texture == null || context.texture.width != width || context.texture.height != height)
            {
                Release(context.texture);
                context.texture = new RenderTexture(width, height, 16, RenderTextureFormat.Default)
                {
                    name = "PSX Water Reflection",
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.HideAndDontSave
                };
                context.texture.Create();
            }
            return context;
        }

        void RenderReflection(Camera source)
        {
            var context = GetContext(source);
            if (Application.isPlaying && context.lastFrame == Time.frameCount) return;
            context.lastFrame = Time.frameCount;
            Camera reflectionCamera = context.camera;
            reflectionCamera.CopyFrom(source);
            reflectionCamera.enabled = false;
            reflectionCamera.targetTexture = null;
            reflectionCamera.cullingMask = reflectionLayers.value & ~excludeLayers.value;
            reflectionCamera.allowMSAA = false;
            reflectionCamera.useOcclusionCulling = false;
            reflectionCamera.clearFlags = source.clearFlags;
            reflectionCamera.backgroundColor = source.backgroundColor;

            var sourceData = source.GetComponent<UniversalAdditionalCameraData>();
            var reflectionData = reflectionCamera.GetComponent<UniversalAdditionalCameraData>();
            if (reflectionData == null) reflectionData = reflectionCamera.gameObject.AddComponent<UniversalAdditionalCameraData>();
            reflectionData.renderType = CameraRenderType.Base;
            // -1 selects the URP Asset default renderer. A non-negative index selects
            // an explicit entry from the active URP Renderer List.
            reflectionData.SetRenderer(Mathf.Max(-1, reflectionRendererIndex));
            reflectionData.renderShadows = sourceData == null || sourceData.renderShadows;
            reflectionData.renderPostProcessing = false;
            // Main-camera fog and post effects are applied over the water surface.

            Vector3 planePosition = transform.position;
            Vector3 planeNormal = transform.up.normalized;
            Vector4 plane = new Vector4(planeNormal.x, planeNormal.y, planeNormal.z, -Vector3.Dot(planeNormal, planePosition) - clipPlaneOffset);
            Matrix4x4 reflection = Matrix4x4.zero;
            CalculateReflectionMatrix(ref reflection, plane);
            reflectionCamera.transform.position = reflection.MultiplyPoint(source.transform.position);
            Vector3 reflectedForward = reflection.MultiplyVector(source.transform.forward);
            Vector3 reflectedUp = reflection.MultiplyVector(source.transform.up);
            reflectionCamera.transform.rotation = Quaternion.LookRotation(reflectedForward, reflectedUp);
            reflectionCamera.worldToCameraMatrix = source.worldToCameraMatrix * reflection;
            float sideSign = Vector3.Dot(source.transform.position - planePosition, planeNormal) >= 0f ? 1f : -1f;
            Vector4 clipPlane = CameraSpacePlane(reflectionCamera, planePosition, planeNormal, sideSign, clipPlaneOffset);
            reflectionCamera.projectionMatrix = source.CalculateObliqueMatrix(clipPlane);
            reflectionCamera.cullingMatrix = reflectionCamera.projectionMatrix * reflectionCamera.worldToCameraMatrix;

            bool wasEnabled = targetRenderer.enabled;
            bool oldInvert = GL.invertCulling;
            renderingReflection = true;
            try
            {
                targetRenderer.enabled = false;
                GL.invertCulling = true;
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = context.texture };
                if (!RenderPipeline.SupportsRenderRequest(reflectionCamera, request))
                {
                    if (!warnedUnsupportedRequest)
                    {
                        Debug.LogWarning("PSX Water Reflection: the active render pipeline does not support URP SingleCameraRequest. Reflections are disabled for this camera.", this);
                        warnedUnsupportedRequest = true;
                    }
                    return;
                }

                RenderPipeline.SubmitRenderRequest(reflectionCamera, request);
            }
            finally
            {
                GL.invertCulling = oldInvert;
                targetRenderer.enabled = wasEnabled;
                renderingReflection = false;
            }

            targetRenderer.GetPropertyBlock(propertyBlock);
            propertyBlock.SetTexture(ReflectionTextureId, context.texture);
            targetRenderer.SetPropertyBlock(propertyBlock);
        }

        static Vector4 CameraSpacePlane(Camera camera, Vector3 position, Vector3 normal, float sideSign, float offset)
        {
            Vector3 offsetPosition = position + normal * offset;
            Matrix4x4 view = camera.worldToCameraMatrix;
            Vector3 cameraPosition = view.MultiplyPoint(offsetPosition);
            Vector3 cameraNormal = view.MultiplyVector(normal).normalized * sideSign;
            return new Vector4(cameraNormal.x, cameraNormal.y, cameraNormal.z, -Vector3.Dot(cameraPosition, cameraNormal));
        }

        static void CalculateReflectionMatrix(ref Matrix4x4 matrix, Vector4 plane)
        {
            matrix.m00 = 1f - 2f * plane.x * plane.x; matrix.m01 = -2f * plane.x * plane.y; matrix.m02 = -2f * plane.x * plane.z; matrix.m03 = -2f * plane.w * plane.x;
            matrix.m10 = -2f * plane.y * plane.x; matrix.m11 = 1f - 2f * plane.y * plane.y; matrix.m12 = -2f * plane.y * plane.z; matrix.m13 = -2f * plane.w * plane.y;
            matrix.m20 = -2f * plane.z * plane.x; matrix.m21 = -2f * plane.z * plane.y; matrix.m22 = 1f - 2f * plane.z * plane.z; matrix.m23 = -2f * plane.w * plane.z;
            matrix.m30 = 0f; matrix.m31 = 0f; matrix.m32 = 0f; matrix.m33 = 1f;
        }

        void Release(UnityEngine.Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Destroy(obj); else DestroyImmediate(obj);
        }

        void OnDisable()
        {
            pendingCameras.Clear();
            pendingBuffer.Clear();
            if (targetRenderer != null)
            {
                if (propertyBlock == null) propertyBlock = new MaterialPropertyBlock();
                targetRenderer.GetPropertyBlock(propertyBlock);
                propertyBlock.SetTexture(ReflectionTextureId, null);
                targetRenderer.SetPropertyBlock(propertyBlock);
            }
            foreach (var pair in contexts)
            {
                if (pair.Value.camera != null) Release(pair.Value.camera.gameObject);
                Release(pair.Value.texture);
            }
            contexts.Clear();
        }
    }
}
