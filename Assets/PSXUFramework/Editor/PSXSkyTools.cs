using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace EB.PSXFramework.Editor
{
    internal static class PSXSkyTools
    {
        const string Root="Tools/PSX Ultimate Framework/Atmosphere and Sky/";
        const string Folder="Assets/PSXGenerated/Sky";
        static bool Ready()=>!EditorApplication.isPlayingOrWillChangePlaymode;
        static void EnsureFolder()
        {
            if(!AssetDatabase.IsValidFolder("Assets/PSXGenerated"))AssetDatabase.CreateFolder("Assets","PSXGenerated");
            if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/PSXGenerated","Sky");
        }
        static Material MakeSky(string path,float hour,float coverage)
        {
            var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/PSXUFramework/Shaders/PSXProceduralSky.shader");
            if(shader==null||!shader.isSupported)throw new System.InvalidOperationException("Procedural Sky shader unavailable.");
            var m=new Material(shader);
            m.SetFloat("_Hour",hour);
            m.SetFloat("_CloudCoverage",coverage);
            m.SetFloat("_SkyPixels",512);
            m.SetFloat("_ColorSteps",32);
            m.SetFloat("_GroundBlend",0);
            m.SetFloat("_CloudShape",0);
            AssetDatabase.CreateAsset(m,AssetDatabase.GenerateUniqueAssetPath(path));
            return m;
        }
        static void CreatePreset(string name,float hour,float clouds)
        {
            if(!Ready())return;
            var path=EditorUtility.SaveFilePanelInProject("Create procedural sky",name,"mat","Choose where to save the sky material.");
            if(string.IsNullOrEmpty(path))return;
            try
            {
                var m=MakeSky(path,hour,clouds);
                AssetDatabase.SaveAssets();
                Selection.activeObject=m;
                Debug.Log("PSX: assign this material to Window > Rendering > Lighting > Environment > Skybox Material.",m);
            }
            catch(System.Exception ex)
            {
                Debug.LogError(ex);
            }
        }
        [MenuItem(Root+"Create Day Sky Material")] internal static void Day()=>CreatePreset("PSX Day Sky",12,.3f);
        [MenuItem(Root+"Create Sunset Sky Material")] internal static void Sunset()=>CreatePreset("PSX Sunset Sky",17.7f,.55f);
        [MenuItem(Root+"Create Night Sky Material")] internal static void Night()=>CreatePreset("PSX Night Sky",0,.12f);
        [MenuItem(Root+"Create Local Fog Zone")] internal static void Local()
        {
            if(!Ready())return;
            var go=new GameObject("PSX Local Fog");
            Undo.RegisterCreatedObjectUndo(go,"Create local fog");
            var selected=Selection.activeGameObject;
            if(selected!=null&&selected.scene.IsValid())
            {
                var cam=selected.GetComponent<Camera>();
                go.transform.position=cam!=null?cam.transform.position+cam.transform.forward*8:selected.transform.position;
            }
            else if(SceneView.lastActiveSceneView!=null)go.transform.position=SceneView.lastActiveSceneView.pivot;
            else if(Camera.main!=null)go.transform.position=Camera.main.transform.position+Camera.main.transform.forward*8;
            Undo.AddComponent<PSXLocalFog>(go);
            Selection.activeGameObject=go;
            SceneView.RepaintAll();
            Debug.Log("PSX Local Fog: requires active PSX Renderer Feature and camera Post Processing. No Distance Fog override needed unless Local Fog Influence is explicitly zero.",go);
        }
        [MenuItem(Root+"Create Sky Time Controller")] internal static void TimeController()
        {
            if(!Ready())return;
            var go=new GameObject("PSX Sky Time");
            Undo.RegisterCreatedObjectUndo(go,"Create sky time");
            var c=Undo.AddComponent<PSXSkyTime>(go);
            var m=Selection.activeObject as Material;
            if(m==null)m=RenderSettings.skybox;
            if(m!=null&&m.HasProperty("_Hour")&&m.HasProperty("_Azimuth"))
            {
                c.skyMaterial=m;
                c.hour=m.GetFloat("_Hour");
                c.azimuth=m.GetFloat("_Azimuth");
            }
            EditorUtility.SetDirty(c);
            Selection.activeGameObject=go;
        }
        static GameObject Box(string name,Vector3 p,Vector3 scale,Material mat)
        {
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name=name;
            g.transform.position=p;
            g.transform.localScale=scale;
            g.GetComponent<Renderer>().sharedMaterial=mat;
            return g;
        }
        [MenuItem(Root+"Create Atmosphere Demo Scene")] internal static void Demo()
        {
            if(!Ready())return;
            if(!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset))
            {
                EditorUtility.DisplayDialog("PSX Atmosphere","Use a URP project.","OK");
                return;
            }
            var path=EditorUtility.SaveFilePanelInProject("Save atmosphere demo","PSX Atmosphere Demo","unity","Existing assets will not be overwritten.");
            if(string.IsNullOrEmpty(path))return;
            path=AssetDatabase.GenerateUniqueAssetPath(path);
            EnsureFolder();
            var prev=SceneManager.GetActiveScene();
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            try
            {
                var sky=MakeSky(Folder+"/Demo Sky.mat",17.5f,.4f);
                RenderSettings.skybox=sky;
                RenderSettings.fog=false;
                var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/PSXUFramework/Shaders/PSXSurface.shader");
                if(shader==null)throw new System.InvalidOperationException("Surface shader missing.");
                var mat=new Material(shader);
                if(mat.HasProperty("_BaseColor"))mat.SetColor("_BaseColor",new Color(.42f,.47f,.42f));
                if(mat.HasProperty("_Snap"))mat.SetFloat("_Snap",0);
                if(mat.HasProperty("_Lighting"))mat.SetFloat("_Lighting",2);
                AssetDatabase.CreateAsset(mat,AssetDatabase.GenerateUniqueAssetPath(Folder+"/Demo Surface.mat"));
                Box("Ground",new Vector3(0,-.3f,18),new Vector3(36,.6f,65),mat);
                for(int j=0;j<5;j++)
                {
                    Box("Distance marker "+j,new Vector3(-4+j*2,1.5f,5+j*8),new Vector3(1.8f,3,1.8f),mat);
                }
                var cameraGo=new GameObject("Demo Camera");
                cameraGo.tag="MainCamera";
                cameraGo.transform.position=new Vector3(0,3,-8);
                cameraGo.transform.LookAt(new Vector3(0,3,20));
                var cam=cameraGo.AddComponent<Camera>();
                cam.clearFlags=CameraClearFlags.Skybox;
                cam.farClipPlane=150;
                cam.GetUniversalAdditionalCameraData().renderPostProcessing=true;
                var lightGo=new GameObject("Sun");
                lightGo.transform.rotation=Quaternion.Euler(25,-50,0);
                var light=lightGo.AddComponent<Light>();
                light.type=LightType.Directional;
                light.intensity=1;
                var controller=new GameObject("Sky Time").AddComponent<PSXSkyTime>();
                controller.skyMaterial=sky;
                controller.hour=17.5f;
                controller.animateTime=false;
                controller.sunLight=light;
                controller.driveSunLight=true;
                var zone=new GameObject("Local Fog - Move Me");
                zone.transform.position=new Vector3(4,1.4f,13);
                var local=zone.AddComponent<PSXLocalFog>();
                local.radius=5;
                local.density=.45f;
                local.fogColor=new Color(.42f,.65f,.58f);
                var profile=ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile,AssetDatabase.GenerateUniqueAssetPath(Folder+"/Demo Atmosphere.asset"));
                var fog=profile.Add<PSXFogVolume>(true);
                fog.intensity.value=1;
                fog.startDistance.value=18;
                fog.endDistance.value=70;
                fog.skyFog.value=0;
                fog.groundDensity.value=.18f;
                fog.groundTop.value=1.6f;
                fog.groundThickness.value=2;
                fog.noiseStrength.value=.45f;
                fog.localInfluence.value=1;
                foreach(var comp in profile.components)
                {
                    AssetDatabase.AddObjectToAsset(comp,profile);
                    EditorUtility.SetDirty(comp);
                }
                EditorUtility.SetDirty(profile);
                var volume=new GameObject("Atmosphere Volume").AddComponent<Volume>();
                volume.isGlobal=true;
                volume.sharedProfile=profile;
                AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene,path))throw new System.InvalidOperationException("Unable to save scene.");
                Selection.activeGameObject=zone;
                Debug.Log("PSX: open "+path+" alone. Enable PSX Retro Renderer Feature in the active renderer; then adjust fog and sky.");
            }
            catch(System.Exception ex)
            {
                Debug.LogError("PSX atmosphere demo: "+ex);
            }
            finally
            {
                if(prev.IsValid()&&prev.isLoaded)SceneManager.SetActiveScene(prev);
            }
        }
    }
    [CustomEditor(typeof(PSXLocalFog)), CanEditMultipleObjects]
    internal sealed class PSXLocalFogInspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            PSXEditorUI.Brand(ObjectNames.NicifyVariableName(target.GetType().Name));
            DrawDefaultInspector();
            EditorGUILayout.HelpBox("Local Fog is independent of Distance Fog Intensity. Requires a Base camera, Post Processing and the active PSX Renderer Feature. If the Volume overrides Local Fog Influence to 0, set it to 1. The zone layer must be visible to the camera. Radius is in world units, not Transform scale.",MessageType.Info);
            PSXEditorUI.HelpButton("MANUAL-EN.md","Local fog and horizon test guide");
        }
    }
}
