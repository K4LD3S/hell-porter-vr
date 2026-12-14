using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine;
namespace EB.PSXFramework.Editor
{
    internal static class PSXAtmosphereTools
    {
        const string Root = "Tools/PSX Ultimate Framework/Environment/";
        const string ShaderPath = "Assets/PSXUFramework/Shaders/PSXAtmosphericParticles.shader";
        const string MaterialFolder = "Assets/PSXGenerated";
        [MenuItem(Root+"Create Global Wind", false, 10)] internal static void CreateWind()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var go = new GameObject("PSX Global Wind");
            Undo.RegisterCreatedObjectUndo(go,"Create PSX Global Wind");
            Undo.AddComponent<PSXGlobalWind>(go);
            Selection.activeGameObject=go;
        }
        [MenuItem(Root+"Create Rain", false, 20)] static void Rain()=>Create(PSXAtmosphericPreset.Rain);
        [MenuItem(Root+"Create Snow", false, 21)] static void Snow()=>Create(PSXAtmosphericPreset.Snow);
        [MenuItem(Root+"Create Ash", false, 22)] static void Ash()=>Create(PSXAtmosphericPreset.Ash);
        [MenuItem(Root+"Create Dust", false, 23)] static void Dust()=>Create(PSXAtmosphericPreset.Dust);
        [MenuItem(Root+"Create Leaves", false, 24)] static void Leaves()=>Create(PSXAtmosphericPreset.Leaves);
        internal static void Create(PSXAtmosphericPreset preset) => CreateEmitter(preset);
        internal static PSXAtmosphericEmitter CreateEmitter(PSXAtmosphericPreset preset)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return null;
            var shader=AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
            if (shader==null || !shader.isSupported)
            {
                EditorUtility.DisplayDialog("PSX Atmosphere","Particle shader missing or unsupported. Check URP and Console.","OK");
                return null;
            }
            if (!AssetDatabase.IsValidFolder(MaterialFolder)) AssetDatabase.CreateFolder("Assets","PSXGenerated");
            // Create independent material so editing one emitter does not affect others.
            var path=AssetDatabase.GenerateUniqueAssetPath(MaterialFolder+"/PSX "+preset+".mat");
            var material=new Material(shader);
            AssetDatabase.CreateAsset(material,path);
            AssetDatabase.SaveAssets();
            var go=new GameObject("PSX "+preset);
            Undo.RegisterCreatedObjectUndo(go,"Create PSX "+preset);
            var emitter=Undo.AddComponent<PSXAtmosphericEmitter>(go);
            emitter.particleMaterial=material;
            emitter.ApplyPreset(preset);
            material.SetFloat("_Shape",(float)emitter.shape);
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssets();
            emitter.Configure(true);
            EditorUtility.SetDirty(emitter);
            Selection.activeGameObject=go;
            return emitter;
        }
        [MenuItem(Root+"Create Environment Demo Scene", false, 40)] internal static void CreateDemo()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset))
            {
                EditorUtility.DisplayDialog("PSX Environment Demo","Use a URP project.","OK");
                return;
            }
            var veg=AssetDatabase.LoadAssetAtPath<Shader>("Assets/PSXUFramework/Shaders/PSXVegetation.shader");
            var surface=AssetDatabase.LoadAssetAtPath<Shader>("Assets/PSXUFramework/Shaders/PSXSurface.shader");
            var particle=AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
            if (veg==null || surface==null || particle==null || !veg.isSupported || !surface.isSupported || !particle.isSupported)
            {
                EditorUtility.DisplayDialog("PSX Environment Demo","Required shaders missing or unsupported.","OK");
                return;
            }
            var path=EditorUtility.SaveFilePanelInProject("Save new environment demo scene","PSX Environment Demo","unity","Existing scenes and assets will not be overwritten.");
            if (string.IsNullOrEmpty(path)) return;
            path=AssetDatabase.GenerateUniqueAssetPath(path);
            if (!AssetDatabase.IsValidFolder(MaterialFolder)) AssetDatabase.CreateFolder("Assets","PSXGenerated");
            var previous=SceneManager.GetActiveScene();
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            try
            {
                var camObject=new GameObject("Demo Camera");
                var cam=camObject.AddComponent<Camera>();
                camObject.transform.SetPositionAndRotation(new Vector3(0,1.7f,-7),Quaternion.Euler(4,0,0));
                cam.clearFlags=CameraClearFlags.SolidColor;
                cam.backgroundColor=new Color(.24f,.29f,.33f);
                cam.farClipPlane=100;
                var lightObject=new GameObject("Directional Light");
                var light=lightObject.AddComponent<Light>();
                light.type=LightType.Directional;
                lightObject.transform.rotation=Quaternion.Euler(50,-30,0);
                var groundMat=new Material(surface);
                groundMat.SetColor("_BaseColor",new Color(.25f,.29f,.24f));
                groundMat.SetFloat("_Snap",0);
                groundMat.SetFloat("_Lighting",0);
                AssetDatabase.CreateAsset(groundMat,AssetDatabase.GenerateUniqueAssetPath(MaterialFolder+"/Environment Ground.mat"));
                var ground=GameObject.CreatePrimitive(PrimitiveType.Plane);
                ground.name="Ground";
                ground.transform.localScale=new Vector3(3,1,3);
                ground.GetComponent<Renderer>().sharedMaterial=groundMat;
                var leafMat=new Material(veg);
                leafMat.SetColor("_BaseColor",new Color(.31f,.48f,.22f));
                leafMat.SetFloat("_WindStrength",0);
                leafMat.SetFloat("_GlobalWindInfluence",1);
                leafMat.SetFloat("_WindHeight",1.5f);
                leafMat.SetFloat("_Snap",0);
                leafMat.SetFloat("_Lighting",0);
                AssetDatabase.CreateAsset(leafMat,AssetDatabase.GenerateUniqueAssetPath(MaterialFolder+"/Environment Vegetation.mat"));
                var mesh=new Mesh
                {
                    name="Demo Blade"
                };
                var verts=new Vector3[10];
                var uv=new Vector2[10];
                var indices=new int[24];
                for(int i=0;i<5;i++)
                {
                    float t=i/4f, w=.20f*(1-.88f*t);
                    verts[i*2]=new Vector3(-w,t*1.5f,0);
                    verts[i*2+1]=new Vector3(w,t*1.5f,0);
                    uv[i*2]=new Vector2(0,t);
                    uv[i*2+1]=new Vector2(1,t);
                    if(i<4)
                    {
                        int k=i*6,b=i*2;
                        indices[k]=b;
                        indices[k+1]=b+2;
                        indices[k+2]=b+1;
                        indices[k+3]=b+1;
                        indices[k+4]=b+2;
                        indices[k+5]=b+3;
                    }
                }
                mesh.vertices=verts;
                mesh.uv=uv;
                mesh.triangles=indices;
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh,AssetDatabase.GenerateUniqueAssetPath(MaterialFolder+"/Environment Blade.asset"));
                for(int i=0;i<12;i++)
                {
                    var blade=new GameObject("Wind Test Blade "+(i+1));
                    blade.transform.position=new Vector3(-4+(i%6)*1.6f,0,1+(i/6)*2);
                    blade.transform.rotation=Quaternion.Euler(0,(i%3-1)*24,0);
                    blade.AddComponent<MeshFilter>().sharedMesh=mesh;
                    blade.AddComponent<MeshRenderer>().sharedMaterial=leafMat;
                }
                CreateWind();
                var emitter=CreateEmitter(PSXAtmosphericPreset.Snow);
                if(emitter!=null)
                {
                    emitter.followTarget=camObject.transform;
                    emitter.followMainCamera=false;
                    emitter.transform.position=camObject.transform.position;
                    emitter.Configure(true);
                    EditorUtility.SetDirty(emitter);
                }
                AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene,path)) Debug.LogWarning("PSX: demo scene could not be saved; scene remains open.");
                Debug.Log("PSX Environment Demo: open the saved scene by itself before Play. Select the Snow emitter to change presets.");
            }
            finally
            {
                if(previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
            }
        }
    }
    [CustomEditor(typeof(PSXAtmosphericEmitter))]
    internal sealed class PSXAtmosphericEmitterEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            PSXEditorUI.Intro("Atmospheric Emitter", "Optional visual particles. Apply a preset explicitly; edit its settings below. Play Mode follows the target.");
            DrawDefaultInspector();
            var emitter=(PSXAtmosphericEmitter)target;
            EditorGUILayout.Space(8);
            if (GUILayout.Button("Apply selected preset"))
            {
                if (!Application.isPlaying) Undo.RecordObject(emitter,"Apply PSX Particle Preset");
                emitter.ApplyPreset(emitter.preset);
                if(!Application.isPlaying)
                {
                    emitter.Configure(true);
                    EditorUtility.SetDirty(emitter);
                }
            }
            if (emitter.particleMaterial==null) EditorGUILayout.HelpBox("Assign an Atmospheric Particles material or create an emitter from the Environment menu.",MessageType.Warning);
            if (!Application.isPlaying && GUILayout.Button("Update Particle System preview settings"))
            {
                Undo.RecordObjects(new Object[]{emitter.GetComponent<ParticleSystem>(),emitter.GetComponent<ParticleSystemRenderer>()},"Update PSX particles");
                emitter.Configure(true);
            }
            EditorGUILayout.HelpBox("Intensity = 0 stops new particles; existing particles fade out. Rain can drive global water ripples and vegetation wetness. It does not detect roofs.",MessageType.Info);
            PSXEditorUI.HelpButton("MANUAL-EN.md","Environment guide");
        }
    }
}
