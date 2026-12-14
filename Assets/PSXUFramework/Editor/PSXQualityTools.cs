using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
namespace EB.PSXFramework.Editor
{
    internal static class PSXQualityTools
    {
        const string ShaderFolder = "Assets/PSXUFramework/Shaders/";
        static readonly string[] Files =
        {
            "PSXSurface.shader", "PSXVegetation.shader", "PSXWater.shader", "PSXWaterTransparent.shader", "RetroScreen.shader", "PSXAtmosphericParticles.shader", "PSXLava.shader", "PSXLightBeam.shader", "PSXLightHalo.shader", "PSXGroundLight.shader", "PSXBlobShadow.shader", "PSXLayeredSurface.shader", "PSXRetroGlass.shader", "PSXTerrain.shader", "PSXProceduralSky.shader", "PSXLightning.shader"
        };
        static readonly string[] Names =
        {
            "PSX Framework/Surface", "PSX Framework/Environment/Vegetation", "PSX Framework/Water/Opaque", "PSX Framework/Water/Transparent", "PSX Framework/Retro Screen", "PSX Framework/Environment/Atmospheric Particles", "PSX Framework/Liquids/Lava", "PSX Framework/Lighting/Light Beam", "PSX Framework/Lighting/Light Halo", "PSX Framework/Lighting/Ground Light", "PSX Framework/Lighting/Blob Shadow", "PSX Framework/Materials/Layered Surface", "PSX Framework/Materials/Retro Glass", "PSX Framework/Materials/Terrain", "PSX Framework/Environment/Procedural Sky", "PSX Framework/Environment/Lightning"
        };
        static readonly Type[] VolumeTypes =
        {
            typeof(PSXRetroVolume), typeof(PSXFogVolume), typeof(PSXBloomVolume), typeof(PSXVignetteVolume), typeof(PSXRGBSplitVolume), typeof(PSXBleachVolume), typeof(PSXGrainVolume), typeof(PSXCRTVolume), typeof(PSXVHSVolume)
        };
        [MenuItem("Tools/PSX Ultimate Framework/Quality/Reimport PSX Shaders")]
        internal static void ReimportShaders()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            foreach (var file in Files) AssetDatabase.ImportAsset(ShaderFolder + file, ImportAssetOptions.ForceUpdate);
            Debug.Log("PSX 1.0: shader reimport requested. Re-select materials and check the Console.");
        }
        [MenuItem("Tools/PSX Ultimate Framework/Quality/Run Editor Validation")]
        internal static void Validate()
        {
            var report = new StringBuilder("PSX Ultimate Framework 1.0 - editor validation\n");
            int issues = 0;
            var pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (pipeline == null)
            {
                report.AppendLine("CHECK: active pipeline is not URP.");
                issues++;
            }
            else
            {
                report.AppendLine("URP: " + pipeline.name + " | depth=" + pipeline.supportsCameraDepthTexture + " | MSAA=" + pipeline.msaaSampleCount);
                if (!pipeline.supportsCameraDepthTexture)
                {
                    report.AppendLine("CHECK: enable Depth Texture for water.");
                    issues++;
                }
                if (pipeline.msaaSampleCount > 1)
                {
                    report.AppendLine("CHECK: combined fog/water path not validated with MSAA.");
                    issues++;
                }
                var list = new SerializedObject(pipeline).FindProperty("m_RendererDataList");
                if (list == null || !list.isArray)
                {
                    report.AppendLine("CHECK: renderer list not accessible.");
                    issues++;
                }
                else for (int i=0;i<list.arraySize;i++)
                {
                    var data = list.GetArrayElementAtIndex(i).objectReferenceValue as UniversalRendererData;
                    if (data == null)
                    {
                        report.AppendLine("CHECK: renderer slot " + i + " is not UniversalRendererData.");
                        issues++;
                        continue;
                    }
                    int active=0;
                    bool water=false;
                    foreach (var f in data.rendererFeatures) if (f is PSXRetroRendererFeature && f.isActive)
                    {
                        active++;
                        var capture = new SerializedObject(f).FindProperty("waterDepthCapture");
                        water |= capture != null && capture.boolValue;
                    }
                    report.AppendLine(data.name + ": " + active + " active PSX features; water capture=" + water);
                    if (active != 1)
                    {
                        report.AppendLine("CHECK: use exactly one active PSX feature on renderers that use PSX.");
                        issues++;
                    }
                }
            }
            for (int i=0;i<Files.Length;i++)
            {
                var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderFolder + Files[i]);
                if (shader == null)
                {
                    report.AppendLine("CHECK: missing shader " + Files[i]);
                    issues++;
                    continue;
                }
                if (Shader.Find(Names[i]) != shader)
                {
                    report.AppendLine("CHECK: shader name resolves to a different asset: " + Names[i]);
                    issues++;
                }
                if (!shader.isSupported)
                {
                    report.AppendLine("CHECK: unsupported shader " + shader.name);
                    issues++;
                }
                foreach (var message in ShaderUtil.GetShaderMessages(shader))
                {
                    report.AppendLine("SHADER " + shader.name + ": " + message.message);
                    issues++;
                }
                report.AppendLine("Shader inspected: " + shader.name);
            }
            foreach (var type in VolumeTypes)
            {
                VolumeComponent component = null;
                UnityEditor.Editor inspector = null;
                try
                {
                    component = ScriptableObject.CreateInstance(type) as VolumeComponent;
                    inspector = UnityEditor.Editor.CreateEditor(component);
                    if (!(inspector is PSXVolumeInspectorBase))
                    {
                        report.AppendLine("CHECK: native fallback for " + type.Name);
                        issues++;
                    }
                    else report.AppendLine(type.Name + " -> " + inspector.GetType().Name);
                }
                catch (Exception ex)
                {
                    report.AppendLine("CHECK: " + type.Name + " | " + ex.Message);
                    issues++;
                }
                finally
                {
                    if(inspector != null) UnityEngine.Object.DestroyImmediate(inspector);
                    if(component != null) UnityEngine.Object.DestroyImmediate(component);
                }
            }
            report.AppendLine("Review items: " + issues + ". This is not a GPU test, full shader variant compilation or build certification.");
            if (issues == 0) Debug.Log(report.ToString());
            else Debug.LogWarning(report.ToString());
            EditorUtility.DisplayDialog("PSX Editor Validation", "Review items: " + issues + ". Read the Console report. Visual and build tests are still required.", "OK");
        }
        [MenuItem("Tools/PSX Ultimate Framework/Quality/Create Demo Scene")]
        internal static void CreateDemo()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset))
            {
                EditorUtility.DisplayDialog("PSX Demo", "Use a URP project first.", "OK");
                return;
            }
            var surface=AssetDatabase.LoadAssetAtPath<Shader>(ShaderFolder+Files[0]);
            var water=AssetDatabase.LoadAssetAtPath<Shader>(ShaderFolder+Files[3]);
            if (surface == null || water == null || !surface.isSupported || !water.isSupported)
            {
                EditorUtility.DisplayDialog("PSX Demo", "Required shaders are unavailable. Check the Console.", "OK");
                return;
            }
            var path=EditorUtility.SaveFilePanelInProject("Save new PSX demo scene", "PSX Demo", "unity", "New scene and separate assets. Existing scenes and assets will not be overwritten.");
            if (string.IsNullOrEmpty(path)) return;
            path=AssetDatabase.GenerateUniqueAssetPath(path);
            string parent=Path.GetDirectoryName(path).Replace('\\','/');
            string folderPath=AssetDatabase.GenerateUniqueAssetPath(parent+"/"+Path.GetFileNameWithoutExtension(path)+" Assets");
            string folderGuid=AssetDatabase.CreateFolder(parent,Path.GetFileName(folderPath));
            string folder=AssetDatabase.GUIDToAssetPath(folderGuid);
            if (string.IsNullOrEmpty(folder))
            {
                Debug.LogError("PSX: unable to create demo asset folder.");
                return;
            }
            var previous=SceneManager.GetActiveScene();
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            try
            {
                var brick=MakeMaterial(folder,"Warm Surface",surface,new Color(.8f,.43f,.19f,1));
                var floor=MakeMaterial(folder,"Pool Floor",surface,new Color(.5f,.53f,.47f,1));
                var blue=MakeMaterial(folder,"Test Water",water,new Color(.25f,.68f,.7f,1));
                blue.SetFloat("_Snap",0);
                blue.SetFloat("_WaveHeight",0);
                blue.SetFloat("_Opacity",.2f);
                blue.SetFloat("_DepthOpacity",1);
                blue.SetFloat("_AbsorptionDensity",1.25f);
                blue.SetFloat("_ContactStrength",1);
                blue.SetFloat("_ContactWidth",.35f);
                blue.SetFloat("_ContactBreakup",0);
                EditorUtility.SetDirty(blue);
                var cameraObject=new GameObject("Demo Camera");
                var camera=cameraObject.AddComponent<Camera>();
                cameraObject.transform.SetPositionAndRotation(new Vector3(0,5,-9),Quaternion.Euler(24,0,0));
                camera.clearFlags=CameraClearFlags.SolidColor;
                camera.backgroundColor=new Color(.48f,.53f,.56f);
                camera.farClipPlane=100;
                var extra=camera.GetUniversalAdditionalCameraData();
                extra.renderPostProcessing=true;
                extra.volumeLayerMask=1;
                var lightObject=new GameObject("Directional Light");
                var light=lightObject.AddComponent<Light>();
                light.type=LightType.Directional;
                lightObject.transform.rotation=Quaternion.Euler(50,-30,0);
                Primitive("Water Surface",PrimitiveType.Plane,new Vector3(0,0,2),new Vector3(1.5f,1,1.5f),blue);
                Primitive("Pool Floor",PrimitiveType.Cube,new Vector3(0,-3.35f,2),new Vector3(15,.5f,15),floor);
                Primitive("Contact Pillar",PrimitiveType.Cube,new Vector3(-3,0,1),new Vector3(1,2,1),brick);
                Primitive("Shallow Cube",PrimitiveType.Cube,new Vector3(-1,-.35f,1),Vector3.one*.5f,brick);
                Primitive("Middle Cube",PrimitiveType.Cube,new Vector3(1,-1.25f,2),Vector3.one*.5f,brick);
                Primitive("Deep Cube",PrimitiveType.Cube,new Vector3(3,-2.5f,3),Vector3.one*.5f,brick);
                Primitive("Distant Fog Target",PrimitiveType.Cube,new Vector3(0,1,16),new Vector3(2,2,2),brick);
                var profile=ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile,folder+"/Demo Profile.asset");
                var retro=Add<PSXRetroVolume>(profile);
                retro.intensity.value=1;
                retro.verticalPixels.value=240;
                retro.colorBitsPrecision.value=5;
                retro.dithering.value=.3f;
                var fog=Add<PSXFogVolume>(profile);
                fog.intensity.value=1;
                fog.startDistance.value=10;
                fog.endDistance.value=30;
                var volumeObject=new GameObject("PSX Global Volume");
                var volume=volumeObject.AddComponent<Volume>();
                volume.isGlobal=true;
                volume.sharedProfile=profile;
                EditorUtility.SetDirty(retro);
                EditorUtility.SetDirty(fog);
                EditorUtility.SetDirty(profile);
                AssetDatabase.SaveAssets();
                if (!EditorSceneManager.SaveScene(scene,path)) throw new InvalidOperationException("Unable to save demo scene.");
                Selection.activeGameObject=volumeObject;
                Debug.Log("PSX: created " + path + ". Close other open scenes before visual testing; no renderer settings were changed.");
            }
            catch(Exception ex)
            {
                Debug.LogError("PSX demo creation failed; generated assets or the additive scene may remain. " + ex);
            }
            finally
            {
                if(previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
            }
        }
        static Material MakeMaterial(string folder,string name,Shader shader,Color tint)
        {
            var m=new Material(shader);
            m.SetColor("_BaseColor",tint);
            AssetDatabase.CreateAsset(m,folder+"/"+name+".mat");
            return m;
        }
        static void Primitive(string name,PrimitiveType type,Vector3 pos,Vector3 scale,Material material)
        {
            var go=GameObject.CreatePrimitive(type);
            go.name=name;
            go.transform.position=pos;
            go.transform.localScale=scale;
            go.GetComponent<Renderer>().sharedMaterial=material;
        }
        static T Add<T>(VolumeProfile profile) where T:VolumeComponent
        {
            var component=profile.Add<T>(true);
            AssetDatabase.AddObjectToAsset(component,profile);
            return component;
        }
    }
}
