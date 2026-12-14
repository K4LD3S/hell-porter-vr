using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace EB.PSXFramework.Editor {
    internal static class PSXLivingEnvironmentTools {
        const string Root="Tools/PSX Ultimate Framework/Living Environment/";
        const string Folder="Assets/PSXGenerated/LivingEnvironment";
        static bool Ready()=>!EditorApplication.isPlayingOrWillChangePlaymode;
        static void EnsureFolder(){if(!AssetDatabase.IsValidFolder("Assets/PSXGenerated"))AssetDatabase.CreateFolder("Assets","PSXGenerated");if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/PSXGenerated","LivingEnvironment");}
        static Material Mat(string file,string name,Color color){
            var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/PSXUFramework/Shaders/"+file+".shader");
            if(shader==null||!shader.isSupported)throw new System.InvalidOperationException("Shader unavailable: "+file);
            var m=new Material(shader);if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",color);if(m.HasProperty("_Snap"))m.SetFloat("_Snap",0);if(m.HasProperty("_Lighting"))m.SetFloat("_Lighting",0);if(m.HasProperty("_Cull"))m.SetFloat("_Cull",0);
            AssetDatabase.CreateAsset(m,AssetDatabase.GenerateUniqueAssetPath(Folder+"/"+name+".mat"));return m;
        }
        // Original minimal low-poly shapes, facing +Z; no third-party models.
        static Mesh MakeMesh(PSXBoidPreset preset){
            Vector3[] v;int[] tris;
            if(preset==PSXBoidPreset.Fish){v=new[]{new Vector3(0,0,.65f),new Vector3(-.17f,0,0),new Vector3(0,.22f,0),new Vector3(.17f,0,0),new Vector3(0,-.15f,0),new Vector3(0,0,-.48f),new Vector3(0,.27f,-.85f),new Vector3(0,-.27f,-.85f)};tris=new[]{0,2,1,0,3,2,0,4,3,0,1,4,5,1,2,5,2,3,5,3,4,5,4,1,5,6,7};}
            else if(preset==PSXBoidPreset.Birds){v=new[]{new Vector3(0,0,.55f),new Vector3(-.11f,0,0),new Vector3(.11f,0,0),new Vector3(0,.12f,-.1f),new Vector3(0,-.09f,-.1f),new Vector3(0,0,-.5f),new Vector3(-.85f,.13f,-.18f),new Vector3(-.47f,.05f,-.43f),new Vector3(.85f,.13f,-.18f),new Vector3(.47f,.05f,-.43f)};tris=new[]{0,1,3,0,3,2,0,2,4,0,4,1,5,3,1,5,2,3,5,4,2,5,1,4,1,6,7,1,7,5,2,9,8,2,5,9};}
            else{v=new[]{new Vector3(0,0,.4f),new Vector3(-.14f,.1f,0),new Vector3(.14f,.1f,0),new Vector3(0,-.12f,0),new Vector3(0,0,-.42f),new Vector3(-.65f,.15f,.16f),new Vector3(-.55f,.15f,-.24f),new Vector3(.65f,.15f,.16f),new Vector3(.55f,.15f,-.24f)};tris=new[]{0,1,2,0,2,3,0,3,1,4,2,1,4,3,2,4,1,3,1,5,6,2,8,7};}
            var mesh=new Mesh{name="PSX "+preset+" Model"};mesh.vertices=v;mesh.triangles=tris;var uv=new Vector2[v.Length];for(int i=0;i<v.Length;i++)uv[i]=new Vector2(v[i].x+.5f,v[i].z+.5f);mesh.uv=uv;mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,AssetDatabase.GenerateUniqueAssetPath(Folder+"/"+preset+" Model.asset"));return mesh;
        }
        internal static PSXBoidFlock Create(PSXBoidPreset preset){if(!Ready())return null;EnsureFolder();var mesh=MakeMesh(preset);var mat=Mat("PSXSurface",preset+" Model",preset==PSXBoidPreset.Fish?new Color(.85f,.76f,.35f):preset==PSXBoidPreset.Birds?new Color(.83f,.85f,.8f):new Color(.9f,.66f,.25f));var go=new GameObject("PSX "+preset+" Flock");Undo.RegisterCreatedObjectUndo(go,"Create PSX Flock");var f=Undo.AddComponent<PSXBoidFlock>(go);f.ApplyPreset(preset);f.fallbackMesh=mesh;f.fallbackMaterial=mat;EditorUtility.SetDirty(f);AssetDatabase.SaveAssets();Selection.activeGameObject=go;return f;}
        [MenuItem(Root+"Create Fish School")] internal static void Fish()=>Create(PSXBoidPreset.Fish);
        [MenuItem(Root+"Create Bird Flock")] internal static void Birds()=>Create(PSXBoidPreset.Birds);
        [MenuItem(Root+"Create Insect Swarm")] internal static void Insects()=>Create(PSXBoidPreset.Insects);
        [MenuItem(Root+"Add Vegetation Interactor to Selected Objects")] internal static void Interactors(){if(!Ready())return;int count=0;foreach(var go in Selection.gameObjects){if(!go.scene.IsValid()||go.GetComponent<PSXVegetationInteractor>()!=null)continue;Undo.AddComponent<PSXVegetationInteractor>(go);count++;}Debug.Log("PSX: added "+count+" vegetation interactor(s).");}
        static GameObject Primitive(string name,PrimitiveType type,Vector3 pos,Vector3 scale,Material mat){var go=GameObject.CreatePrimitive(type);go.name=name;go.transform.position=pos;go.transform.localScale=scale;go.GetComponent<Renderer>().sharedMaterial=mat;return go;}
        static Mesh Blade(){var mesh=new Mesh{name="PSX Interactive Blade"};var verts=new Vector3[10];var uv=new Vector2[10];var tris=new int[24];for(int j=0;j<5;j++){float t=j/4f,w=.16f*(1-.92f*t);verts[j*2]=new Vector3(-w,t*1.4f,0);verts[j*2+1]=new Vector3(w,t*1.4f,0);uv[j*2]=new Vector2(0,t);uv[j*2+1]=new Vector2(1,t);if(j<4){int k=j*6,b=j*2;tris[k]=b;tris[k+1]=b+2;tris[k+2]=b+1;tris[k+3]=b+1;tris[k+4]=b+2;tris[k+5]=b+3;}}mesh.vertices=verts;mesh.uv=uv;mesh.triangles=tris;mesh.RecalculateNormals();mesh.RecalculateBounds();var bounds=mesh.bounds;bounds.Expand(2f);mesh.bounds=bounds;AssetDatabase.CreateAsset(mesh,AssetDatabase.GenerateUniqueAssetPath(Folder+"/Interactive Blade.asset"));return mesh;}
        [MenuItem(Root+"Create Living Environment Demo Scene")] internal static void Demo(){
            if(!Ready())return;if(!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset)){EditorUtility.DisplayDialog("PSX Living Environment","Use a URP project.","OK");return;}
            var path=EditorUtility.SaveFilePanelInProject("Save living environment demo","PSX Living Environment Demo","unity","Existing scenes and assets will not be overwritten.");if(string.IsNullOrEmpty(path))return;path=AssetDatabase.GenerateUniqueAssetPath(path);EnsureFolder();
            var prev=SceneManager.GetActiveScene();var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);SceneManager.SetActiveScene(scene);
            try{
                var ground=Mat("PSXSurface","Living Ground",new Color(.25f,.32f,.23f));var water=Mat("PSXWaterTransparent","Rain Water",new Color(.15f,.52f,.61f,1));water.SetFloat("_Opacity",.24f);water.SetFloat("_DepthOpacity",.25f);water.SetFloat("_WaveHeight",.02f);water.SetFloat("_RainStrength",1);water.SetFloat("_RainSpacing",.55f);water.SetFloat("_PatternPixelSize",0);water.SetFloat("_PatternStrength",.15f);
                Primitive("Ground",PrimitiveType.Cube,new Vector3(0,-.3f,0),new Vector3(12,.6f,12),ground);
                // Separate raised pond, floor below water; avoid solid collider at the water plane.
                Primitive("Pond floor",PrimitiveType.Cube,new Vector3(4,.12f,0),new Vector3(5,.24f,7),ground);
                var plane=Primitive("Rain water",PrimitiveType.Plane,new Vector3(4,2.1f,0),new Vector3(.5f,1,.7f),water);Object.DestroyImmediate(plane.GetComponent<Collider>());
                var veg=Mat("PSXVegetation","Reactive Vegetation",new Color(.44f,.64f,.25f));veg.SetFloat("_WindHeight",1.4f);veg.SetFloat("_WindStrength",.02f);veg.SetFloat("_RainVegetation",1);veg.SetFloat("_InteractionInfluence",1);veg.SetFloat("_VegetationWetDarken",.55f);var blade=Blade();
                for(int i=0;i<30;i++){var go=new GameObject("Reactive blade "+(i+1));go.transform.position=new Vector3(-4+(i%6)*.55f,0,-1.5f+(i/6)*.65f);go.transform.rotation=Quaternion.Euler(0,i*37,0);go.AddComponent<MeshFilter>().sharedMesh=blade;go.AddComponent<MeshRenderer>().sharedMaterial=veg;}
                var marker=Primitive("Move me through grass in Play Mode",PrimitiveType.Sphere,new Vector3(-3, .65f,-2),Vector3.one*.65f,ground);var interactor=marker.AddComponent<PSXVegetationInteractor>();interactor.radius=1.45f;interactor.strength=1.2f;
                var fish=Create(PSXBoidPreset.Fish);fish.transform.position=new Vector3(4,1.12f,0);fish.areaSize=new Vector3(4,1.25f,6);fish.modelScale=.26f;fish.count=24;fish.speed=1.05f;fish.neighborRadius=1.3f;fish.separationRadius=.22f;
                var birds=Create(PSXBoidPreset.Birds);birds.transform.position=new Vector3(0,5.5f,1);birds.areaSize=new Vector3(10,2.2f,9);birds.modelScale=.35f;birds.count=16;birds.speed=2.6f;
                var camGo=new GameObject("Demo Camera");camGo.tag="MainCamera";camGo.transform.position=new Vector3(0,8,-12);camGo.transform.LookAt(new Vector3(1,1.8f,0));var cam=camGo.AddComponent<Camera>();cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.32f,.4f,.43f);cam.farClipPlane=100;cam.GetUniversalAdditionalCameraData().renderPostProcessing=true;
                var rain=PSXAtmosphereTools.CreateEmitter(PSXAtmosphericPreset.Rain);if(rain==null)throw new System.InvalidOperationException("Rain emitter creation failed.");rain.followTarget=null;rain.followMainCamera=false;rain.transform.position=Vector3.zero;rain.areaWidth=25;rain.areaDepth=25;rain.spawnHeight=7;rain.lifetime=1.4f;rain.Configure(true);
                var wind=new GameObject("Global Wind");wind.AddComponent<PSXGlobalWind>();
                var lightGo=new GameObject("Directional Light");lightGo.transform.rotation=Quaternion.Euler(50,-30,0);lightGo.AddComponent<Light>().type=LightType.Directional;
                foreach(var m in new[]{ground,water,veg})EditorUtility.SetDirty(m);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene,path))throw new System.InvalidOperationException("Could not save demo scene.");Selection.activeGameObject=marker;Debug.Log("PSX: open "+path+" by itself and enter Play Mode. Move the sphere through the grass and change Rain Intensity.");
            }catch(System.Exception ex){Debug.LogError("PSX Living demo: "+ex);}finally{if(prev.IsValid()&&prev.isLoaded)SceneManager.SetActiveScene(prev);}
        }
    }
    [CustomEditor(typeof(PSXBoidFlock))]
    internal sealed class PSXBoidFlockEditor:UnityEditor.Editor{
        public override void OnInspectorGUI(){PSXEditorUI.Intro("Boid Flock","Visual-only flocking. Assign your own prefab or use a generated low-poly model. +Z is forward.");DrawDefaultInspector();var f=(PSXBoidFlock)target;
            if(GUILayout.Button("Apply preset settings (keeps model)")){Undo.RecordObject(f,"Apply flock preset");f.ApplyPreset(f.preset);EditorUtility.SetDirty(f);if(Application.isPlaying)f.Rebuild();}
            if(Application.isPlaying&&GUILayout.Button("Rebuild flock"))f.Rebuild();EditorGUILayout.HelpBox("Count, seed, model, model scale and rotation require Rebuild in Play. Keep models free of gameplay scripts and dynamic Rigidbody components. Bounds are local to the flock. The built-in simulation does not avoid obstacles.",MessageType.Info);PSXEditorUI.HelpButton("MANUAL-EN.md","Living environment guide");}
    }
}
