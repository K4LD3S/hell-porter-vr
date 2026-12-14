using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace EB.PSXFramework.Editor {
    internal static class PSXLightingTools {
        const string Root="Tools/PSX Ultimate Framework/Lighting/";
        const string Folder="Assets/PSXGenerated/Lighting";
        const string ShaderFolder="Assets/PSXUFramework/Shaders/";
        static bool Ready()=>!EditorApplication.isPlayingOrWillChangePlaymode;
        static void EnsureFolder() {
            if(!AssetDatabase.IsValidFolder("Assets/PSXGenerated")) AssetDatabase.CreateFolder("Assets","PSXGenerated");
            if(!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/PSXGenerated","Lighting");
        }
        static bool Check(params string[] names) {
            if(!Ready()) return false;
            if(!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset)) { EditorUtility.DisplayDialog("PSX Lighting","Use a URP project.","OK"); return false; }
            foreach(string n in names) { var s=AssetDatabase.LoadAssetAtPath<Shader>(ShaderFolder+n+".shader"); if(s==null || !s.isSupported) { EditorUtility.DisplayDialog("PSX Lighting","Missing or unsupported shader: "+n,"OK"); return false; } }
            return true;
        }
        static Material MaterialFor(string file,string name,Color color,float opacity,float brightness=1) {
            EnsureFolder(); var m=new Material(AssetDatabase.LoadAssetAtPath<Shader>(ShaderFolder+file+".shader"));
            m.name=name; m.SetColor("_BaseColor",color); if(m.HasProperty("_Opacity"))m.SetFloat("_Opacity",opacity); if(m.HasProperty("_Intensity"))m.SetFloat("_Intensity",brightness);
            AssetDatabase.CreateAsset(m,AssetDatabase.GenerateUniqueAssetPath(Folder+"/"+name+".mat")); return m;
        }
        static Mesh SaveMesh(Mesh mesh,string name) { EnsureFolder(); mesh.name=name; AssetDatabase.CreateAsset(mesh,AssetDatabase.GenerateUniqueAssetPath(Folder+"/"+name+".asset")); return mesh; }
        static Mesh Cone() {
            // Open cone: one triangle per side, local +Z is the beam direction; UV.y is axial distance.
            const int n=16; var vertices=new Vector3[n*3]; var normals=new Vector3[n*3]; var uv=new Vector2[n*3]; var tris=new int[n*3];
            for(int i=0;i<n;i++) {
                float a=i*2*Mathf.PI/n,b=(i+1)*2*Mathf.PI/n; int j=i*3;
                var p=new Vector3(Mathf.Cos(a),Mathf.Sin(a),1);var q=new Vector3(Mathf.Cos(b),Mathf.Sin(b),1);
                vertices[j]=Vector3.zero;vertices[j+1]=p;vertices[j+2]=q;
                var np=new Vector3(p.x,p.y,-1).normalized;var nq=new Vector3(q.x,q.y,-1).normalized;
                normals[j]=(np+nq).normalized;normals[j+1]=np;normals[j+2]=nq;
                uv[j]=new Vector2((i+.5f)/n,0);uv[j+1]=new Vector2(i/(float)n,1);uv[j+2]=new Vector2((i+1)/(float)n,1);
                tris[j]=j;tris[j+1]=j+2;tris[j+2]=j+1;
            }
            var mesh=new Mesh();mesh.vertices=vertices;mesh.normals=normals;mesh.uv=uv;mesh.triangles=tris;mesh.RecalculateBounds();return SaveMesh(mesh,"PSX Open Cone 16");
        }
        static Mesh Quad(bool billboard) {
            var mesh=new Mesh();mesh.vertices=new[]{new Vector3(-.5f,-.5f,0),new Vector3(.5f,-.5f,0),new Vector3(.5f,.5f,0),new Vector3(-.5f,.5f,0)};
            mesh.uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up};mesh.triangles=new[]{0,1,2,0,2,3};mesh.RecalculateNormals();mesh.RecalculateBounds();
            if(billboard)mesh.bounds=new Bounds(Vector3.zero,Vector3.one*2); // conservative bounds for shader-facing quad
            return SaveMesh(mesh,billboard?"PSX Billboard Quad":"PSX Projection Quad");
        }
        static GameObject RootObject(string name,Vector3 position,Quaternion rotation) {
            var go=new GameObject(name);Undo.RegisterCreatedObjectUndo(go,"Create "+name);go.transform.SetPositionAndRotation(position,rotation);return go;
        }
        static MeshRenderer Visual(GameObject parent,string name,Mesh mesh,Material mat,Vector3 scale) {
            var go=new GameObject(name);Undo.RegisterCreatedObjectUndo(go,"Create "+name);
            Undo.SetTransformParent(go.transform,parent.transform,"Parent PSX effect");go.transform.localPosition=Vector3.zero;go.transform.localRotation=Quaternion.identity;go.transform.localScale=scale;
            go.layer=parent.layer;var filter=Undo.AddComponent<MeshFilter>(go);filter.sharedMesh=mesh;var r=Undo.AddComponent<MeshRenderer>(go);r.sharedMaterial=mat;
            r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;return r;
        }
        static Vector3 Spawn(float y=0) {var g=Selection.activeGameObject;return g!=null&&!EditorUtility.IsPersistent(g)?g.transform.position+Vector3.up*y:new Vector3(0,y,0);}
        static void Finish(GameObject go) { AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(go.scene);Selection.activeGameObject=go;SceneView.RepaintAll(); }
        static PSXLightProjection Project(GameObject root,MeshRenderer renderer,PSXLightProjection.CastDirection direction,float radius,float range) {
            var p=Undo.AddComponent<PSXLightProjection>(root);Undo.RecordObject(p,"Configure PSX projection");p.projectionRenderer=renderer;p.direction=direction;p.radius=radius;p.maxDistance=range;p.spreadPerUnit=.1f;p.distanceFade=.6f;p.Refresh();return p;
        }
        static GameObject Lamp(string name,Vector3 pos,Color color,bool flicker) {
            var root=RootObject(name,pos,Quaternion.Euler(90,0,0));
            var beam=Visual(root,"Light Beam",Cone(),MaterialFor("PSXLightBeam",name+" Beam",color,.24f,1.2f),new Vector3(2.2f,2.2f,5));
            var halo=Visual(root,"Light Halo",Quad(true),MaterialFor("PSXLightHalo",name+" Halo",color,.85f,2),new Vector3(.65f,.65f,.65f));
            var ground=Visual(root,"Ground Light",Quad(false),MaterialFor("PSXGroundLight",name+" Ground",color,.45f,1.4f),Vector3.one);
            var proj=Project(root,ground,PSXLightProjection.CastDirection.Forward,1.65f,8);proj.spreadPerUnit=.08f;proj.distanceFade=.25f;proj.Refresh();
            var light=Undo.AddComponent<PSXFakeLight>(root);Undo.RecordObject(light,"Configure PSX fake light");light.shape=PSXFakeLight.Shape.Spot;light.color=color;light.intensity=2.2f;light.range=8;light.outerAngle=60;light.innerFraction=.7f;light.normalWrap=.2f;
            if(flicker) { var f=Undo.AddComponent<PSXLightFlicker>(root);f.pattern=PSXLightFlicker.Pattern.Fluorescent;f.amount=.85f;f.speed=8;f.effectRenderers=new Renderer[]{beam,halo,ground};light.flicker=f; }
            return root;
        }
        [MenuItem(Root+"Presets/Warm Street Lamp",false,10)] internal static void Warm(){if(Check("PSXLightBeam","PSXLightHalo","PSXGroundLight"))Finish(Lamp("PSX Warm Street Lamp",Spawn(4),new Color(1,.68f,.28f),false));}
        [MenuItem(Root+"Presets/Cold Street Lamp",false,11)] internal static void Cold(){if(Check("PSXLightBeam","PSXLightHalo","PSXGroundLight"))Finish(Lamp("PSX Cold Street Lamp",Spawn(4),new Color(.38f,.7f,1),false));}
        [MenuItem(Root+"Presets/Flickering Fluorescent",false,12)] internal static void Fluorescent(){if(Check("PSXLightBeam","PSXLightHalo","PSXGroundLight"))Finish(Lamp("PSX Flickering Fluorescent",Spawn(4),new Color(.62f,1,.78f),true));}
        [MenuItem(Root+"Create Light Beam",false,20)] internal static void Beam(){if(!Check("PSXLightBeam"))return;var g=RootObject("PSX Light Beam",Spawn(3),Quaternion.Euler(90,0,0));Visual(g,"Open Cone",Cone(),MaterialFor("PSXLightBeam","Light Beam",new Color(1,.76f,.42f),.25f),new Vector3(1.7f,1.7f,4));Finish(g);}
        [MenuItem(Root+"Create Light Halo",false,21)] internal static void Halo(){if(!Check("PSXLightHalo"))return;var g=RootObject("PSX Light Halo",Spawn(2),Quaternion.identity);Visual(g,"Billboard",Quad(true),MaterialFor("PSXLightHalo","Light Halo",new Color(1,.76f,.42f),.8f,2),Vector3.one);Finish(g);}
        [MenuItem(Root+"Create Ground Light",false,22)] internal static void Ground(){if(!Check("PSXGroundLight"))return;var g=RootObject("PSX Ground Light",Spawn(3),Quaternion.identity);var r=Visual(g,"Projection",Quad(false),MaterialFor("PSXGroundLight","Ground Light",new Color(1,.76f,.42f),.6f),Vector3.one);Project(g,r,PSXLightProjection.CastDirection.Down,1.5f,8);Finish(g);}
        [MenuItem(Root+"Create Fake Point Light",false,23)] internal static void Point(){if(!Check("PSXSurface"))return;var g=RootObject("PSX Fake Point Light",Spawn(1.5f),Quaternion.identity);Undo.AddComponent<PSXFakeLight>(g);Finish(g);}
        static void AddShadow(GameObject go) {
            if(go.GetComponent<PSXLightProjection>()!=null){Debug.LogWarning("Object already has a PSX Light Projection; use a separate child anchor for another projection.",go);return;}
            var r=Visual(go,"PSX Blob Shadow",Quad(false),MaterialFor("PSXBlobShadow","Blob Shadow",Color.black,.7f),Vector3.one);
            Project(go,r,PSXLightProjection.CastDirection.Down,.65f,6);
        }
        [MenuItem(Root+"Add Blob Shadow to Selected Objects",false,24)] internal static void Shadows(){if(!Check("PSXBlobShadow"))return;foreach(var go in Selection.gameObjects){if(go==null||EditorUtility.IsPersistent(go)||!go.scene.IsValid())continue;AddShadow(go);EditorSceneManager.MarkSceneDirty(go.scene);}AssetDatabase.SaveAssets();SceneView.RepaintAll();}
        [MenuItem(Root+"Add Flicker to Selected Light",false,25)] internal static void Flicker(){if(!Ready())return;var g=Selection.activeGameObject;if(g==null||EditorUtility.IsPersistent(g)){EditorUtility.DisplayDialog("PSX Lighting","Select a Unity Light or PSX Fake Light in the Hierarchy.","OK");return;}var l=g.GetComponent<Light>();var fake=g.GetComponent<PSXFakeLight>();if(l==null&&fake==null){EditorUtility.DisplayDialog("PSX Lighting","No Light or PSX Fake Light on the selected object.","OK");return;}var f=g.GetComponent<PSXLightFlicker>();if(f==null)f=Undo.AddComponent<PSXLightFlicker>(g);Undo.RecordObject(f,"Configure flicker");f.targetLight=l;if(fake!=null){Undo.RecordObject(fake,"Link flicker");fake.flicker=f;}EditorSceneManager.MarkSceneDirty(g.scene);}
        [MenuItem(Root+"Enable Fake Lighting on Selected Materials",false,26)] internal static void EnableMaterials(){if(!Ready())return;int count=0;foreach(var o in Selection.objects)if(o is Material m&&m.HasProperty("_FakeLightInfluence")){Undo.RecordObject(m,"Enable PSX fake lighting");m.SetFloat("_FakeLightInfluence",1);EditorUtility.SetDirty(m);count++;}AssetDatabase.SaveAssets();Debug.Log("PSX Lighting enabled on "+count+" material(s). Choose Vertex Lit, Pixel Lit or Flat Lit; Unlit ignores lighting.");}
        static GameObject Cube(string name,Vector3 pos,Vector3 scale,Material mat){var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.position=pos;g.transform.localScale=scale;g.GetComponent<Renderer>().sharedMaterial=mat;return g;}
        [MenuItem(Root+"Create Lighting Demo Scene",false,40)] internal static void Demo(){
            if(!Check("PSXSurface","PSXLightBeam","PSXLightHalo","PSXGroundLight","PSXBlobShadow"))return;
            var path=EditorUtility.SaveFilePanelInProject("Create Lighting Demo","PSX Lighting Demo","unity","A new scene and unique assets will be created.");if(string.IsNullOrEmpty(path))return;path=AssetDatabase.GenerateUniqueAssetPath(path);
            var previous=SceneManager.GetActiveScene();var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);SceneManager.SetActiveScene(scene);
            try {
                RenderSettings.skybox=null;RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.12f,.12f,.15f);RenderSettings.fog=false;
                var camera=new GameObject("Lighting Demo Camera").AddComponent<Camera>();camera.transform.SetPositionAndRotation(new Vector3(0,5,-11),Quaternion.Euler(19,0,0));camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.025f,.035f,.05f);camera.farClipPlane=100;
                var data=camera.GetComponent<UniversalAdditionalCameraData>();if(data==null)data=camera.gameObject.AddComponent<UniversalAdditionalCameraData>();data.renderPostProcessing=false;
                var ground=MaterialFor("PSXSurface","Lighting Demo Surface",new Color(.55f,.55f,.58f),1);ground.SetFloat("_Lighting",2);ground.SetFloat("_Ambient",.16f);ground.SetFloat("_Snap",0);ground.SetFloat("_FakeLightInfluence",1);EditorUtility.SetDirty(ground);
                var unlit=MaterialFor("PSXSurface","Lighting Demo Unlit",new Color(.35f,.38f,.42f),1);unlit.SetFloat("_Lighting",0);unlit.SetFloat("_Snap",0);EditorUtility.SetDirty(unlit);
                Cube("Ground receiver",new Vector3(0,-.25f,1),new Vector3(15,.5f,12),ground);
                Cube("Back wall",new Vector3(0,2,5),new Vector3(15,4,.3f),ground);
                Cube("Warm light receiver",new Vector3(-2.8f,.5f,1.3f),Vector3.one,ground);Cube("Cold light receiver",new Vector3(2.8f,.5f,1.3f),Vector3.one,ground);
                Lamp("Warm Lamp",new Vector3(-4,4,1),new Color(1,.68f,.28f),false);Lamp("Cold Lamp",new Vector3(4,4,1),new Color(.38f,.7f,1),false);Lamp("Flickering Lamp",new Vector3(0,4,3),new Color(.62f,1,.78f),true);
                var cube=Cube("Blob Shadow - move Y",new Vector3(0,1.4f,-2),Vector3.one,unlit);AddShadow(cube);
                Physics.SyncTransforms();foreach(var g in scene.GetRootGameObjects())foreach(var p in g.GetComponentsInChildren<PSXLightProjection>())p.Refresh();
                AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene,path);Debug.Log("PSX Lighting demo created: "+path+". Open this scene alone before Play.");
            } finally {if(previous.IsValid()&&previous.isLoaded)SceneManager.SetActiveScene(previous);}
        }
    }
}
