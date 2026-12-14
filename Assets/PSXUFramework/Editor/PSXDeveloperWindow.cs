using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace EB.PSXFramework.Editor
{
    public sealed class PSXDeveloperWindow : EditorWindow
    {
        const string Menu = "Tools/PSX Ultimate Framework/Developer Toolkit";
        int tab;
        Vector2 scroll;
        Object presetTarget;
        TextAsset presetAsset;
        bool useSnap = true, useAffine = true, usePoint = true;
        float snap = 1, affine = 1;
        bool point = true;
        VolumeProfile qualitySource;
        int quality;
        string report = "Run a scan to inspect the loaded scenes and active URP asset.";
        string status;
        [MenuItem(Menu, false, 1)]
        internal static void Open()
        {
            var window = GetWindow<PSXDeveloperWindow>("PSX Developer Toolkit");
            window.minSize = new Vector2(350, 380);
        }
        void OnSelectionChange() => Repaint();
        void OnGUI()
        {
            PSXEditorUI.Brand("Developer Toolkit");
            int next = GUILayout.Toolbar(tab, new[] { "Presets", "Materials", "Quality", "Diagnostics" });
            if (next != tab) { tab = next; scroll = Vector2.zero; status = null; }
            scroll = EditorGUILayout.BeginScrollView(scroll);
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            {
                if (tab == 0) Presets();
                else if (tab == 1) Materials();
                else if (tab == 2) Quality();
                else Diagnostics();
            }
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                EditorGUILayout.HelpBox("Stop Play Mode to use the editor tools.", MessageType.Info);
            if (!string.IsNullOrEmpty(status)) EditorGUILayout.HelpBox(status, MessageType.Info);
            EditorGUILayout.Space(8);
            PSXEditorUI.HelpButton("MANUAL-EN.md", "Open Developer Toolkit guide");
            EditorGUILayout.EndScrollView();
        }
        void Run(Action action)
        {
            try { action(); }
            catch (Exception ex)
            {
                status = "Operation failed: " + ex.Message;
                Debug.LogWarning("PSX Developer Toolkit: " + ex);
            }
        }
        void Presets()
        {
            EditorGUILayout.HelpBox("Save reusable settings for PSX components, PSX materials and Volume Profiles. JSON excludes object references, textures, arrays and private state. Existing scene bindings stay in place.", MessageType.Info);
            presetTarget = EditorGUILayout.ObjectField("Settings target", presetTarget, typeof(Object), true);
            if (Selection.activeObject != null && PSXDeveloperPresets.Supported(Selection.activeObject))
                if (GUILayout.Button("Use selected asset / component")) presetTarget = Selection.activeObject;
            if (Selection.activeGameObject != null)
            {
                foreach (var c in Selection.activeGameObject.GetComponents<MonoBehaviour>())
                    if (PSXDeveloperPresets.IsComponent(c) && GUILayout.Button("Use " + c.GetType().Name)) presetTarget = c;
                var volume = Selection.activeGameObject.GetComponent<Volume>();
                if (volume != null && volume.sharedProfile != null && GUILayout.Button("Use selected Volume's shared profile"))
                    presetTarget = volume.sharedProfile;
            }
            bool valid = PSXDeveloperPresets.Supported(presetTarget);
            if (presetTarget != null && !valid) EditorGUILayout.HelpBox("Unsupported target. Select a PSX material, component or Volume Profile.", MessageType.Warning);
            using (new EditorGUI.DisabledScope(!valid))
            {
                if (GUILayout.Button("Save custom preset in project")) Run(() => SavePreset(true));
                if (GUILayout.Button("Export settings JSON")) Run(() => SavePreset(false));
                if (presetTarget is VolumeProfile || presetTarget is Material)
                    if (GUILayout.Button("Duplicate full asset (including references)")) Run(() => Duplicate(presetTarget));
            }
            EditorGUILayout.Space(10);
            presetAsset = (TextAsset)EditorGUILayout.ObjectField("Saved JSON preset", presetAsset, typeof(TextAsset), false);
            using (new EditorGUI.DisabledScope(!valid))
            {
                if (presetAsset != null && GUILayout.Button("Apply saved preset"))
                    Run(() => ApplyPreset(PSXDeveloperPresets.Parse(presetAsset.text)));
                if (GUILayout.Button("Import and apply JSON")) Run(() =>
                {
                    string path = EditorUtility.OpenFilePanel("Open PSX settings", "", "json");
                    if (!string.IsNullOrEmpty(path)) ApplyPreset(PSXDeveloperPresets.ReadFile(path));
                });
            }
            if (presetAsset != null && GUILayout.Button("Create new material / profile from saved JSON"))
                Run(() => CreateFromPreset(PSXDeveloperPresets.Parse(presetAsset.text)));
            if (GUILayout.Button("Create new material / profile from external JSON")) Run(() =>
            {
                string path = EditorUtility.OpenFilePanel("Open PSX settings", "", "json");
                if (!string.IsNullOrEmpty(path)) CreateFromPreset(PSXDeveloperPresets.ReadFile(path));
            });
            EditorGUILayout.LabelField("Tip: create a project preset for each look; select another compatible target to apply it. Volume presets update matching existing effects only.", EditorStyles.wordWrappedMiniLabel);
        }
        void SavePreset(bool project)
        {
            string path = project ? EditorUtility.SaveFilePanelInProject("Save settings preset", "PSX Settings", "json", "Save a reusable JSON asset.") :
                EditorUtility.SaveFilePanel("Export PSX settings", "", "PSX Settings", "json");
            if (string.IsNullOrEmpty(path)) return;
            if (project) path = AssetDatabase.GenerateUniqueAssetPath(path);
            PSXDeveloperPresets.Write(presetTarget, path);
            if (project)
            {
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                presetAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
            }
            status = "Saved " + Path.GetFileName(path);
        }
        void ApplyPreset(PSXDeveloperPresets.Document document)
        {
            if (!PSXDeveloperPresets.Compatible(presetTarget, document)) throw new InvalidOperationException("Incompatible target. The shader/component type must match.");
            if (EditorUtility.IsPersistent(presetTarget) && !AssetDatabase.IsOpenForEdit(presetTarget)) throw new InvalidOperationException("Target asset is read-only.");
            if (!EditorUtility.DisplayDialog("Apply PSX settings", "Apply '" + document.title + "' to '" + presetTarget.name + "'? Shared assets may affect other objects. Undo is supported. References are not copied.", "Apply", "Cancel")) return;
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Apply PSX settings");
            try { status = PSXDeveloperPresets.Apply(presetTarget, document) + " matching settings applied."; }
            finally { Undo.CollapseUndoOperations(group); }
        }
        void CreateFromPreset(PSXDeveloperPresets.Document document)
        {
            if (document.kind == "Component") throw new InvalidOperationException("Select an existing component to apply this preset.");
            string ext = document.kind == "Material" ? "mat" : "asset";
            string path = EditorUtility.SaveFilePanelInProject("Create from settings", "PSX Preset Copy", ext, "Create a separate asset. Texture references are not stored in JSON.");
            if (string.IsNullOrEmpty(path)) return;
            path = AssetDatabase.GenerateUniqueAssetPath(path);
            presetTarget = PSXDeveloperPresets.CreateAssetFrom(document, path);
            AssetDatabase.SaveAssets();
            Selection.activeObject = presetTarget;
            status = "Created " + path;
        }
        void Duplicate(Object source)
        {
            string ext = source is Material ? "mat" : "asset";
            string path = EditorUtility.SaveFilePanelInProject("Duplicate PSX asset", "PSX Copy", ext, "Create a separate asset.");
            if (string.IsNullOrEmpty(path)) return;
            path = AssetDatabase.GenerateUniqueAssetPath(path);
            if (source is VolumeProfile profile) CloneProfile(profile, path);
            else AssetDatabase.CreateAsset(new Material((Material)source), path);
            AssetDatabase.SaveAssets();
            Selection.activeObject = AssetDatabase.LoadMainAssetAtPath(path);
            status = "Created " + path;
        }
        static Material[] SelectedMaterials() => Selection.objects.OfType<Material>().Where(m =>
            m != null && EditorUtility.IsPersistent(m) && AssetDatabase.GetAssetPath(m).StartsWith("Assets/", StringComparison.Ordinal)).Distinct().ToArray();
        static bool Convertible(Material m)
        {
            if (m == null || m.shader == null || m.renderQueue >= (int)RenderQueue.Transparent) return false;
            if (m.HasProperty("_Surface") && m.GetFloat("_Surface") > .5f) return false;
            string name = m.shader.name;
            return name == "Universal Render Pipeline/Lit" || name == "Universal Render Pipeline/Simple Lit" || name == "Universal Render Pipeline/Unlit";
        }
        void Materials()
        {
            Material[] all = SelectedMaterials();
            Material[] convertible = all.Where(Convertible).ToArray();
            Material[] psx = all.Where(PSXDeveloperPresets.IsPSXMaterial).ToArray();
            EditorGUILayout.HelpBox("Select material assets in the Project window (Ctrl/Shift for multiple). Convert creates separate PSX copies; nothing is automatically assigned to renderers.", MessageType.Info);
            EditorGUILayout.LabelField("Selected materials", all.Length.ToString());
            EditorGUILayout.LabelField("Compatible opaque URP materials", convertible.Length.ToString());
            EditorGUILayout.LabelField("PSX materials", psx.Length.ToString());
            using (new EditorGUI.DisabledScope(convertible.Length == 0))
                if (GUILayout.Button("Convert to PSX Surface copies")) Run(() => ConvertCopies(convertible));
            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("Batch retro geometry", EditorStyles.boldLabel);
            useSnap = EditorGUILayout.ToggleLeft("Change Vertex Snapping", useSnap);
            if (useSnap) snap = EditorGUILayout.Slider("Vertex Snapping", snap, 0, 1);
            useAffine = EditorGUILayout.ToggleLeft("Change Affine Distortion", useAffine);
            if (useAffine) affine = EditorGUILayout.Slider("Affine Distortion", affine, 0, 1);
            usePoint = EditorGUILayout.ToggleLeft("Change Point Sampling", usePoint);
            if (usePoint) point = EditorGUILayout.Toggle("Point Sampling", point);
            using (new EditorGUI.DisabledScope(psx.Length == 0 || !(useSnap || useAffine || usePoint)))
                if (GUILayout.Button("Apply to selected PSX materials (Undo)")) Run(() => Batch(psx));
            EditorGUILayout.LabelField("Only existing shader properties are changed. Read-only assets are skipped. This affects all renderers using the selected shared materials.", EditorStyles.wordWrappedMiniLabel);
        }
        void ConvertCopies(Material[] list)
        {
            var shader = Shader.Find("PSX Framework/Surface");
            if (shader == null || !shader.isSupported) throw new InvalidOperationException("PSX Surface shader unavailable.");
            if (!EditorUtility.DisplayDialog("Create PSX copies", "Create " + list.Length + " new materials beside the originals? Base texture, tint, tiling, cutout and culling are mapped. PBR maps, emission and custom features are not converted. Originals stay unchanged.", "Create copies", "Cancel")) return;
            var created = new List<Object>();
            foreach (var src in list)
            {
                string dir = Path.GetDirectoryName(AssetDatabase.GetAssetPath(src)).Replace('\\', '/');
                var dest = new Material(shader);
                dest.name = src.name + " PSX";
                if (src.HasProperty("_BaseMap"))
                {
                    dest.SetTexture("_BaseMap", src.GetTexture("_BaseMap"));
                    dest.SetTextureScale("_BaseMap", src.GetTextureScale("_BaseMap"));
                    dest.SetTextureOffset("_BaseMap", src.GetTextureOffset("_BaseMap"));
                }
                if (src.HasProperty("_BaseColor")) dest.SetColor("_BaseColor", src.GetColor("_BaseColor"));
                if (src.HasProperty("_AlphaClip")) dest.SetFloat("_Clip", src.GetFloat("_AlphaClip"));
                if (src.HasProperty("_Cutoff")) dest.SetFloat("_Cutoff", src.GetFloat("_Cutoff"));
                if (src.HasProperty("_Cull")) dest.SetFloat("_Cull", src.GetFloat("_Cull"));
                if (src.shader.name.EndsWith("/Unlit", StringComparison.Ordinal)) dest.SetFloat("_Lighting", 0);
                string path = AssetDatabase.GenerateUniqueAssetPath(dir + "/" + Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(src)) + " PSX.mat");
                AssetDatabase.CreateAsset(dest, path);
                created.Add(dest);
            }
            AssetDatabase.SaveAssets();
            Selection.objects = created.ToArray();
            status = "Created " + created.Count + " PSX copies. Assign manually to preview them.";
        }
        void Batch(Material[] materials)
        {
            var eligible = materials.Where(m => AssetDatabase.IsOpenForEdit(m) && ((useSnap && m.HasProperty("_Snap")) ||
                (useAffine && m.HasProperty("_Affine")) || (usePoint && m.HasProperty("_Point")))).ToArray();
            if (eligible.Length == 0) { status = "No writable compatible materials."; return; }
            if (!EditorUtility.DisplayDialog("Batch PSX settings", "Modify " + eligible.Length + " shared materials? Undo is available.", "Apply", "Cancel")) return;
            Undo.RecordObjects(eligible, "Batch PSX material settings");
            foreach (var m in eligible)
            {
                if (useSnap && m.HasProperty("_Snap")) m.SetFloat("_Snap", snap);
                if (useAffine && m.HasProperty("_Affine")) m.SetFloat("_Affine", affine);
                if (usePoint && m.HasProperty("_Point")) m.SetFloat("_Point", point ? 1 : 0);
                EditorUtility.SetDirty(m);
            }
            status = "Updated " + eligible.Length + " materials; skipped " + (materials.Length - eligible.Length) + ".";
        }
        void Quality()
        {
            EditorGUILayout.HelpBox("Create a separate quality variant of an existing Volume Profile. No global Unity QualitySettings, renderer data, render scale or camera settings are changed.", MessageType.Info);
            qualitySource = (VolumeProfile)EditorGUILayout.ObjectField("Source profile", qualitySource, typeof(VolumeProfile), false);
            if (Selection.activeObject is VolumeProfile selected && GUILayout.Button("Use selected profile")) qualitySource = selected;
            quality = EditorGUILayout.Popup("Quality variant", quality, new[] { "Full", "Economy", "Minimal" });
            EditorGUILayout.LabelField(quality == 0 ? "Bloom Full (17 samples); other settings preserved." : quality == 1 ?
                "Bloom Economy (9 samples); other settings preserved." : "Bloom disabled; other settings preserved.", EditorStyles.wordWrappedLabel);
            using (new EditorGUI.DisabledScope(qualitySource == null))
                if (GUILayout.Button("Create quality profile copy")) Run(CreateQuality);
            EditorGUILayout.LabelField("Assign the generated profile manually to a Volume. This is a conservative Bloom-only quality variant, not a benchmark or a complete platform quality policy.", EditorStyles.wordWrappedMiniLabel);
        }
        static VolumeProfile CloneProfile(VolumeProfile source, string path)
        {
            var copy = CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(copy, path);
            foreach (var c in source.components)
            {
                if (c == null) continue;
                var clone = Instantiate(c);
                clone.name = c.name;
                clone.hideFlags = HideFlags.HideInHierarchy | HideFlags.HideInInspector;
                AssetDatabase.AddObjectToAsset(clone, copy);
                copy.components.Add(clone);
                EditorUtility.SetDirty(clone);
            }
            EditorUtility.SetDirty(copy);
            return copy;
        }
        void CreateQuality()
        {
            string path = EditorUtility.SaveFilePanelInProject("Create quality variant", "PSX Quality", "asset", "A new independent Volume Profile.");
            if (string.IsNullOrEmpty(path)) return;
            path = AssetDatabase.GenerateUniqueAssetPath(path);
            var copy = CloneProfile(qualitySource, path);
            if (copy.TryGet<PSXBloomVolume>(out var bloom))
            {
                bloom.quality.Override(quality == 0 ? PSXBloomQuality.Full : PSXBloomQuality.Economy);
                if (quality == 2) bloom.active = false;
                EditorUtility.SetDirty(bloom);
            }
            else status = "No PSX Bloom in the source; copied without quality changes.";
            AssetDatabase.SaveAssets();
            Selection.activeObject = copy;
            if (copy.TryGet<PSXBloomVolume>(out _)) status = "Created independent quality profile. Assign it to a Volume manually.";
        }
        void Diagnostics()
        {
            EditorGUILayout.HelpBox("Read-only scan. No settings are changed. Warnings are review items, not proof of a defect.", MessageType.Info);
            if (GUILayout.Button("Scan loaded scenes and active pipeline")) Run(() => report = PSXDeveloperDiagnostics.Scan());
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Copy report")) EditorGUIUtility.systemCopyBuffer = report;
            if (GUILayout.Button("Save report")) Run(() =>
            {
                string path = EditorUtility.SaveFilePanel("Save diagnostic report", "", "PSX Diagnostics", "txt");
                if (!string.IsNullOrEmpty(path)) File.WriteAllText(path, report);
            });
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.TextArea(report, GUILayout.MinHeight(150));
            if (GUILayout.Button("Run shader / inspector validation")) PSXQualityTools.Validate();
            if (GUILayout.Button("Run preset smoke test")) Run(() =>
            {
                status = PSXDeveloperSelfTest.Run();
                Debug.Log(status);
            });
        }
    }
}
