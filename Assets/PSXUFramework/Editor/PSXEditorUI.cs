using UnityEditor;
using UnityEngine;
namespace EB.PSXFramework.Editor
{
    internal static class PSXEditorUI
    {
        internal const string Root = "Assets/PSXUFramework/";
        internal const string Docs = Root + "Documentation/";
        internal static bool Section(string owner, string label, bool initial = true)
        {
            string key = "PSX.091." + owner + "." + label;
            bool old = SessionState.GetBool(key, initial);
            EditorGUILayout.Space(9);
            bool open = EditorGUILayout.Foldout(old, label, true, EditorStyles.foldoutHeader);
            if (open != old) SessionState.SetBool(key, open);
            if (open) EditorGUILayout.Space(5);
            return open;
        }
        internal const string Version = "1.0";
        internal const string BannerPath = "Assets/PSXUFramework/Editor/PSXInspectorBanner.png";
        static Texture2D banner;
        static bool bannerChecked;
        internal static void Brand(string title)
        {
            EditorGUILayout.Space(5);
            // Load once per domain, never at runtime. Preserve the supplied artwork's aspect ratio.
            if (!bannerChecked)
            {
                banner = AssetDatabase.LoadAssetAtPath<Texture2D>(BannerPath);
                bannerChecked = true;
            }
            if (banner != null)
            {
                Rect rect = GUILayoutUtility.GetAspectRect((float)banner.width / banner.height,
                    GUILayout.ExpandWidth(true), GUILayout.MaxHeight(180));
                if (Event.current.type == EventType.Repaint)
                    GUI.DrawTexture(rect, banner, ScaleMode.ScaleToFit, false);
            }
            else
                EditorGUILayout.LabelField("PSX ULTIMATE FRAMEWORK", EditorStyles.boldLabel);
            EditorGUILayout.LabelField(title + "  |  " + Version, EditorStyles.miniLabel);
            EditorGUILayout.Space(4);
        }
        internal static void Intro(string title, string description)
        {
            Brand(title);
            EditorGUILayout.Space(5);
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
            EditorGUILayout.LabelField(description, EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.Space(9);
        }
        internal static void OpenDoc(string file)
        {
            string path = (file.StartsWith("MANUAL-") ? Docs : Root) + file;
            if (!System.IO.File.Exists(path))
            {
                EditorUtility.DisplayDialog("PSX Ultimate Framework", "Documentation not found: " + path, "OK");
                return;
            }
            var asset = AssetDatabase.LoadMainAssetAtPath(path);
            if (asset != null)
            {
                Selection.activeObject = asset;
                EditorGUIUtility.PingObject(asset);
            }
            if (file.EndsWith(".md")) EditorUtility.OpenWithDefaultApp(System.IO.Path.GetFullPath(path));
        }
        internal static void HelpButton(string file, string label)
        {
            if (GUILayout.Button(label, EditorStyles.miniButton))
            {
                if (file == "MANUAL-EN.md" && !label.Contains("(EN)") && !label.Contains("Manual EN"))
                {
                    int language = EditorUtility.DisplayDialogComplex("PSX Ultimate Framework", "Choose your manual language / Escolha o idioma do manual.", "English", "Cancel", "Português");
                    if (language == 0) OpenDoc("MANUAL-EN.md");
                    else if (language == 2) OpenDoc("MANUAL-PT-BR.md");
                }
                else OpenDoc(file);
            }
        }
    }
}
