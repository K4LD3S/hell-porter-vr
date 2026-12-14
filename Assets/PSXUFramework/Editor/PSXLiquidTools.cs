using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
namespace EB.PSXFramework.Editor
{
    internal static class PSXLiquidTools
    {
        const string Root="Tools/PSX Ultimate Framework/Water/";
        const string Folder="Assets/PSXGenerated";
        static bool Ready()=>!EditorApplication.isPlayingOrWillChangePlaymode;
        static void EnsureFolder()
        {
            if(!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets","PSXGenerated");
        }
        static Material MakeMaterial(string shaderFile,string title,int queue=-1)
        {
            var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/PSXUFramework/Shaders/"+shaderFile);
            if(shader==null || !shader.isSupported) return null;
            EnsureFolder();
            var m=new Material(shader);
            if(queue>=0)m.renderQueue=queue;
            AssetDatabase.CreateAsset(m,AssetDatabase.GenerateUniqueAssetPath(Folder+"/"+title+".mat"));
            return m;
        }
        [MenuItem(Root+"Add Liquid Volume to Selected Surface",false,10)] internal static void AddVolume()
        {
            if(!Ready())return;
            var go=Selection.activeGameObject;
            if(go==null || go.GetComponent<Renderer>()==null || EditorUtility.IsPersistent(go))
            {
                EditorUtility.DisplayDialog("PSX Liquids","Select a horizontal water or lava surface in the Hierarchy.","OK");
                return;
            }
            var v=go.GetComponent<PSXLiquidVolume>();
            bool isNew=v==null;
            if(isNew)v=Undo.AddComponent<PSXLiquidVolume>(go);
            Undo.RecordObject(v,"Configure PSX Liquid");
            v.surfaceRenderer=go.GetComponent<Renderer>();
            v.useRendererBounds=true;
            var m=v.surfaceRenderer.sharedMaterial;
            if(isNew && m!=null && m.shader!=null && m.shader.name=="PSX Framework/Liquids/Lava")
            {
                v.kind=PSXLiquidVolume.LiquidKind.Lava;
                v.density=2.5f;
                v.drag=6;
                v.angularDrag=4;
            }
            EditorUtility.SetDirty(v);
            if(v.kind==PSXLiquidVolume.LiquidKind.Water && go.GetComponent<PSXWaterReflection>()==null)
                Undo.AddComponent<PSXWaterReflection>(go);
            EditorSceneManager.MarkSceneDirty(go.scene);
            if(go.GetComponent<Collider>() is Collider col && !col.isTrigger) Debug.LogWarning("A solid surface collider blocks buoyancy entry. Remove it manually if this is a liquid surface; keep the basin floor separately.",go);
            if(!v.IsHorizontal)Debug.LogWarning("PSX Liquid Volume requires a horizontal surface (Y rotation is supported).",v);
        }
        [MenuItem(Root+"Add Buoyancy to Selected Objects",false,11)] internal static void AddBodies()
        {
            if(!Ready())return;
            foreach(var go in Selection.gameObjects)
            {
                if(EditorUtility.IsPersistent(go))continue;
                if(go.GetComponent<Collider>()==null)
                {
                    Debug.LogWarning("Add a suitable collider before buoyancy.",go);
                    continue;
                }
                var b=go.GetComponent<PSXBuoyantBody>();
                if(b!=null)continue;
                b=Undo.AddComponent<PSXBuoyantBody>(go);
                Undo.RecordObject(b,"Fit PSX Buoyancy");
                b.FitSamples();
                EditorUtility.SetDirty(b);
                EditorSceneManager.MarkSceneDirty(go.scene);
            }
        }
        [MenuItem(Root+"Add Ripples and Splashes",false,12)] internal static void AddEffects()
        {
            if(!Ready())return;
            var go=Selection.activeGameObject;
            var v=go!=null?go.GetComponent<PSXLiquidVolume>():null;
            if(v==null||EditorUtility.IsPersistent(go))
            {
                EditorUtility.DisplayDialog("PSX Liquids","Select an object with PSX Liquid Volume.","OK");
                return;
            }
            var fx=go.GetComponent<PSXLiquidEffects>();
            var rippleMat=AssetDatabase.LoadAssetAtPath<Material>("Assets/PSXUFramework/Resources/PSXWaterRipple.mat");
            if(fx!=null && fx.effectsMaterial!=null)
            {
                Undo.RecordObject(fx,"Assign PSX ripple material");
                if(fx.rippleMaterial==null) fx.rippleMaterial=rippleMat;
                Undo.RecordObject(v,"Assign existing liquid effects");
                v.effects=fx;
                EditorUtility.SetDirty(fx);
                EditorUtility.SetDirty(v);
                EditorSceneManager.MarkSceneDirty(go.scene);
                return;
            }
            var mat=MakeMaterial("PSXAtmosphericParticles.shader","Liquid Effects",3100);
            if(mat==null)
            {
                EditorUtility.DisplayDialog("PSX Liquids","Particle shader missing or unsupported.","OK");
                return;
            }
            mat.SetFloat("_Shape",0);
            mat.SetFloat("_PixelGrid",0);
            EditorUtility.SetDirty(mat);
            if(fx==null)fx=Undo.AddComponent<PSXLiquidEffects>(go);
            Undo.RecordObject(fx,"Configure liquid effects");
            fx.effectsMaterial=mat;
            fx.rippleMaterial=rippleMat;
            if(v.kind==PSXLiquidVolume.LiquidKind.Lava)
            {
                fx.rippleColor=new Color(1,.48f,.08f,.75f);
                fx.splashColor=new Color(1,.35f,.04f,.9f);
            }
            Undo.RecordObject(v,"Assign liquid effects");
            v.effects=fx;
            EditorUtility.SetDirty(v);
            EditorUtility.SetDirty(fx);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(go.scene);
        }
        [MenuItem("Tools/PSX Ultimate Framework/Water/Add Planar Reflections to Selected Water",false,14)] internal static void AddReflections()
        {
            if(!Ready())return;
            var go=Selection.activeGameObject;
            var volume=go!=null?go.GetComponent<PSXLiquidVolume>():null;
            var surface=volume!=null?volume.surfaceRenderer:null;
            if(surface==null && go!=null) surface=go.GetComponent<Renderer>();
            if(volume==null || surface==null || volume.kind!=PSXLiquidVolume.LiquidKind.Water || EditorUtility.IsPersistent(go))
            {
                EditorUtility.DisplayDialog("PSX Water","Select a water object with PSX Liquid Volume and an assigned surface Renderer.","OK");
                return;
            }
            var reflection=surface.GetComponent<PSXWaterReflection>();
            if(reflection==null) reflection=Undo.AddComponent<PSXWaterReflection>(surface.gameObject);
            Undo.RecordObject(reflection,"Enable PSX Water Reflections");
            reflection.reflectionsEnabled=true;
            EditorUtility.SetDirty(reflection);
            foreach(var material in surface.sharedMaterials)
            {
                if(material==null || !material.HasProperty("_EnableReflections")) continue;
                Undo.RecordObject(material,"Enable PSX Water Reflections");
                material.SetFloat("_EnableReflections",1f);
                EditorUtility.SetDirty(material);
            }
            EditorSceneManager.MarkSceneDirty(surface.gameObject.scene);
            AssetDatabase.SaveAssets();
            Selection.activeGameObject=surface.gameObject;
            EditorGUIUtility.PingObject(reflection);
        }
        [MenuItem(Root+"Add Underwater View to Selected Camera",false,13)] internal static void AddUnderwater()
        {
            if(!Ready())return;
            var go=Selection.activeGameObject;
            if(go==null||go.GetComponent<Camera>()==null||EditorUtility.IsPersistent(go))
            {
                EditorUtility.DisplayDialog("PSX Liquids","Select the intended camera in the Hierarchy.","OK");
                return;
            }
            var view=go.GetComponent<PSXUnderwaterView>();
            if(view!=null && view.underwaterVolume!=null)return;
            EnsureFolder();
            var profile=ScriptableObject.CreateInstance<VolumeProfile>();
            var path=AssetDatabase.GenerateUniqueAssetPath(Folder+"/Underwater View.asset");
            AssetDatabase.CreateAsset(profile,path);
            var color=profile.Add<ColorAdjustments>(false);
            color.colorFilter.Override(new Color(.45f,.78f,.87f));
            color.saturation.Override(-24f);
            color.postExposure.Override(-.35f);
            AssetDatabase.AddObjectToAsset(color,profile);
            var vignette=profile.Add<PSXVignetteVolume>(false);
            vignette.intensity.Override(.35f);
            vignette.radius.Override(.6f);
            vignette.softness.Override(.45f);
            vignette.color.Override(new Color(.015f,.13f,.18f));
            AssetDatabase.AddObjectToAsset(vignette,profile);
            var child=new GameObject("PSX Underwater Volume");
            Undo.RegisterCreatedObjectUndo(child,"Create underwater volume");
            Undo.SetTransformParent(child.transform,go.transform,"Parent underwater volume");
            child.layer=go.layer;
            var volume=Undo.AddComponent<Volume>(child);
            volume.isGlobal=true;
            volume.priority=50;
            volume.weight=0;
            volume.sharedProfile=profile;
            if(view==null)view=Undo.AddComponent<PSXUnderwaterView>(go);
            Undo.RecordObject(view,"Assign underwater volume");
            view.viewTarget=go.transform;
            view.underwaterVolume=volume;
            EditorUtility.SetDirty(view);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(go.scene);
        }
        [MenuItem("Tools/PSX Ultimate Framework/Create Material/Lava",false,25)] internal static void LavaMaterial()
        {
            if(!Ready())return;
            var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/PSXUFramework/Shaders/PSXLava.shader");
            if(shader==null||!shader.isSupported)
            {
                EditorUtility.DisplayDialog("PSX Liquids","Lava shader unavailable.","OK");
                return;
            }
            var path=EditorUtility.SaveFilePanelInProject("Create Lava Material","Retro Lava","mat","Choose a location");
            if(string.IsNullOrEmpty(path))return;
            var m=new Material(shader);
            AssetDatabase.CreateAsset(m,AssetDatabase.GenerateUniqueAssetPath(path));
            AssetDatabase.SaveAssets();
            Selection.activeObject=m;
        }
        [MenuItem(Root+"Create Liquid Physics Demo Scene",false,30)] internal static void Demo()
        {
            if(!Ready())return;
            if(!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset))
            {
                EditorUtility.DisplayDialog("PSX Liquids","Use a URP project.","OK");
                return;
            }
            var path=EditorUtility.SaveFilePanelInProject("Create Liquid Physics Demo","PSX Liquid Physics Demo","unity","No existing assets or scenes will be overwritten.");
            if(string.IsNullOrEmpty(path))return;
            path=AssetDatabase.GenerateUniqueAssetPath(path);
            var waterMat=MakeMaterial("PSXWaterTransparent.shader","Liquid Demo Water");
            var lavaMat=MakeMaterial("PSXLava.shader","Liquid Demo Lava");
            var surfaceMat=MakeMaterial("PSXSurface.shader","Liquid Demo Ground");
            var effectsMat=MakeMaterial("PSXAtmosphericParticles.shader","Liquid Demo Effects",3100);
            var rippleMat=AssetDatabase.LoadAssetAtPath<Material>("Assets/PSXUFramework/Resources/PSXWaterRipple.mat");
            if(waterMat==null||lavaMat==null||surfaceMat==null||effectsMat==null||rippleMat==null)
            {
                EditorUtility.DisplayDialog("PSX Liquids","A required shader is missing or unsupported.","OK");
                return;
            }
            waterMat.SetFloat("_Snap",0);
            waterMat.SetFloat("_Lighting",0);
            waterMat.SetFloat("_Opacity",.2f);
            waterMat.SetFloat("_AbsorptionDensity",.65f);
            waterMat.SetFloat("_DepthOpacity",1);
            waterMat.SetFloat("_WaveFrequency",.65f);
            waterMat.SetFloat("_WaveHeight",.08f);
            waterMat.SetFloat("_Cull",0);
            surfaceMat.SetFloat("_Snap",0);
            surfaceMat.SetFloat("_Lighting",0);
            surfaceMat.SetColor("_BaseColor",new Color(.75f,.52f,.25f));
            effectsMat.SetFloat("_Shape",0);
            effectsMat.SetFloat("_PixelGrid",0);
            foreach(var m in new[]{waterMat,lavaMat,surfaceMat,effectsMat})EditorUtility.SetDirty(m);
            var previous=SceneManager.GetActiveScene();
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            try
            {
                var camObject=new GameObject("Liquid Demo Camera");
                var cam=camObject.AddComponent<Camera>();
                camObject.transform.SetPositionAndRotation(new Vector3(0,9,-13),Quaternion.Euler(26,0,0));
                cam.clearFlags=CameraClearFlags.SolidColor;
                cam.backgroundColor=new Color(.22f,.27f,.3f);
                cam.farClipPlane=100;
                var data=camObject.GetComponent<UniversalAdditionalCameraData>();
                if(data==null)data=camObject.AddComponent<UniversalAdditionalCameraData>();
                data.renderPostProcessing=true;
                var light=new GameObject("Directional Light").AddComponent<Light>();
                light.type=LightType.Directional;
                light.transform.rotation=Quaternion.Euler(45,-25,0);
                var water=CreatePool("Water",new Vector3(-5.5f,0,0),waterMat,effectsMat,false);
                var lava=CreatePool("Lava",new Vector3(5.5f,0,0),lavaMat,effectsMat,true);
                water.effects.rippleMaterial=rippleMat;
                lava.effects.rippleMaterial=rippleMat;
                Cube("Water basin bottom",new Vector3(-5.5f,-4.25f,0),new Vector3(10,.5f,10),surfaceMat);
                Cube("Lava basin bottom",new Vector3(5.5f,-4.25f,0),new Vector3(10,.5f,10),surfaceMat);
                AddDemoBody("Water - floating (density 0.5)",new Vector3(-7.5f,2,0),.5f,water,surfaceMat);
                AddDemoBody("Water - sinking (density 1.6)",new Vector3(-3.5f,2,0),1.6f,water,surfaceMat);
                AddDemoBody("Lava - floating (density 1.4)",new Vector3(3.5f,2,0),1.4f,lava,surfaceMat);
                AddDemoBody("Lava - sinking (density 3.5)",new Vector3(7.5f,2,0),3.5f,lava,surfaceMat);
                Selection.activeGameObject=camObject;
                AddUnderwater();
                AssetDatabase.SaveAssets();
                EditorSceneManager.SaveScene(scene,path);
                Debug.Log("PSX Liquid demo created: "+path+". Open it alone before Play; enable Water Depth Capture on your renderer for contact foam and absorption.");
            }
            finally
            {
                if(previous.IsValid()&&previous.isLoaded)SceneManager.SetActiveScene(previous);
            }
        }
        static PSXLiquidVolume CreatePool(string name,Vector3 position,Material mat,Material fxMat,bool lava)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Plane);
            go.name=name;
            go.transform.position=position;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial=mat;
            // Built-in plane is only 10x10 quads: generate a denser plane for close wave/physics agreement.
            const int n=40;
            var verts=new Vector3[(n+1)*(n+1)];
            var uv=new Vector2[verts.Length];
            var tris=new int[n*n*6];
            for(int z=0;z<=n;z++)for(int x=0;x<=n;x++)
            {
                int i=z*(n+1)+x;
                uv[i]=new Vector2(x/(float)n,z/(float)n);
                verts[i]=new Vector3((uv[i].x-.5f)*10,0,(uv[i].y-.5f)*10);
                if(x<n&&z<n)
                {
                    int j=(z*n+x)*6;
                    tris[j]=i;
                    tris[j+1]=i+n+1;
                    tris[j+2]=i+1;
                    tris[j+3]=i+1;
                    tris[j+4]=i+n+1;
                    tris[j+5]=i+n+2;
                }
            }
            var mesh=new Mesh
            {
                name="PSX Liquid Grid"
            };
            mesh.vertices=verts;
            mesh.uv=uv;
            mesh.triangles=tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var bounds=mesh.bounds;
            bounds.Expand(new Vector3(0,2,0));
            mesh.bounds=bounds;
            AssetDatabase.CreateAsset(mesh,AssetDatabase.GenerateUniqueAssetPath(Folder+"/Liquid Grid.asset"));
            go.GetComponent<MeshFilter>().sharedMesh=mesh;
            var v=go.AddComponent<PSXLiquidVolume>();
            v.surfaceRenderer=go.GetComponent<Renderer>();
            v.depth=4;
            v.current=new Vector2(.13f,0);
            v.windInfluence=0;
            var fx=go.AddComponent<PSXLiquidEffects>();
            fx.effectsMaterial=fxMat;
            v.effects=fx;
            if(lava)
            {
                v.kind=PSXLiquidVolume.LiquidKind.Lava;
                v.density=2.5f;
                v.drag=6;
                v.angularDrag=4;
                fx.rippleColor=new Color(1,.48f,.08f,.8f);
                fx.splashColor=new Color(1,.3f,.04f,.9f);
            }
            return v;
        }
        static GameObject Cube(string name,Vector3 pos,Vector3 scale,Material mat)
        {
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name=name;
            g.transform.position=pos;
            g.transform.localScale=scale;
            g.GetComponent<Renderer>().sharedMaterial=mat;
            return g;
        }
        static void AddDemoBody(string name,Vector3 pos,float density,PSXLiquidVolume liquid,Material mat)
        {
            var go=Cube(name,pos,Vector3.one,mat);
            go.AddComponent<Rigidbody>();
            var b=go.AddComponent<PSXBuoyantBody>();
            b.liquid=liquid;
            b.bodyDensity=density;
            b.FitSamples();
        }
    }
}
