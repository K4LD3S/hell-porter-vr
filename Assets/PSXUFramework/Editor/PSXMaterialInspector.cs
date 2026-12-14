using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
namespace EB.PSXFramework.Editor
{
    public sealed class PSXMaterialInspector : ShaderGUI
    {
        readonly Dictionary<string, MaterialProperty> props = new Dictionary<string, MaterialProperty>();
        static readonly Dictionary<string, string> Tips = new Dictionary<string, string>
        {
            {
                "_EnvironmentLightInfluence", "Response to Sky Time and Weather. Zero preserves this material from environmental tint and flash; real lights may still affect lit modes."
            },
            {
                "_RainInfluence", "Response to rain emitters. Set to zero to protect this water from global rain."
            },
            {
                "_RainLocal", "Manual rain amount for testing or independent local effects."
            },
            {
                "_RainStrength", "Visible ring intensity. Zero disables rain rings."
            },
            {
                "_RainColor", "Color and opacity of rain rings, independent of foam."
            },
            {
                "_RainSpacing", "Approximate impact cell spacing in world units; lower means more rings."
            },
            {
                "_RainSpeed", "Cycles per second for expanding rings."
            },
            {
                "_RainWidth", "Width of ring in world units."
            },
            {
                "_InteractionInfluence", "Response to Vegetation Interactor components. Requires subdivided meshes."
            },
            {
                "_RainVegetation", "Rain-driven darkening, highlights and flutter."
            },
            {
                "_VegetationWetness", "Manual local wetness."
            },
            {
                "_VegetationWetDarken", "Albedo darkening when wet."
            },
            {
                "_VegetationWetGloss", "Stylized wet highlight in lit modes."
            },
            {
                "_RainBend", "Small additional vertex displacement during rain."
            },
            {
                "_Layer1Amount", "Strength of first overlay; red channel of the shared mask."
            },
            {
                "_Layer2Amount", "Strength of second overlay; green channel of the shared mask."
            },
            {
                "_LayerMask", "R controls overlay 1; G controls overlay 2. White enables both. Use linear data for masks."
            },
            {
                "_LayerUVMode", "Mesh UV or planar world projection. Choose the plane that fits the surface."
            },
            {
                "_LayerUseAlpha", "Multiply each overlay strength by its texture alpha."
            },
            {
                "_Wetness", "Local wetness. Zero disables local wetness."
            },
            {
                "_GlobalWetInfluence", "Opt in to PSX Global Wetness. Zero ignores the controller."
            },
            {
                "_WetMask", "Red channel controls where wetness is visible."
            },
            {
                "_WetDarken", "Darkens the albedo when wet."
            },
            {
                "_WetGloss", "Stylized main-light highlight; lit modes only."
            },
            {
                "_WetSteps", "Quantizes the highlight; zero is smooth."
            },
            {
                "_GlassDirtMap", "Red channel mask. White means uniform dirt."
            },
            {
                "_GlassFrost", "Procedural frosted opacity pattern, not background blur."
            },
            {
                "_RimStrength", "Increases opacity at grazing viewing angles."
            },
            {
                "_BlendSharpness", "Higher values sharpen transitions between painted Terrain Layers."
            },
            {
                "_TerrainPixel", "Quantizes layer UVs in world units; does not change the painted control mask."
            },
            {
                "_AbsorptionColor", "Haze color for submerged geometry."
            },
            {
                "_AbsorptionDensity", "Absorption per vertical world unit."
            },
            {
                "_Affine", "Affine UV distortion."
            },
            {
                "_FakeLightInfluence", "Opt-in response to PSX Fake Light controllers in lit modes. Vertex Lit samples only mesh vertices; use Pixel Lit for large surfaces."
            },
            {
                "_HardShadows", "Turns received main-light shadows into a binary mask. In shadowed pixels, the ambient floor is suppressed; PSX Fake Lights are added afterward and can still illuminate the area."
            },
            {
                "_HardShadowThreshold", "Attenuation threshold used to classify a pixel as lit or shadowed when Binary Black Shadows is enabled."
            },
            {
                "_Ambient", "Minimum light in lit modes."
            },
            {
                "_BaseColor", "Color tint; alpha controls base transparency on transparent water."
            },
            {
                "_BaseMap", "Optional texture; alpha can also be used for clipping."
            },
            {
                "_Clip", "Discard fragments below the alpha cutoff."
            },
            {
                "_ContactBreakup", "Irregularity of the contact mask."
            },
            {
                "_ContactSoftness", "Edge softness."
            },
            {
                "_ContactStrength", "Screen-space intersection foam."
            },
            {
                "_ContactWidth", "Thickness measured along the view ray; not vertical depth."
            },
            {
                "_Cull", "Which faces are culled."
            },
            {
                "_Cutoff", "Alpha clipping threshold."
            },
            {
                "_DeepColor", "Color in deep regions."
            },
            {
                "_DepthColorStrength", "Blend with deep water color."
            },
            {
                "_DepthOpacity", "Multiplier of depth absorption rate."
            },
            {
                "_DepthRange", "Vertical world units for the shallow-to-deep color transition."
            },
            {
                "_Flow", "Texture UV flow XY."
            },
            {
                "_FoamColor", "Color shared by crest and contact foam."
            },
            {
                "_FoamMap", "Optional red-channel mask."
            },
            {
                "_FoamScale", "Foam texture frequency."
            },
            {
                "_FoamSpeed", "Foam drift speed."
            },
            {
                "_FoamStrength", "Crest foam amount."
            },
            {
                "_FoamThreshold", "Threshold for crest foam."
            },
            {
                "_GlobalWindInfluence", "Response to PSX Global Wind. Independent of local Wind Strength."
            },
            {
                "_Grid", "Virtual vertical resolution for vertex snapping."
            },
            {
                "_GustSpeed", "Gust animation speed."
            },
            {
                "_GustStrength", "Gust modulation."
            },
            {
                "_Lighting", "Unlit, vertex, pixel or flat lighting."
            },
            {
                "_EnableReflections", "Enable the planar reflection camera on the water object."
            },
            {
                "_ReflectionStrength", "Blend strength of the reflected scene."
            },
            {
                "_ReflectionDistortion", "Screen-space distortion of the reflection."
            },
            {
                "_ReflectionFresnel", "Controls how strongly reflections appear at grazing angles."
            },
            {
                "_Opacity", "Zero hides the entire transparent water in Normal mode."
            },
            {
                "_PatternPixelSize", "World pixel size, zero is smooth."
            },
            {
                "_PatternScale", "World pattern frequency."
            },
            {
                "_PatternSpeed", "Ripple animation speed."
            },
            {
                "_PatternStrength", "Built-in procedural ripples."
            },
            {
                "_Point", "Nearest-neighbor texture sampling."
            },
            {
                "_Snap", "Vertex snapping strength."
            },
            {
                "_TextureMode", "Multiply or color blend."
            },
            {
                "_TextureStrength", "Blend of external texture."
            },
            {
                "_WaterDebug", "Normal, Depth, Contact, Capture or Absorption. Return to Normal after diagnosis."
            },
            {
                "_WaveFrequency", "Wave spatial frequency."
            },
            {
                "_WaveHeight", "Height of geometric waves; use a subdivided mesh."
            },
            {
                "_WaveSpeed", "Wave animation speed."
            },
            {
                "_WindBase", "Root height in local space."
            },
            {
                "_WindDirection", "Vector X and Y correspond to world X and Z."
            },
            {
                "_WindFrequency", "Spatial wind frequency."
            },
            {
                "_WindHeight", "Height of the flexible region."
            },
            {
                "_WindSpeed", "Wind animation speed."
            },
            {
                "_WindStrength", "Wind displacement strength."
            },
        };
        bool On(string key) => !props.TryGetValue(key, out var p) || p.hasMixedValue || Mathf.Abs(p.floatValue) > .00001f;
        bool Relevant(string name)
        {
            switch(name)
            {
                case "_Ambient": case "_FakeLightInfluence": return On("_Lighting");
                case "_HardShadowThreshold": return On("_HardShadows");
                case "_ReflectionStrength": case "_ReflectionDistortion": case "_ReflectionFresnel": return On("_EnableReflections");
                case "_Grid": return On("_Snap");
                case "_Cutoff": return On("_Clip");
                case "_WindDirection": return On("_WindStrength");
                case "_WindSpeed": return On("_WindStrength");
                case "_WindFrequency": return On("_WindStrength") || On("_GlobalWindInfluence");
                case "_WindBase": return On("_WindStrength") || On("_GlobalWindInfluence") || On("_InteractionInfluence") || On("_RainVegetation");
                case "_WindHeight": return On("_WindStrength") || On("_GlobalWindInfluence") || On("_InteractionInfluence") || On("_RainVegetation");
                case "_GustSpeed": return On("_GustStrength");
                case "_DeepColor": return On("_DepthColorStrength");
                case "_DepthRange": return On("_DepthColorStrength");
                case "_PatternScale": return On("_PatternStrength");
                case "_PatternSpeed": return On("_PatternStrength");
                case "_PatternPixelSize": return On("_PatternStrength");
                case "_TextureMode": return On("_TextureStrength");
                case "_Flow": return On("_TextureStrength") || On("_Clip");
                case "_WaveSpeed": return On("_WaveHeight") || On("_FoamStrength");
                case "_WaveFrequency": return On("_WaveHeight") || On("_FoamStrength");
                case "_RainColor": case "_RainSpacing": case "_RainSpeed": case "_RainWidth": return On("_RainStrength");
                case "_FoamThreshold": return On("_FoamStrength");
                case "_ContactWidth": return On("_ContactStrength");
                case "_ContactSoftness": return On("_ContactStrength");
                case "_ContactBreakup": return On("_ContactStrength");
                case "_AbsorptionDensity": return On("_DepthOpacity");
                case "_AbsorptionColor": return On("_DepthOpacity") && On("_AbsorptionDensity");
                default: return true;
            }
        }
        public override void OnGUI(MaterialEditor editor, MaterialProperty[] properties)
        {
            props.Clear();
            foreach(var p in properties) props[p.name] = p;
            var mat = editor.target as Material;
            if (mat == null || mat.shader == null)
            {
                base.OnGUI(editor, properties);
                return;
            }
            bool water = mat.shader.name.Contains("/Water/");
            string shaderName=mat.shader.name;
            string title=shaderName.Contains("/Lighting/") || shaderName.Contains("/Materials/") || shaderName.EndsWith("/Lava") ? shaderName.Substring(shaderName.LastIndexOf('/')+1) : water ? (mat.shader.name.EndsWith("/Transparent") ? "Transparent Water" : "Opaque Water") : mat.shader.name.EndsWith("/Vegetation") ? "Vegetation" : "Retro Surface";
            PSXEditorUI.Intro(title, "PSX Ultimate Framework 1.0 | Material controls. Hover labels for help.");
            const string key = "PSX.091.ShowAll";
            bool showAll = EditorGUILayout.ToggleLeft("Show inactive controls", SessionState.GetBool(key, true));
            SessionState.SetBool(key, showAll);
            // Draw ShaderLab decorators exactly once, with native drawers and Undo/mixed-value support.
            // Every section anchor is always visible; only secondary fields can be hidden.
            foreach (var p in properties)
            {
                if ((p.propertyFlags & (ShaderPropertyFlags.HideInInspector | ShaderPropertyFlags.PerRendererData)) != 0) continue;
                if (!showAll && !Relevant(p.name)) continue;
                Tips.TryGetValue(p.name, out var tip);
                if (shaderName.EndsWith("/Retro Glass") && p.name == "_Opacity") tip = "Base face opacity. Dirt, frost and edge opacity can still make glass visible.";
                if (shaderName.EndsWith("/Retro Glass") && p.name == "_BaseColor") tip = "Glass tint; alpha multiplies final opacity.";
                editor.ShaderProperty(p, new GUIContent(p.displayName, tip ?? string.Empty));
            }
            if (water && props.TryGetValue("_EnableReflections", out var reflectionToggle) &&
                !reflectionToggle.hasMixedValue && reflectionToggle.floatValue > .5f)
            {
                EditorGUILayout.HelpBox(
                    "Planar reflections also require PSX Water Reflection on the water GameObject. Select the water object and use Tools > PSX Ultimate Framework > Water > Add Planar Reflections to Selected Water, or add the component from the PSX Liquid Volume Inspector.",
                    MessageType.Info);
            }
            if (mat.HasProperty("_HardShadows") && mat.GetFloat("_HardShadows") > .5f)
            {
                string message = "Binary Black Shadows changes shadows received by this material. It does not make this object cast shadows. Check the URP Main Light shadow setting, the Directional Light Shadows setting, and the Renderer Cast/Receive Shadows options.";
                if (mat.HasProperty("_Lighting") && mat.GetFloat("_Lighting") < .5f)
                    message += " This material is currently Unlit, so lighting and shadows are bypassed.";
                EditorGUILayout.HelpBox(message, mat.HasProperty("_Lighting") && mat.GetFloat("_Lighting") < .5f
                    ? MessageType.Warning
                    : MessageType.Info);
            }
            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("Material Settings", EditorStyles.boldLabel);
            EditorGUILayout.Space(4);
            editor.RenderQueueField();
            if (!shaderName.EndsWith("/Materials/Terrain")) editor.EnableInstancingField();
            editor.DoubleSidedGIField();
            if (shaderName.EndsWith("/Materials/Terrain")) EditorGUILayout.HelpBox("Terrain: use up to 4 layers, Draw Instanced off, and a large Base Map Distance. Paint textures in Terrain settings.", MessageType.Info);
            EditorGUILayout.Space(8);
            if (shaderName.Contains("/Lighting/")) PSXEditorUI.HelpButton("MANUAL-EN.md", "Lighting guide");
            if (shaderName.Contains("/Materials/")) PSXEditorUI.HelpButton("MANUAL-EN.md", "Advanced materials guide");
            if (water) PSXEditorUI.HelpButton("MANUAL-EN.md", "Water troubleshooting");
            PSXEditorUI.HelpButton("MANUAL-EN.md", "Material help");
        }
    }
}
