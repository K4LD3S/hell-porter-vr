using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace EB.PSXFramework.Editor
{
    internal static class PSXDeveloperDiagnostics
    {
        internal static string Scan()
        {
            var report = new StringBuilder("PSX Ultimate Framework " + PSXEditorUI.Version + " | Developer diagnostics\n");
            int warnings = 0;
            void Warn(string message) { warnings++; report.AppendLine("REVIEW: " + message); }
            var pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            report.AppendLine("Unity: " + Application.unityVersion);
            report.AppendLine("Quality level: " + QualitySettings.names[QualitySettings.GetQualityLevel()]);
            if (pipeline == null) Warn("Active render pipeline is not URP.");
            else
            {
                report.AppendLine("URP: " + pipeline.name + " | Depth Texture: " + pipeline.supportsCameraDepthTexture + " | MSAA: " + pipeline.msaaSampleCount + "x");
                if (!pipeline.supportsCameraDepthTexture) Warn("Depth Texture disabled; review water and fog requirements.");
                if (pipeline.msaaSampleCount > 1) Warn("MSAA > 1: combined water/fog/frame hold path not certified.");
                var list = new SerializedObject(pipeline).FindProperty("m_RendererDataList");
                if (list == null || !list.isArray) Warn("Cannot inspect URP renderer list in this Unity version.");
                else for (int i = 0; i < list.arraySize; i++)
                {
                    var data = list.GetArrayElementAtIndex(i).objectReferenceValue as UniversalRendererData;
                    if (data == null) { Warn("Renderer slot " + i + " is empty or not UniversalRendererData."); continue; }
                    int active = 0; bool capture = false;
                    foreach (var f in data.rendererFeatures)
                    {
                        if (f == null) { Warn(data.name + ": missing renderer feature reference."); continue; }
                        if (!(f is PSXRetroRendererFeature) || !f.isActive) continue;
                        active++;
                        var prop = new SerializedObject(f).FindProperty("waterDepthCapture");
                        capture |= prop != null && prop.boolValue;
                    }
                    report.AppendLine("Renderer " + data.name + ": active PSX features=" + active + ", water depth=" + capture);
                    if (active != 1) Warn(data.name + ": use one active PSX feature if this renderer needs PSX screen effects.");
                    if (active > 0 && !capture) Warn(data.name + ": water capture disabled (fine for renderers without PSX water).");
                }
            }
            int objects = 0, cameras = 0, volumes = 0, missing = 0, activeWinds = 0, activeSkies = 0, activeWeather = 0;
            float particleEstimate = 0;
            var materials = new HashSet<Material>();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded) continue;
                report.AppendLine("\nScene: " + scene.name);
                foreach (var root in scene.GetRootGameObjects())
                foreach (var transform in root.GetComponentsInChildren<Transform>(true))
                {
                    var go = transform.gameObject;
                    objects++;
                    int absent = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);
                    if (absent > 0) { missing += absent; Warn(go.name + ": " + absent + " missing script(s)."); }
                    foreach (var camera in go.GetComponents<Camera>())
                    {
                        cameras++;
                        if (!camera.isActiveAndEnabled) continue;
                        var data = camera.GetComponent<UniversalAdditionalCameraData>();
                        if (data == null) Warn(camera.name + ": no URP additional camera data found.");
                        else
                        {
                            report.AppendLine("Camera " + camera.name + ": " + data.renderType + ", post-processing=" + data.renderPostProcessing);
                            if (data.renderType == CameraRenderType.Base && !data.renderPostProcessing) Warn(camera.name + ": post-processing disabled; PSX screen effects may not run.");
                            if (data.renderType == CameraRenderType.Overlay && camera.GetComponent<PSXVisualFramerate>() != null) Warn(camera.name + ": visual FPS expects a Base camera.");
                        }
                    }
                    foreach (var volume in go.GetComponents<Volume>())
                    {
                        volumes++;
                        if (volume.isActiveAndEnabled && volume.sharedProfile == null) Warn(go.name + ": active Volume has no shared profile.");
                    }
                    foreach (var emitter in go.GetComponents<PSXAtmosphericEmitter>())
                    {
                        if (!emitter.isActiveAndEnabled) continue;
                        float estimate = Mathf.Min(emitter.maxParticles, Mathf.Max(0, emitter.particlesPerSecond * emitter.lifetime * emitter.intensity));
                        particleEstimate += estimate;
                        report.AppendLine("Emitter " + go.name + ": ~" + Mathf.RoundToInt(estimate) + " live particles at steady state (estimate).");
                    }
                    foreach (var overlay in go.GetComponents<PSXCamcorderOverlay>())
                        if (overlay.isActiveAndEnabled && overlay.overlayCanvas == null) Warn(go.name + ": camcorder Canvas missing; rebuild it in the Inspector.");
                    foreach (var wind in go.GetComponents<PSXGlobalWind>()) if (wind.isActiveAndEnabled) activeWinds++;
                    foreach (var sky in go.GetComponents<PSXSkyTime>()) if (sky.isActiveAndEnabled) activeSkies++;
                    foreach (var weather in go.GetComponents<PSXWeatherManager>()) if (weather.isActiveAndEnabled) activeWeather++;
                    foreach (var renderer in go.GetComponents<Renderer>())
                        foreach (var m in renderer.sharedMaterials) if (m != null) materials.Add(m);
                }
            }
            if (activeWinds > 1) Warn("Multiple active global winds; check intended ownership and priority.");
            if (activeSkies > 1) Warn("Multiple active Sky Time controllers; check intended ownership.");
            if (activeWeather > 1) Warn("Multiple active Weather Managers; check intended ownership.");
            int psx = 0;
            foreach (var m in materials)
            {
                if (PSXDeveloperPresets.IsPSXMaterial(m)) psx++;
                if (m.shader == null || !m.shader.isSupported || m.shader.name == "Hidden/InternalErrorShader") Warn("Material " + m.name + ": missing or unsupported shader.");
            }
            report.AppendLine("\nObjects: " + objects + " | Cameras: " + cameras + " | Volumes: " + volumes + " | Missing scripts: " + missing);
            report.AppendLine("Unique renderer materials: " + materials.Count + " | PSX: " + psx);
            report.AppendLine("Atmospheric particles estimated: " + Mathf.RoundToInt(particleEstimate));
            report.AppendLine("Review items: " + warnings);
            report.AppendLine("No settings changed. This scan includes inactive hierarchy objects for missing scripts and counts; active checks use isActiveAndEnabled. Particle estimates are not measured performance. No GPU, build, package or full variant certification.");
            return report.ToString();
        }
    }
}
