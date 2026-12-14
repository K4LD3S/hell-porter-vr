using System;
using UnityEditor;
using UnityEngine;

namespace EB.PSXFramework.Editor
{
    internal sealed class PSXTextureDownscaleWindow : EditorWindow
    {
        static readonly int[] Sizes = { 4096, 2048, 1024, 512, 256, 128, 64, 32 };
        int selectedSizeIndex = 3;
        bool updatePlatformOverrides = true;

        [MenuItem("Tools/PSX Ultimate Framework/Texture Tools/Downscale Selected Textures", false, 80)]
        static void Open()
        {
            var window = GetWindow<PSXTextureDownscaleWindow>("PSX Texture Downscale");
            window.minSize = new Vector2(360, 250);
            window.Show();
        }

        void OnGUI()
        {
            PSXEditorUI.Brand("Texture Downscale");
            EditorGUILayout.Space(6);
            EditorGUILayout.HelpBox("Reduce imported texture resolution without modifying the original image file. You can change the setting again at any time.", MessageType.Info);
            var selected = Selection.GetFiltered<Texture>(SelectionMode.Assets);
            int count = 0;
            foreach (var texture in selected) if (!string.IsNullOrEmpty(AssetDatabase.GetAssetPath(texture))) count++;
            EditorGUILayout.LabelField("Selected textures", count.ToString());
            selectedSizeIndex = EditorGUILayout.Popup("Maximum Size", selectedSizeIndex, Array.ConvertAll(Sizes, x => x + " × " + x));
            updatePlatformOverrides = EditorGUILayout.ToggleLeft("Also lower existing platform overrides", updatePlatformOverrides);
            EditorGUILayout.Space(8);
            using (new EditorGUI.DisabledScope(count == 0 || EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode))
            {
                if (GUILayout.Button("Apply to Selected Textures", GUILayout.Height(32))) Apply(selected);
            }
            EditorGUILayout.Space(5);
            EditorGUILayout.HelpBox("Tip: select several textures in the Project window before opening this tool. Terrain layers and material references remain intact.", MessageType.None);
        }

        void Apply(Texture[] textures)
        {
            int targetSize = Sizes[Mathf.Clamp(selectedSizeIndex, 0, Sizes.Length - 1)];
            int changed = 0, skipped = 0;
            try
            {
                for (int i = 0; i < textures.Length; i++)
                {
                    var texture = textures[i];
                    string path = AssetDatabase.GetAssetPath(texture);
                    if (string.IsNullOrEmpty(path)) { skipped++; continue; }
                    if (EditorUtility.DisplayCancelableProgressBar("PSX Texture Downscale", path, (float)i / Mathf.Max(1, textures.Length))) break;
                    var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (importer == null) { skipped++; continue; }
                    bool dirty = importer.maxTextureSize > targetSize;
                    importer.maxTextureSize = Mathf.Min(importer.maxTextureSize, targetSize);
                    if (updatePlatformOverrides)
                    {
                        string[] platforms = { "Standalone", "Android", "iPhone", "WebGL", "Windows Store Apps" };
                        foreach (string platform in platforms)
                        {
                            var settings = importer.GetPlatformTextureSettings(platform);
                            if (settings.overridden && settings.maxTextureSize > targetSize)
                            {
                                settings.maxTextureSize = targetSize;
                                importer.SetPlatformTextureSettings(settings);
                                dirty = true;
                            }
                        }
                    }
                    if (dirty) { importer.SaveAndReimport(); changed++; } else skipped++;
                }
            }
            finally { EditorUtility.ClearProgressBar(); }
            Debug.Log("PSX Texture Downscale: updated " + changed + " texture(s); unchanged or skipped: " + skipped + ". Target maximum: " + targetSize + "px.");
        }
    }
}
