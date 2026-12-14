using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace EB.PSXFramework.Editor
{
    internal static class PSXMediaTools
    {
        const string Root = "Tools/PSX Ultimate Framework/Retro Media/";
        const string DotPath = "Assets/PSXUFramework/Art/PSXRecordDot.png";
        internal static Type FindType(string fullName)
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                var type = assembly.GetType(fullName, false);
                if (type != null) return type;
            }
            return null;
        }
        static void Select(GameObject g)
        {
            Selection.activeGameObject = g;
            EditorSceneManager.MarkSceneDirty(g.scene);
        }
        static T Add<T>(GameObject g) where T : Component
        {
            var c = g.GetComponent<T>();
            return c != null ? c : Undo.AddComponent<T>(g);
        }
        static Font LocalHomeVideo()
        {
            foreach (var guid in AssetDatabase.FindAssets("HomeVideo t:Font"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path).IndexOf("Regular", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    var font = AssetDatabase.LoadAssetAtPath<Font>(path);
                    if (font != null) return font;
                }
            }
            return null;
        }
        static UnityEngine.Object LocalTMP(Type fontType)
        {
            if (fontType == null) return null;
            foreach (var guid in AssetDatabase.FindAssets("HomeVideo"))
            {
                var asset = AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null && fontType.IsInstanceOfType(asset)) return asset;
            }
            return null;
        }
        static UnityEngine.Object DefaultTMP()
        {
            try
            {
                return FindType("TMPro.TMP_Settings")?.GetProperty("defaultFontAsset", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)?.GetValue(null) as UnityEngine.Object;
            }
            catch
            {
                return null;
            }
            // TMP Essential Resources may not have been imported yet.
        }
        [MenuItem(Root + "Create Camcorder Overlay", false, 20)]
        internal static void Overlay()
        {
            var selected = Selection.activeObject;
            var g = new GameObject("PSX Camcorder Overlay");
            Undo.RegisterCreatedObjectUndo(g, "Create camcorder overlay");
            var overlay = Undo.AddComponent<PSXCamcorderOverlay>(g);
            var fontType = FindType("TMPro.TMP_FontAsset");
            if (selected is Font f)
            {
                overlay.fallbackFont = f;
                overlay.textBackend = PSXCamcorderTextBackend.LegacyText;
            }
            else if (selected != null && fontType != null && fontType.IsInstanceOfType(selected)) overlay.tmpFontAsset = selected;
            RebuildCanvas(overlay);
            Select(g);
        }
        internal static void RebuildCanvas(PSXCamcorderOverlay overlay)
        {
            if (overlay == null || Application.isPlaying) return;
            var tmp = FindType("TMPro.TextMeshProUGUI");
            var tmpFont = FindType("TMPro.TMP_FontAsset");
            var legacy = FindType("UnityEngine.UI.Text");
            var raw = FindType("UnityEngine.UI.RawImage");
            var image = FindType("UnityEngine.UI.Image");
            var scalerType = FindType("UnityEngine.UI.CanvasScaler");
            if (raw == null || image == null || scalerType == null)
            {
                EditorUtility.DisplayDialog("PSX Camcorder", "Install/enable Unity UI (uGUI) in Package Manager. The Canvas is required; no IMGUI fallback is used.", "OK");
                return;
            }
            var dotTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(DotPath);
            if (dotTexture == null)
            {
                Debug.LogError("PSX Camcorder: missing record dot texture.");
                return;
            }
            Font font = overlay.fallbackFont != null ? overlay.fallbackFont : LocalHomeVideo();
            var fontAsset = overlay.tmpFontAsset != null && tmpFont != null && tmpFont.IsInstanceOfType(overlay.tmpFontAsset) ? overlay.tmpFontAsset : LocalTMP(tmpFont);
            if (fontAsset == null && overlay.topLeft != null && tmpFont != null)
            {
                // A 1.8 Canvas may already have a custom TMP font assigned.
                var oldFont = overlay.topLeft.GetType().GetProperty("font")?.GetValue(overlay.topLeft) as UnityEngine.Object;
                if (oldFont != null && tmpFont.IsInstanceOfType(oldFont)) fontAsset = oldFont;
            }
            bool wantsTMP = overlay.textBackend == PSXCamcorderTextBackend.TextMeshPro;
            bool auto = overlay.textBackend == PSXCamcorderTextBackend.Auto;
            if (wantsTMP || (auto && font == null && fontAsset == null)) fontAsset = fontAsset != null ? fontAsset : DefaultTMP();
            bool useTMP = (wantsTMP || auto) && tmp != null && fontAsset != null;
            if (wantsTMP && !useTMP)
            {
                EditorUtility.DisplayDialog("PSX Camcorder", "Assign a TMP Font Asset or import TMP Essential Resources. Existing Canvas was kept.", "OK");
                return;
            }
            if (!useTMP && legacy == null)
            {
                EditorUtility.DisplayDialog("PSX Camcorder", "Legacy UI Text is unavailable. Enable Unity UI or select TMP.", "OK");
                return;
            }
            if (!useTMP && font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (!useTMP && font == null)
            {
                Debug.LogError("PSX Camcorder: assign a Unity Font.");
                return;
            }
            // Build the new Canvas before retiring the old one. Undo covers all created scene objects.
            GameObject cv = null;
            try
            {
                // Screen Space Overlay must be a root Canvas, including when the owner is under a camera.
                cv = new GameObject("PSX Camcorder Canvas", typeof(RectTransform));
                if (cv.scene != overlay.gameObject.scene) SceneManager.MoveGameObjectToScene(cv, overlay.gameObject.scene);
                Undo.RegisterCreatedObjectUndo(cv, "Create camcorder Canvas");
                var canvas = Undo.AddComponent<Canvas>(cv);
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 1000;
                var guard = Undo.AddComponent<PSXCamcorderCanvasGuard>(cv);
                guard.owner = overlay;
                guard.Sync();
                var group = Undo.AddComponent<CanvasGroup>(cv);
                group.interactable = false;
                group.blocksRaycasts = false;
                var scaler = Undo.AddComponent(cv, scalerType);
                var scaleMode = scalerType.GetProperty("uiScaleMode");
                scaleMode.SetValue(scaler, Enum.Parse(scaleMode.PropertyType, "ScaleWithScreenSize"));
                scalerType.GetProperty("referenceResolution")?.SetValue(scaler, new Vector2(1920, 1080));
                scalerType.GetProperty("matchWidthOrHeight")?.SetValue(scaler, 1f);
                Type labelType = useTMP ? tmp : legacy;
                var selectedFont = useTMP ? fontAsset : (UnityEngine.Object)font;
                float margin = Mathf.Clamp(overlay.margin, .01f, .15f) * 1080f;
                float dotSize = Mathf.Max(8, overlay.fontSize * .42f);
                var tl = MakeLabel(cv.transform, labelType, selectedFont, useTMP, "Top Left", false, false, margin, dotSize, overlay.fontSize, overlay.textColor, "REC");
                var tr = MakeLabel(cv.transform, labelType, selectedFont, useTMP, "Top Right", true, false, margin, dotSize, overlay.fontSize, overlay.textColor, "[||||-] SP");
                var bl = MakeLabel(cv.transform, labelType, selectedFont, useTMP, "Bottom Left", false, true, margin, dotSize, overlay.fontSize, overlay.textColor, "OCT 31 1998\n23:47:08");
                var br = MakeLabel(cv.transform, labelType, selectedFont, useTMP, "Bottom Right", true, true, margin, dotSize, overlay.fontSize, overlay.textColor, "00:00:00:00");
                var dot = NewRect("REC dot", cv.transform);
                var dr = (RectTransform)dot.transform;
                dr.anchorMin = dr.anchorMax = new Vector2(0, 1);
                dr.pivot = new Vector2(0, .5f);
                dr.anchoredPosition = new Vector2(margin, -margin - overlay.fontSize * .5f);
                dr.sizeDelta = Vector2.one * dotSize;
                var dotGraphic = Undo.AddComponent(dot, raw);
                raw.GetProperty("texture")?.SetValue(dotGraphic, dotTexture);
                raw.GetProperty("color")?.SetValue(dotGraphic, overlay.recordingColor);
                raw.GetProperty("raycastTarget")?.SetValue(dotGraphic, false);
                dot.SetActive(overlay.style == PSXCamcorderStyle.Recording || (overlay.style == PSXCamcorderStyle.Custom && overlay.customStatus == "REC"));
                var guides = NewRect("Framing guides", cv.transform);
                var gr = (RectTransform)guides.transform;
                gr.anchorMin = Vector2.zero;
                gr.anchorMax = Vector2.one;
                float inset = Mathf.Max(4, margin - 12);
                gr.offsetMin = Vector2.one * inset;
                gr.offsetMax = -Vector2.one * inset;
                for (int i = 0; i < 4; i++)
                {
                    Vector2 anchor = new Vector2(i % 2, i / 2);
                    MakeGuide(guides.transform, image, anchor, new Vector2(40, 2), overlay.textColor);
                    MakeGuide(guides.transform, image, anchor, new Vector2(2, 40), overlay.textColor);
                }
                guides.SetActive(overlay.showGuides);
                Undo.RecordObject(overlay, "Bind camcorder Canvas");
                var previous = overlay.overlayCanvas != null ? overlay.overlayCanvas.transform : overlay.transform.Find("TMP Camcorder Canvas");
                if (previous != null && previous.gameObject != cv && previous.gameObject != overlay.gameObject)
                {
                    // Only destroy a Canvas with our explicit ownership marker.
                    var previousGuard = previous.GetComponent<PSXCamcorderCanvasGuard>();
                    if (previousGuard != null && previousGuard.owner == overlay) Undo.DestroyObjectImmediate(previous.gameObject);
                    else if (previous.parent == overlay.transform && previous.name == "TMP Camcorder Canvas")
                    {
                        Undo.RecordObject(previous.gameObject, "Disable old camcorder Canvas");
                        previous.gameObject.SetActive(false);
                    }
                }
                overlay.overlayCanvas = canvas;
                overlay.topLeft = tl;
                overlay.topRight = tr;
                overlay.bottomLeft = bl;
                overlay.bottomRight = br;
                overlay.recordIndicator = dotGraphic;
                overlay.guidesRoot = guides;
                if (useTMP) overlay.tmpFontAsset = fontAsset;
                else overlay.fallbackFont = font;
                EditorUtility.SetDirty(overlay);
                EditorUtility.SetDirty(guard);
                PrefabUtility.RecordPrefabInstancePropertyModifications(overlay);
                EditorSceneManager.MarkSceneDirty(overlay.gameObject.scene);
            }
            catch (Exception ex)
            {
                if (cv != null) Undo.DestroyObjectImmediate(cv);
                Debug.LogError("PSX Camcorder Canvas setup failed: " + ex);
            }
        }
        static GameObject NewRect(string name, Transform parent)
        {
            var g = new GameObject(name, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(g, "Create " + name);
            Undo.SetTransformParent(g.transform, parent, "Parent " + name);
            g.transform.localScale = Vector3.one;
            g.transform.localRotation = Quaternion.identity;
            g.transform.localPosition = Vector3.zero;
            return g;
        }
        static Component MakeLabel(Transform parent, Type type, UnityEngine.Object font, bool tmp, string name, bool right, bool bottom, float margin, float dotSize, int size, Color color, string text)
        {
            var g = NewRect(name, parent);
            var r = (RectTransform)g.transform;
            Vector2 anchor = new Vector2(right ? 1 : 0, bottom ? 0 : 1);
            r.anchorMin = r.anchorMax = r.pivot = anchor;
            r.anchoredPosition = new Vector2(right ? -margin : margin + (bottom ? 0 : dotSize + 10), bottom ? margin : -margin);
            r.sizeDelta = new Vector2(850, Mathf.Max(100, size * 3f));
            var c = Undo.AddComponent(g, type);
            type.GetProperty("font")?.SetValue(c, font);
            type.GetProperty("fontSize")?.SetValue(c, tmp ? (object)(float)size : size);
            type.GetProperty("raycastTarget")?.SetValue(c, false);
            type.GetProperty("richText")?.SetValue(c, false);
            type.GetProperty("supportRichText")?.SetValue(c, false);
            type.GetProperty("color")?.SetValue(c, color);
            var align = type.GetProperty("alignment");
            if (align != null)
            {
                string vertical = tmp ? (bottom ? "Bottom" : "Top") : (bottom ? "Lower" : "Upper");
                align.SetValue(c, Enum.Parse(align.PropertyType, vertical + (right ? "Right" : "Left")));
            }
            type.GetProperty("text")?.SetValue(c, text);
            return c;
        }
        static void MakeGuide(Transform parent, Type image, Vector2 anchor, Vector2 size, Color color)
        {
            var g = NewRect("Guide", parent);
            var rect = (RectTransform)g.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = size;
            var c = Undo.AddComponent(g, image);
            image.GetProperty("raycastTarget")?.SetValue(c, false);
            color.a *= .65f;
            image.GetProperty("color")?.SetValue(c, color);
        }
        [MenuItem(Root+"Add Visual Framerate to Selected Camera",false,21)] internal static void Visual()
        {
            var g=Selection.activeGameObject;
            if(g==null||g.GetComponent<Camera>()==null)
            {
                EditorUtility.DisplayDialog("PSX Media","Select a Base camera first.","OK");
                return;
            }
            Add<PSXVisualFramerate>(g);
            Select(g);
        }
        [MenuItem(Root+"Create Application Framerate Controller",false,22)] internal static void Global()
        {
            var g=new GameObject("PSX Application Framerate");
            Undo.RegisterCreatedObjectUndo(g,"Create FPS controller");
            Undo.AddComponent<PSXApplicationFramerate>(g);
            Select(g);
        }
        [MenuItem(Root+"Add Retro Audio to Selected Source or Listener",false,23)] internal static void Audio()
        {
            var g=Selection.activeGameObject;
            if(g==null||(g.GetComponent<AudioSource>()==null&&g.GetComponent<AudioListener>()==null))
            {
                EditorUtility.DisplayDialog("PSX Media","Select an AudioSource or the AudioListener first.","OK");
                return;
            }
            Add<PSXRetroAudio>(g);
            Select(g);
        }
        [MenuItem(Root+"Create Retro Media Demo Scene",false,40)] internal static void Demo()
        {
            var prev=SceneManager.GetActiveScene();
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                var cam=new GameObject("PSX Media Camera",typeof(Camera),typeof(AudioListener));
                cam.transform.SetPositionAndRotation(new Vector3(0,2,-7),Quaternion.Euler(10,0,0));
                cam.GetComponent<Camera>().clearFlags=CameraClearFlags.SolidColor;
                cam.GetComponent<Camera>().backgroundColor=new Color(.12f,.17f,.22f);
                cam.GetComponent<Camera>().nearClipPlane=.1f;
                // Use the existing URP feature; do not edit any pipeline asset here.
                cam.GetComponent<Camera>().GetUniversalAdditionalCameraData().renderPostProcessing=true;
                cam.AddComponent<PSXVisualFramerate>();
                var cube=GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.name="Moving Audio Test Cube";
                cube.transform.position=new Vector3(0,1,0);
                var source=cube.AddComponent<AudioSource>();
                source.playOnAwake=false;
                source.spatialBlend=0;
                cube.AddComponent<PSXMediaDemoMotion>();
                cube.AddComponent<PSXRetroAudio>();
                var ground=GameObject.CreatePrimitive(PrimitiveType.Plane);
                ground.transform.localScale=new Vector3(.6f,1,.6f);
                var light=new GameObject("Directional Light",typeof(Light));
                light.GetComponent<Light>().type=LightType.Directional;
                light.transform.rotation=Quaternion.Euler(50,-30,0);
                Overlay();
                var profile=ScriptableObject.CreateInstance<VolumeProfile>();
                var v=profile.Add<PSXVHSVolume>(true);
                v.intensity.Override(.7f);
                v.signalFlicker.Override(0);
                var vg=new GameObject("PSX VHS Volume",typeof(Volume));
                var vol=vg.GetComponent<Volume>();
                vol.isGlobal=true;
                vol.sharedProfile=profile;
                string folder="Assets/PSXFrameworkUser/MediaDemo";
                Directory.CreateDirectory(folder);
                AssetDatabase.Refresh();
                string asset=AssetDatabase.GenerateUniqueAssetPath(folder+"/Media Demo Profile.asset");
                AssetDatabase.CreateAsset(profile,asset);
                AssetDatabase.AddObjectToAsset(v,profile);
                EditorUtility.SetDirty(v);
                EditorUtility.SetDirty(profile);
                AssetDatabase.SaveAssets();
                string path=AssetDatabase.GenerateUniqueAssetPath(folder+"/PSX Media Demo.unity");
                EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene,path))throw new InvalidOperationException("Scene could not be saved");
                Debug.Log("PSX Media: open "+path+" alone, then enter Play Mode. PSX Renderer Feature required for frame hold and VHS.");
            }
            catch(Exception ex)
            {
                Debug.LogError("PSX media demo: "+ex);
            }
            finally
            {
                if(prev.IsValid()&&prev.isLoaded)SceneManager.SetActiveScene(prev);
            }
        }
    }
    [CustomEditor(typeof(PSXRetroAudio))]
    internal sealed class PSXRetroAudioEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            PSXEditorUI.Brand("Retro Audio");
            var audio = (PSXRetroAudio)target;
            var previousPreset = audio.preset;

            // Draw only serialized properties. DrawDefaultInspector also invokes
            // Unity's native AudioFilterGUI for OnAudioFilterRead components.
            serializedObject.Update();
            DrawPropertiesExcluding(serializedObject, "m_Script");
            serializedObject.ApplyModifiedProperties();

            bool presetChanged = audio.preset != previousPreset;
            bool applyRequested = GUILayout.Button("Apply selected preset");
            if (presetChanged || applyRequested)
            {
                Undo.RecordObject(audio, "Apply retro audio preset");
                audio.ApplyPreset(audio.preset);
                if (PrefabUtility.IsPartOfPrefabInstance(audio))
                    PrefabUtility.RecordPrefabInstancePropertyModifications(audio);
                EditorUtility.SetDirty(audio);
                serializedObject.Update();
            }

            if (audio.GetComponent<AudioSource>() == null && audio.GetComponent<AudioListener>() == null)
                EditorGUILayout.HelpBox("Attach to an AudioSource or AudioListener.", MessageType.Warning);
            PSXEditorUI.HelpButton("MANUAL-EN.md", "Retro media guide");
        }
    }
    [CustomEditor(typeof(PSXCamcorderOverlay))]
    internal sealed class PSXCamcorderOverlayEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            PSXEditorUI.Brand("Camcorder Overlay");
            var a = (PSXCamcorderOverlay)target;
            serializedObject.Update();
            DrawPropertiesExcluding(serializedObject, "m_Script", "tmpFontAsset", "fallbackFont");
            var backend = (PSXCamcorderTextBackend)serializedObject.FindProperty("textBackend").enumValueIndex;
            var type = PSXMediaTools.FindType("TMPro.TMP_FontAsset");
            EditorGUILayout.Space(5);
            EditorGUILayout.LabelField("Font selection", EditorStyles.boldLabel);
            if (backend != PSXCamcorderTextBackend.LegacyText)
            {
                if (type != null)
                {
                    var prop = serializedObject.FindProperty("tmpFontAsset");
                    prop.objectReferenceValue = EditorGUILayout.ObjectField(new GUIContent("TMP Font Asset", "Optional TextMesh Pro font; rebuild to apply."), prop.objectReferenceValue, type, false);
                }
                else EditorGUILayout.HelpBox("TextMesh Pro is unavailable. Choose Legacy Text or enable uGUI/TMP.", MessageType.Info);
            }
            if (backend != PSXCamcorderTextBackend.TextMeshPro) EditorGUILayout.PropertyField(serializedObject.FindProperty("fallbackFont"), new GUIContent("Legacy Font", "Select Home Video or any Unity Font."));
            serializedObject.ApplyModifiedProperties();
            EditorGUILayout.HelpBox(a.overlayCanvas == null || a.recordIndicator == null ? "Old overlay or no Canvas. Rebuild once outside Play Mode to migrate. No IMGUI fallback." : "Canvas generated in the Editor. REC dot is independent. Rebuild after changing backend or font.", MessageType.Info);
            using (new EditorGUI.DisabledScope(Application.isPlaying))
            if (GUILayout.Button("Build / Rebuild Camcorder Canvas")) PSXMediaTools.RebuildCanvas(a);
            if (Application.isPlaying && GUILayout.Button("Reset tape counter")) a.ResetTape();
            PSXEditorUI.HelpButton("MANUAL-EN.md", "Retro media guide");
        }
    }
}
