using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace EB.PSXFramework.Editor {
 internal static class PSXWeatherTools {
  const string Root="Tools/PSX Ultimate Framework/Weather/", Folder="Assets/PSXGenerated/Weather";
  static bool Ready()=>!EditorApplication.isPlayingOrWillChangePlaymode;
  static void EnsureFolder(){if(!AssetDatabase.IsValidFolder("Assets/PSXGenerated"))AssetDatabase.CreateFolder("Assets","PSXGenerated");if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/PSXGenerated","Weather");}
  static T Find<T>(Scene scene) where T:Component {foreach(var root in scene.GetRootGameObjects())foreach(var c in root.GetComponentsInChildren<T>(false))if(c is Behaviour b?b.isActiveAndEnabled:true)return c;return null;}
  static PSXAtmosphericEmitter FindEmitter(Scene scene,PSXAtmosphericPreset p){foreach(var root in scene.GetRootGameObjects())foreach(var e in root.GetComponentsInChildren<PSXAtmosphericEmitter>(false))if(e.isActiveAndEnabled&&e.preset==p)return e;return null;}
  static Light FindSun(Scene scene){foreach(var root in scene.GetRootGameObjects())foreach(var l in root.GetComponentsInChildren<Light>(false))if(l.isActiveAndEnabled&&l.type==LightType.Directional)return l;return null;}
  static T New<T>(string name) where T:Component {var go=new GameObject(name);Undo.RegisterCreatedObjectUndo(go,"Create "+name);return Undo.AddComponent<T>(go);}
  static Material Make(string file,string name){EnsureFolder();var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/PSXUFramework/Shaders/"+file);if(shader==null||!shader.isSupported)throw new System.InvalidOperationException("PSX shader missing or unsupported: "+file);var mat=new Material(shader);AssetDatabase.CreateAsset(mat,AssetDatabase.GenerateUniqueAssetPath(Folder+"/"+name+".mat"));return mat;}
  static PSXWeatherManager Configure(Scene scene){
   var existing=Find<PSXWeatherManager>(scene);if(existing!=null){Selection.activeGameObject=existing.gameObject;Debug.Log("PSX Weather Manager already exists. Inspect its bindings.",existing);return existing;}
   var m=New<PSXWeatherManager>("PSX Weather Manager");
   m.rainEmitter=FindEmitter(scene,PSXAtmosphericPreset.Rain);if(m.rainEmitter==null)m.rainEmitter=PSXAtmosphereTools.CreateEmitter(PSXAtmosphericPreset.Rain);
   m.snowEmitter=FindEmitter(scene,PSXAtmosphericPreset.Snow);if(m.snowEmitter==null)m.snowEmitter=PSXAtmosphereTools.CreateEmitter(PSXAtmosphericPreset.Snow);
   m.windController=Find<PSXGlobalWind>(scene);if(m.windController==null)m.windController=New<PSXGlobalWind>("PSX Global Wind");
   m.wetnessController=Find<PSXGlobalWetness>(scene);if(m.wetnessController==null)m.wetnessController=New<PSXGlobalWetness>("PSX Global Wetness");
   m.lightningController=New<PSXWeatherLightning>("PSX Weather Lightning");m.lightningController.transform.SetParent(m.transform,false);m.lightningController.boltMaterial=Make("PSXLightning.shader","Lightning Bolt");
   var cam=Find<Camera>(scene);if(cam!=null){m.lightningController.reference=cam.transform;}
   var sky=Find<PSXSkyTime>(scene);if(sky==null&&RenderSettings.skybox!=null&&RenderSettings.skybox.HasProperty("_Hour")&&RenderSettings.skybox.HasProperty("_Azimuth")){
    sky=New<PSXSkyTime>("PSX Sky Time");sky.skyMaterial=RenderSettings.skybox;sky.hour=sky.skyMaterial.GetFloat("_Hour");sky.azimuth=sky.skyMaterial.GetFloat("_Azimuth");sky.sunLight=FindSun(scene);sky.driveSunLight=sky.sunLight!=null;EditorUtility.SetDirty(sky);
   }
   if(sky==null)Debug.LogWarning("PSX Weather: no PSX Sky Time or procedural sky found. Assign a Procedural Sky and create a Sky Time controller for day/night lighting.",m);
   // Do not automatically override existing fog profiles. User opts in, demo does it explicitly.
   m.driveFog=false;EditorUtility.SetDirty(m);EditorUtility.SetDirty(m.lightningController);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);Selection.activeGameObject=m.gameObject;return m;
  }
  [MenuItem(Root+"Create or Connect Weather Manager")] internal static void Create(){if(!Ready())return;try{Configure(SceneManager.GetActiveScene());}catch(System.Exception ex){Debug.LogError("PSX Weather setup: "+ex.Message);}}
  static GameObject Box(string name,Vector3 pos,Vector3 scale,Material mat){var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.position=pos;go.transform.localScale=scale;go.GetComponent<Renderer>().sharedMaterial=mat;return go;}
  [MenuItem(Root+"Create Dynamic Weather Demo Scene")] internal static void Demo(){
   if(!Ready())return;if(!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset)){EditorUtility.DisplayDialog("PSX Weather","Use a URP project.","OK");return;}
   var path=EditorUtility.SaveFilePanelInProject("Save weather demo","PSX Weather Demo","unity","Creates a new scene and new materials.");if(string.IsNullOrEmpty(path))return;path=AssetDatabase.GenerateUniqueAssetPath(path);var prev=SceneManager.GetActiveScene();var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);SceneManager.SetActiveScene(scene);
   try{
    var sky=Make("PSXProceduralSky.shader","Weather Sky");sky.SetFloat("_Hour",12);sky.SetFloat("_CloudCoverage",.25f);sky.SetFloat("_WindInfluence",.35f);RenderSettings.skybox=sky;RenderSettings.fog=false;
    var land=Make("PSXLayeredSurface.shader","Weather Ground");land.SetColor("_BaseColor",new Color(.38f,.42f,.36f));land.SetFloat("_Snap",0);land.SetFloat("_Lighting",0);land.SetFloat("_GlobalWetInfluence",1);
    var test=Make("PSXSurface.shader","Weather Test Cube");test.SetColor("_BaseColor",new Color(.8f,.55f,.3f));test.SetFloat("_Lighting",0);test.SetFloat("_Snap",0);
    var water=Make("PSXWaterTransparent.shader","Weather Water");water.SetFloat("_Snap",0);water.SetFloat("_Lighting",0);water.SetFloat("_RainInfluence",1);water.SetFloat("_RainStrength",1);water.SetFloat("_Opacity",.6f);
    Box("Ground",new Vector3(0,-1.3f,12),new Vector3(50,1,55),land);Box("Shore",new Vector3(-8,-.2f,6),new Vector3(8,1.2f,28),land);
    var plane=GameObject.CreatePrimitive(PrimitiveType.Plane);plane.name="Transparent Water";plane.transform.position=new Vector3(3,0,10);plane.transform.localScale=new Vector3(3,1,4);plane.GetComponent<Renderer>().sharedMaterial=water;Object.DestroyImmediate(plane.GetComponent<Collider>());
    Box("Unlit day/night reference",new Vector3(0,.7f,6),new Vector3(1.4f,2.5f,1.4f),test);Box("Water contact foam reference",new Vector3(4,0,9),new Vector3(2,3,2),test);
    var vegetation=Make("PSXVegetation.shader","Weather Vegetation");vegetation.SetColor("_BaseColor",new Color(.32f,.56f,.23f));vegetation.SetFloat("_Snap",0);vegetation.SetFloat("_Lighting",0);vegetation.SetFloat("_Cull",0);vegetation.SetFloat("_WindHeight",1.2f);vegetation.SetFloat("_GlobalWetInfluence",1);
    var mesh=new Mesh{name="Weather Demo Blade"};mesh.vertices=new[]{new Vector3(-.21f,0,0),new Vector3(.21f,0,0),new Vector3(-.16f,.4f,0),new Vector3(.16f,.4f,0),new Vector3(-.10f,.8f,0),new Vector3(.10f,.8f,0),new Vector3(-.02f,1.2f,0),new Vector3(.02f,1.2f,0)};mesh.uv=new[]{new Vector2(0,0),new Vector2(1,0),new Vector2(0,.33f),new Vector2(1,.33f),new Vector2(0,.66f),new Vector2(1,.66f),new Vector2(0,1),new Vector2(1,1)};mesh.triangles=new[]{0,2,1,1,2,3,2,4,3,3,4,5,4,6,5,5,6,7};mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,AssetDatabase.GenerateUniqueAssetPath(Folder+"/Weather Blade.asset"));
    for(int i=0;i<12;i++){var blade=new GameObject("Weather vegetation "+i);blade.transform.position=new Vector3(-8+(i%4)*.55f,.4f,2+(i/4)*1.2f);blade.transform.rotation=Quaternion.Euler(0,i*37,0);blade.AddComponent<MeshFilter>().sharedMesh=mesh;blade.AddComponent<MeshRenderer>().sharedMaterial=vegetation;}
    for(int i=0;i<4;i++)Box("Distance marker "+i,new Vector3(-7,1,12+i*7),new Vector3(2,3,2),test);
    var camGo=new GameObject("Weather Camera");camGo.tag="MainCamera";camGo.transform.position=new Vector3(-4,4,-8);camGo.transform.LookAt(new Vector3(0,1,15));var cam=camGo.AddComponent<Camera>();cam.clearFlags=CameraClearFlags.Skybox;cam.farClipPlane=160;cam.GetUniversalAdditionalCameraData().renderPostProcessing=true;camGo.AddComponent<AudioListener>();
    var sun=new GameObject("Sun").AddComponent<Light>();sun.type=LightType.Directional;sun.transform.rotation=Quaternion.Euler(60,-30,0);sun.intensity=1;
    var m=Configure(scene);m.driveFog=true;m.preset=PSXWeatherPreset.Clear;m.transitionSeconds=4;if(m.rainEmitter!=null){m.rainEmitter.followTarget=camGo.transform;m.rainEmitter.followMainCamera=false;EditorUtility.SetDirty(m.rainEmitter);}if(m.snowEmitter!=null){m.snowEmitter.followTarget=camGo.transform;m.snowEmitter.followMainCamera=false;EditorUtility.SetDirty(m.snowEmitter);}
    var time=Find<PSXSkyTime>(scene);if(time!=null){time.hour=12;time.animateTime=false;EditorUtility.SetDirty(time);}
    EditorUtility.SetDirty(m);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene,path))throw new System.InvalidOperationException("Could not save scene.");Selection.activeGameObject=m.gameObject;Debug.Log("PSX Weather: open "+path+" alone. Enter Play Mode, change Preset and Sky Time Hour. Enable PSX Renderer Feature for fog/water.");
   }catch(System.Exception ex){Debug.LogError("PSX Weather demo: "+ex);}finally{if(prev.IsValid()&&prev.isLoaded)SceneManager.SetActiveScene(prev);}
  }
 }
 [CustomEditor(typeof(PSXWeatherManager))] internal sealed class PSXWeatherManagerEditor:UnityEditor.Editor {
  public override void OnInspectorGUI(){PSXEditorUI.Intro("Dynamic Weather","Optional runtime controller. Change Preset during Play Mode. Assigned modules remain independent when disabled.");DrawDefaultInspector();var m=(PSXWeatherManager)target;
   if(m.rainEmitter==null||m.snowEmitter==null||m.windController==null||m.wetnessController==null)EditorGUILayout.HelpBox("Missing optional bindings: use Create or Connect Weather Manager on a fresh scene, or assign components manually.",MessageType.Info);
   if(m.rainEmitter!=null&&(!m.rainEmitter.affectGlobalRain||m.rainEmitter.preset!=PSXAtmosphericPreset.Rain))EditorGUILayout.HelpBox("Rain ripples require a Rain preset emitter with Affect Global Rain enabled.",MessageType.Warning);
   if(m.driveFog)EditorGUILayout.HelpBox("Weather Fog is a private runtime Global Volume. Its layer must be included in the camera Volume Mask. Existing fog overrides are blended according to Fog Priority and Weight.",MessageType.Info);
   if(Application.isPlaying){var s=m.Current;EditorGUILayout.LabelField("Current rain / snow",$"{s.rain:F2} / {s.snow:F2}");EditorGUILayout.LabelField("Current brightness",s.sceneBrightness.ToString("F2"));var r=EditorGUILayout.GetControlRect();EditorGUI.ProgressBar(r,m.TransitionProgress,"Weather transition");foreach(PSXWeatherPreset p in System.Enum.GetValues(typeof(PSXWeatherPreset)))if(GUILayout.Button("Transition to "+p))m.SetWeather(p);if(m.lightningController!=null&&GUILayout.Button("Test lightning / thunder"))m.lightningController.StrikeNow();Repaint();}
   PSXEditorUI.HelpButton("MANUAL-EN.md","Weather and day/night guide");
  }
 }
}
