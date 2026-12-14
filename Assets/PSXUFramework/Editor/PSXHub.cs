using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace EB.PSXFramework.Editor
{
    public sealed class PSXHub : EditorWindow
    {
        Vector2 scroll;
        static readonly string[] profiles =
        {
            "Authentic PSX", "Modern Retro", "Low Color", "Analog Horror", "CRT Arcade", "Silent Fog", "Clean VHS", "Soft Film"
        };
        static readonly string[] descriptions =
        {
            "Classic pixel grid and color depth.", "A lighter retro look.", "Strong color reduction.", "PSX with VHS and CRT.", "Classic display simulation.", "Distance fog and retro pixels.", "Tape effects without pixelization.", "Gentle grain, vignette and color treatment."
        };
        static readonly string[] materials =
        {
            "Retro Surface", "Vegetation", "Opaque Water", "Transparent Water", "URP Terrain Compatible", "Lava", "Layered Surface", "Dirty Surface", "Wet Surface", "Retro Glass", "Frosted Glass", "PSX Terrain"
        };
        [MenuItem("Tools/PSX Ultimate Framework/Welcome & Tools", false, 0)] public static void Open()
        {
            var w=GetWindow<PSXHub>("PSX Ultimate Framework");
            w.minSize=new Vector2(330,340);
        }
        void OnGUI()
        {
            scroll=EditorGUILayout.BeginScrollView(scroll);
            PSXEditorUI.Brand("Welcome & Tools");
            EditorGUILayout.LabelField("1.0  |  Pre-release update", EditorStyles.miniLabel);
            EditorGUILayout.HelpBox("Create assets, inspect the active renderer and open the offline guides. Nothing is installed or changed automatically.", MessageType.Info);
            if (PSXEditorUI.Section("Hub", "Developer Experience"))
            {
                if (GUILayout.Button("Open Developer Toolkit", GUILayout.Height(30))) PSXDeveloperWindow.Open();
                PSXEditorUI.HelpButton("MANUAL-EN.md", "Presets, batch tools and diagnostics guide");
            }
            if (PSXEditorUI.Section("Hub","Project status"))
            {
                var pipeline=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
                EditorGUILayout.LabelField("Active pipeline",pipeline==null?"Not URP":pipeline.name);
                if(pipeline!=null)
                {
                    EditorGUILayout.LabelField("Depth Texture",pipeline.supportsCameraDepthTexture?"On":"Off");
                    EditorGUILayout.LabelField("MSAA",pipeline.msaaSampleCount+"x");
                    var list=new SerializedObject(pipeline).FindProperty("m_RendererDataList");
                    if(list!=null && list.isArray) for(int i=0;i<list.arraySize;i++)
                    {
                        var renderer=list.GetArrayElementAtIndex(i).objectReferenceValue as UniversalRendererData;
                        if(renderer==null)continue;
                        int total=0,active=0;
                        bool water=false;
                        foreach(var feature in renderer.rendererFeatures) if(feature is PSXRetroRendererFeature)
                        {
                            total++;
                            if(feature.isActive)
                            {
                                active++;
                                var capture=new SerializedObject(feature).FindProperty("waterDepthCapture");
                                water |= capture!=null && capture.boolValue;
                            }
                        }
                        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                        EditorGUILayout.LabelField(renderer.name,EditorStyles.boldLabel);
                        EditorGUILayout.LabelField("PSX features",active+" active / "+total+" total");
                        EditorGUILayout.LabelField("Water depth capture",water?"On":"Off");
                        if(active>1)EditorGUILayout.HelpBox("Multiple active PSX features may duplicate effects.",MessageType.Warning);
                        if(GUILayout.Button("Select renderer"))
                        {
                            Selection.activeObject=renderer;
                            EditorGUIUtility.PingObject(renderer);
                        }
                        EditorGUILayout.EndVertical();
                    }
                }
                if(GUILayout.Button("Open optional Setup")) EditorApplication.ExecuteMenuItem("Tools/PSX Ultimate Framework/Setup");
            }
            if(PSXEditorUI.Section("Hub","Volume profiles", false)) for(int i=0;i<profiles.Length;i++)
            {
                if(GUILayout.Button(new GUIContent(profiles[i],descriptions[i]))) EditorApplication.ExecuteMenuItem("Tools/PSX Ultimate Framework/Create Profile/"+profiles[i]);
                EditorGUILayout.LabelField(descriptions[i],EditorStyles.wordWrappedMiniLabel);
            }
            if(PSXEditorUI.Section("Hub","Materials", false)) foreach(var name in materials) if(GUILayout.Button(name))EditorApplication.ExecuteMenuItem("Tools/PSX Ultimate Framework/Create Material/"+name);
            if(PSXEditorUI.Section("Hub","Environment", false))
            {
                if(GUILayout.Button("Create Global Wind")) PSXAtmosphereTools.CreateWind();
                foreach(PSXAtmosphericPreset preset in System.Enum.GetValues(typeof(PSXAtmosphericPreset)))
                if(GUILayout.Button("Create "+preset)) PSXAtmosphereTools.Create(preset);
                if(GUILayout.Button("Create environment demo scene")) PSXAtmosphereTools.CreateDemo();
                PSXEditorUI.HelpButton("MANUAL-EN.md","Environment guide");
            }
            if(PSXEditorUI.Section("Hub","Water and liquid physics", false))
            {
                if(GUILayout.Button("Add liquid volume to selected surface")) PSXLiquidTools.AddVolume();
                if(GUILayout.Button("Add buoyancy to selected objects")) PSXLiquidTools.AddBodies();
                if(GUILayout.Button("Add ripples and splashes")) PSXLiquidTools.AddEffects();
                if(GUILayout.Button("Add underwater view to selected camera")) PSXLiquidTools.AddUnderwater();
                if(GUILayout.Button("Create liquid physics demo scene")) PSXLiquidTools.Demo();
                PSXEditorUI.HelpButton("MANUAL-EN.md","Liquid physics guide");
            }
            if(PSXEditorUI.Section("Hub","Retro Lighting", false))
            {
                if(GUILayout.Button("Warm street lamp")) PSXLightingTools.Warm();
                if(GUILayout.Button("Cold street lamp")) PSXLightingTools.Cold();
                if(GUILayout.Button("Flickering fluorescent")) PSXLightingTools.Fluorescent();
                if(GUILayout.Button("Create light beam")) PSXLightingTools.Beam();
                if(GUILayout.Button("Create light halo")) PSXLightingTools.Halo();
                if(GUILayout.Button("Create ground light")) PSXLightingTools.Ground();
                if(GUILayout.Button("Create fake point light")) PSXLightingTools.Point();
                if(GUILayout.Button("Add blob shadow to selected objects")) PSXLightingTools.Shadows();
                if(GUILayout.Button("Add flicker to selected light")) PSXLightingTools.Flicker();
                if(GUILayout.Button("Enable fake lighting on selected materials")) PSXLightingTools.EnableMaterials();
                if(GUILayout.Button("Create lighting demo scene")) PSXLightingTools.Demo();
                PSXEditorUI.HelpButton("MANUAL-EN.md","Lighting guide");
            }
            if(PSXEditorUI.Section("Hub","Advanced Materials", false))
            {
                if(GUILayout.Button("Create Global Wetness")) PSXAdvancedMaterialTools.CreateGlobal();
                if(GUILayout.Button("Prepare selected Terrain")) PSXAdvancedMaterialTools.PrepareTerrain();
                if(GUILayout.Button("Create advanced materials demo scene")) PSXAdvancedMaterialTools.Demo();
                PSXEditorUI.HelpButton("MANUAL-EN.md","Advanced materials guide");
            }
            if(PSXEditorUI.Section("Hub","Living Environment", false))
            {
                if(GUILayout.Button("Create Fish School")) PSXLivingEnvironmentTools.Fish();
                if(GUILayout.Button("Create Bird Flock")) PSXLivingEnvironmentTools.Birds();
                if(GUILayout.Button("Create Insect Swarm")) PSXLivingEnvironmentTools.Insects();
                if(GUILayout.Button("Add vegetation interactor to selected objects")) PSXLivingEnvironmentTools.Interactors();
                if(GUILayout.Button("Create living environment demo scene")) PSXLivingEnvironmentTools.Demo();
                PSXEditorUI.HelpButton("MANUAL-EN.md","Living environment guide");
            }
            if(PSXEditorUI.Section("Hub","Atmosphere and Sky", false))
            {
                if(GUILayout.Button("Create Day Sky Material")) PSXSkyTools.Day();
                if(GUILayout.Button("Create Sunset Sky Material")) PSXSkyTools.Sunset();
                if(GUILayout.Button("Create Night Sky Material")) PSXSkyTools.Night();
                if(GUILayout.Button("Create Local Fog Zone")) PSXSkyTools.Local();
                if(GUILayout.Button("Create Sky Time Controller")) PSXSkyTools.TimeController();
                if(GUILayout.Button("Create atmosphere demo scene")) PSXSkyTools.Demo();
                PSXEditorUI.HelpButton("MANUAL-EN.md","Atmosphere and sky guide");
            }
            if(PSXEditorUI.Section("Hub","Dynamic Weather", false))
            {
                if(GUILayout.Button("Create or Connect Weather Manager")) PSXWeatherTools.Create();
                if(GUILayout.Button("Create Dynamic Weather Demo Scene")) PSXWeatherTools.Demo();
                PSXEditorUI.HelpButton("MANUAL-EN.md","Weather and day/night guide");
            }
            if(PSXEditorUI.Section("Hub","Retro Media", false))
            {
                if(GUILayout.Button("Create Camcorder Overlay")) PSXMediaTools.Overlay();
                if(GUILayout.Button("Add Visual Framerate to selected camera")) PSXMediaTools.Visual();
                if(GUILayout.Button("Create Application Framerate Controller")) PSXMediaTools.Global();
                if(GUILayout.Button("Add Retro Audio to selected source or listener")) PSXMediaTools.Audio();
                if(GUILayout.Button("Create Retro Media Demo Scene")) PSXMediaTools.Demo();
                PSXEditorUI.HelpButton("MANUAL-EN.md","Retro media guide");
            }
            if(PSXEditorUI.Section("Hub","Documentation and diagnostics", false))
            {
                if(GUILayout.Button("Run editor validation")) PSXQualityTools.Validate();
                if(GUILayout.Button("Create demo scene")) PSXQualityTools.CreateDemo();
                if(GUILayout.Button("Reimport PSX shaders")) PSXQualityTools.ReimportShaders();
                PSXEditorUI.HelpButton("LICENSE.txt", "Asset license (EN)");
                PSXEditorUI.HelpButton("LICENSE-PT-BR.txt", "Asset license (PT-BR)");
                PSXEditorUI.HelpButton("THIRD-PARTY-NOTICES.txt", "Third-party notices (EN)");
                PSXEditorUI.HelpButton("THIRD-PARTY-NOTICES-PT-BR.txt", "Avisos de terceiros (PT-BR)");
                PSXEditorUI.HelpButton("MANUAL-EN.md", "Complete guide (EN)");
                PSXEditorUI.HelpButton("MANUAL-PT-BR.md", "Manual completo (PT-BR)");
                PSXEditorUI.HelpButton("CHANGELOG.md","Changelog");
            }
            EditorGUILayout.EndScrollView();
        }
    }
}
