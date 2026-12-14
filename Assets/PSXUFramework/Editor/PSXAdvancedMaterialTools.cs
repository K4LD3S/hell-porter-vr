using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
namespace EB.PSXFramework.Editor {
 internal static class PSXAdvancedMaterialTools {
  const string Root="Tools/PSX Ultimate Framework/";
  const string Folder="Assets/PSXUFramework/Shaders/";
  const string Layered="PSXLayeredSurface",Glass="PSXRetroGlass",TerrainFile="PSXTerrain";
  static Shader Find(string name)=>AssetDatabase.LoadAssetAtPath<Shader>(Folder+name+".shader");
  static bool Ready()=>!EditorApplication.isPlayingOrWillChangePlaymode;
  static Material NewMaterial(string file,string title){var s=Find(file);if(s==null||!s.isSupported){EditorUtility.DisplayDialog("PSX Materials","Missing or unsupported shader: "+file,"OK");return null;}return new Material(s){name=title};}
  static void Preset(Material m,string kind){
   if(kind=="Dirt"){m.SetFloat("_Layer1Amount",.7f);m.SetColor("_Layer1Color",new Color(.43f,.32f,.2f,1));m.SetFloat("_Layer1Mode",0);}
   if(kind=="Wet"){m.SetFloat("_Wetness",.85f);m.SetFloat("_WetDarken",.45f);m.SetFloat("_WetGloss",1.2f);m.SetFloat("_Lighting",2);}
   if(kind=="Frosted"){m.SetFloat("_Opacity",.35f);m.SetFloat("_GlassFrost",.7f);m.SetFloat("_GlassDirt",.08f);}
  }
  static void Create(string file,string title,string preset=""){
   if(!Ready())return;var m=NewMaterial(file,title);if(m==null)return;
   var path=EditorUtility.SaveFilePanelInProject("Create PSX material",title,"mat","Choose a new material asset.");
   if(string.IsNullOrEmpty(path)){Object.DestroyImmediate(m);return;}Preset(m,preset);
   AssetDatabase.CreateAsset(m,AssetDatabase.GenerateUniqueAssetPath(path));AssetDatabase.SaveAssets();Selection.activeObject=m;EditorGUIUtility.PingObject(m);
  }
  [MenuItem(Root+"Create Material/Layered Surface")] internal static void CreateLayered()=>Create(Layered,"PSX Layered Surface");
  [MenuItem(Root+"Create Material/Dirty Surface")] internal static void CreateDirty()=>Create(Layered,"PSX Dirty Surface","Dirt");
  [MenuItem(Root+"Create Material/Wet Surface")] internal static void CreateWet()=>Create(Layered,"PSX Wet Surface","Wet");
  [MenuItem(Root+"Create Material/Retro Glass")] internal static void CreateGlass()=>Create(Glass,"PSX Retro Glass");
  [MenuItem(Root+"Create Material/Frosted Glass")] internal static void CreateFrosted()=>Create(Glass,"PSX Frosted Glass","Frosted");
  [MenuItem(Root+"Create Material/PSX Terrain")] internal static void CreateTerrain()=>Create(TerrainFile,"PSX Terrain");
  [MenuItem(Root+"Materials/Create Global Wetness")] internal static void CreateGlobal(){
   if(!Ready())return;var go=new GameObject("PSX Global Wetness");Undo.RegisterCreatedObjectUndo(go,"Create PSX Global Wetness");Undo.AddComponent<PSXGlobalWetness>(go);Selection.activeGameObject=go;EditorSceneManager.MarkSceneDirty(go.scene);
  }
  [MenuItem(Root+"Materials/Prepare Selected Terrain")] internal static void PrepareTerrain(){
   if(!Ready())return;var go=Selection.activeGameObject;var t=go==null?null:go.GetComponent<Terrain>();
   if(t==null||t.terrainData==null){EditorUtility.DisplayDialog("PSX Terrain","Select a Terrain in the Hierarchy.","OK");return;}
   if(t.terrainData.terrainLayers.Length>4){EditorUtility.DisplayDialog("PSX Terrain","This shader supports four layers. Reduce layers manually or keep native URP Terrain/Lit.","OK");return;}
   if(!EditorUtility.DisplayDialog("PSX Terrain","Create a new material, assign it, disable Draw Instanced and increase Base Map Distance to 20000. Existing TerrainData and painted layers are not changed.","Continue","Cancel"))return;
   var m=NewMaterial(TerrainFile,"PSX Terrain");if(m==null)return;
   string path=EditorUtility.SaveFilePanelInProject("Save terrain material","PSX Terrain","mat","Choose a new asset.");if(string.IsNullOrEmpty(path)){Object.DestroyImmediate(m);return;}
   m.SetFloat("_Lighting",2);m.SetFloat("_Ambient",.08f);m.SetFloat("_EnvironmentLightInfluence",1);
   AssetDatabase.CreateAsset(m,AssetDatabase.GenerateUniqueAssetPath(path));Undo.RecordObject(t,"Prepare PSX Terrain");t.materialTemplate=m;t.drawInstanced=false;t.basemapDistance=20000;EditorUtility.SetDirty(t);EditorSceneManager.MarkSceneDirty(t.gameObject.scene);AssetDatabase.SaveAssets();Selection.activeGameObject=go;
  }
  static Material SaveMat(string folder,string file,string name,string preset=""){
   var m=NewMaterial(file,name);if(m==null)throw new System.InvalidOperationException(file);Preset(m,preset);AssetDatabase.CreateAsset(m,folder+"/"+name+".mat");return m;
  }
  static Texture2D Texture(string folder,string name,System.Func<int,int,Color> pixel,bool linear=false){
   const int size=32;var t=new Texture2D(size,size,TextureFormat.RGBA32,true,linear){name=name,filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Repeat};
   var colors=new Color[size*size];for(int y=0;y<size;y++)for(int x=0;x<size;x++)colors[y*size+x]=pixel(x,y);t.SetPixels(colors);t.Apply(true,false);AssetDatabase.CreateAsset(t,folder+"/"+name+".asset");return t;
  }
  static float Noise(int x,int y){unchecked{uint n=(uint)(x*374761393+y*668265263);n=(n^(n>>13))*1274126177u;return ((n^(n>>16))&65535)/65535f;}}
  static GameObject Primitive(string name,PrimitiveType type,Vector3 pos,Vector3 scale,Material m){var g=GameObject.CreatePrimitive(type);g.name=name;g.transform.position=pos;g.transform.localScale=scale;g.GetComponent<Renderer>().sharedMaterial=m;return g;}
  static TerrainLayer Layer(string folder,string name,Texture2D tex){var l=new TerrainLayer{name=name,diffuseTexture=tex,tileSize=new Vector2(2,2)};AssetDatabase.CreateAsset(l,folder+"/"+name+".terrainlayer");return l;}
  [MenuItem(Root+"Materials/Create Advanced Materials Demo Scene")] internal static void Demo(){
   if(!Ready())return;
   if(!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset)){EditorUtility.DisplayDialog("PSX Materials","Use a URP project.","OK");return;}
   foreach(var file in new[]{Layered,Glass,TerrainFile,"PSXSurface"}){var shader=Find(file);if(shader==null||!shader.isSupported){EditorUtility.DisplayDialog("PSX Materials","Missing or unsupported shader: "+file,"OK");return;}}
   string path=EditorUtility.SaveFilePanelInProject("Save new demo scene","PSX Advanced Materials Demo","unity","Existing scenes and assets will not be overwritten.");if(string.IsNullOrEmpty(path))return;
   path=AssetDatabase.GenerateUniqueAssetPath(path);string parent=Path.GetDirectoryName(path).Replace('\\','/');string dir=AssetDatabase.GenerateUniqueAssetPath(parent+"/"+Path.GetFileNameWithoutExtension(path)+" Assets");
   string folder=AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder(parent,Path.GetFileName(dir)));if(string.IsNullOrEmpty(folder)){Debug.LogError("PSX: could not create demo asset folder.");return;}
   var previous=SceneManager.GetActiveScene();var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);SceneManager.SetActiveScene(scene);
   try{
    var brick=Texture(folder,"Brick",(x,y)=>{int row=y/8;int xx=(x+(row%2)*8)%16;return y%8==0||xx==0?new Color(.18f,.17f,.15f):Color.Lerp(new Color(.42f,.22f,.13f),new Color(.75f,.47f,.29f),Noise(x,y));});
    var mask=Texture(folder,"Overlay Mask RG",(x,y)=>{float a=Mathf.Clamp01((1-y/31f)*1.5f+Noise(x/3,y/3)*.5f-.35f);float b=Mathf.Clamp01(Noise(x/4,y/4)*1.8f-.65f);return new Color(a,b,0,1);},true);
    var grass=Texture(folder,"Grass",(x,y)=>Color.Lerp(new Color(.19f,.28f,.12f),new Color(.45f,.53f,.24f),Noise(x,y)));
    var dirt=Texture(folder,"Dirt",(x,y)=>Color.Lerp(new Color(.25f,.17f,.1f),new Color(.57f,.44f,.27f),Noise(x,y)));
    var stone=Texture(folder,"Stone",(x,y)=>Color.Lerp(new Color(.28f,.3f,.3f),new Color(.59f,.6f,.57f),Noise(x,y)));
    var dry=SaveMat(folder,Layered,"Dry Brick");dry.SetTexture("_BaseMap",brick);dry.SetFloat("_Snap",0);dry.SetFloat("_Affine",0);dry.SetFloat("_Lighting",2);
    var layered=SaveMat(folder,Layered,"Dirt and Moss","Dirt");layered.SetTexture("_BaseMap",brick);layered.SetTexture("_LayerMask",mask);layered.SetTexture("_Layer2Map",grass);layered.SetFloat("_Layer2Amount",.9f);layered.SetColor("_Layer2Color",Color.white);layered.SetFloat("_Snap",0);layered.SetFloat("_Affine",0);layered.SetFloat("_Lighting",2);
    var wet=SaveMat(folder,Layered,"Wet Brick","Wet");wet.SetTexture("_BaseMap",brick);wet.SetFloat("_Snap",0);wet.SetFloat("_Affine",0);wet.SetFloat("_GlobalWetInfluence",1);wet.SetFloat("_Wetness",0);
    var glass=SaveMat(folder,Glass,"Clear Glass");glass.SetFloat("_GlassDirt",0);glass.SetFloat("_GlassFrost",0);glass.SetFloat("_Opacity",.12f);
    var frosted=SaveMat(folder,Glass,"Frosted Glass","Frosted");
    var ground=SaveMat(folder,"PSXSurface","Floor");ground.SetColor("_BaseColor",new Color(.45f,.46f,.43f));ground.SetFloat("_Snap",0);ground.SetFloat("_Lighting",2);
    Primitive("Floor",PrimitiveType.Cube,new Vector3(-4,-.2f,0),new Vector3(10,.4f,10),ground);
    Primitive("Dry",PrimitiveType.Cube,new Vector3(-7,1,1),new Vector3(1.8f,2,1),dry);
    Primitive("Dirt and Moss",PrimitiveType.Cube,new Vector3(-4.7f,1,1),new Vector3(1.8f,2,1),layered);
    Primitive("Wet",PrimitiveType.Cube,new Vector3(-2.4f,1,1),new Vector3(1.8f,2,1),wet);
    Primitive("Clear Glass",PrimitiveType.Quad,new Vector3(-7,1.2f,-2),new Vector3(1.8f,2.1f,1),glass);
    Primitive("Frosted Glass",PrimitiveType.Quad,new Vector3(-4.7f,1.2f,-2),new Vector3(1.8f,2.1f,1),frosted);
    var data=new TerrainData{heightmapResolution=33,alphamapResolution=32,size=new Vector3(10,2,10)};AssetDatabase.CreateAsset(data,folder+"/Demo Terrain.asset");
    data.terrainLayers=new[]{Layer(folder,"Grass Layer",grass),Layer(folder,"Dirt Layer",dirt),Layer(folder,"Stone Layer",stone)};
    var heights=new float[33,33];for(int y=0;y<33;y++)for(int x=0;x<33;x++)heights[y,x]=.12f+.22f*Mathf.PerlinNoise(x*.1f,y*.1f);data.SetHeights(0,0,heights);
    var alpha=new float[32,32,3];for(int y=0;y<32;y++)for(int x=0;x<32;x++){float road=1-Mathf.SmoothStep(0,1,Mathf.Clamp01((Mathf.Abs(x-15-Mathf.Sin(y*.2f)*4)-2)/3));float rock=Mathf.Clamp01((Mathf.PerlinNoise(x*.16f,y*.16f)-.48f)*3)*(1-road);alpha[y,x,0]=1-road-rock;alpha[y,x,1]=road;alpha[y,x,2]=rock;}data.SetAlphamaps(0,0,alpha);
    var terrain=Terrain.CreateTerrainGameObject(data);terrain.name="PSX Terrain (3 painted layers)";terrain.transform.position=new Vector3(1,-.2f,-4);var t=terrain.GetComponent<Terrain>();t.drawInstanced=false;t.basemapDistance=20000;t.materialTemplate=SaveMat(folder,TerrainFile,"PSX Terrain");t.materialTemplate.SetFloat("_Snap",0);t.materialTemplate.SetFloat("_Lighting",2);t.materialTemplate.SetFloat("_BlendSharpness",2);t.materialTemplate.SetFloat("_GlobalWetInfluence",1);
    var controller=new GameObject("PSX Global Wetness");controller.AddComponent<PSXGlobalWetness>().wetness=.85f;
    var light=new GameObject("Directional Light");light.transform.rotation=Quaternion.Euler(40,-25,0);var l=light.AddComponent<Light>();l.type=LightType.Directional;l.intensity=1.2f;
    var cam=new GameObject("Demo Camera");cam.transform.position=new Vector3(0,7,-15);cam.transform.LookAt(new Vector3(0,1,1));var c=cam.AddComponent<Camera>();c.clearFlags=CameraClearFlags.SolidColor;c.backgroundColor=new Color(.36f,.44f,.47f);c.fieldOfView=55;c.farClipPlane=100;c.GetUniversalAdditionalCameraData().renderPostProcessing=true;
    foreach(var m in new[]{dry,layered,wet,glass,frosted,ground,t.materialTemplate})EditorUtility.SetDirty(m);EditorUtility.SetDirty(data);AssetDatabase.SaveAssets();
    if(!EditorSceneManager.SaveScene(scene,path))throw new System.InvalidOperationException("Unable to save scene");Selection.activeGameObject=controller;Debug.Log("PSX: created "+path+". Open only this scene for testing.");
   }catch(System.Exception ex){Debug.LogError("PSX materials demo failed; generated assets may remain. "+ex);}
   finally{if(previous.IsValid()&&previous.isLoaded)SceneManager.SetActiveScene(previous);}
  }
 }
}
