using UnityEditor;
using UnityEngine;
namespace EB.PSXFramework.Editor
{
    [CustomEditor(typeof(PSXFakeLight)), CanEditMultipleObjects]
    public sealed class PSXFakeLightInspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            PSXEditorUI.Intro("PSX Fake Light", "Point or spot lighting for opt-in PSX Surface and Vegetation materials. No Unity Light required.");
            DrawDefaultInspector();
            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("Global budget",PSXFakeLight.PublishedCount+" / "+PSXFakeLight.MaxLights+" active slots");
            EditorGUILayout.HelpBox("Set Fake Light Influence > 0 on the receiver material. Vertex Lit evaluates only mesh vertices; Pixel Lit is best for large surfaces. No occlusion or real shadows.",MessageType.Info);
            PSXEditorUI.HelpButton("MANUAL-EN.md","Lighting guide");
        }
    }
    [CustomEditor(typeof(PSXLightProjection)), CanEditMultipleObjects]
    public sealed class PSXLightProjectionInspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            PSXEditorUI.Intro("PSX Light / Shadow Projection", "Collider-aligned flat visual effect. Receiver Layers determine where it can land.");
            DrawDefaultInspector();
            if(!serializedObject.isEditingMultipleObjects)
            {
                var p=(PSXLightProjection)target;
                if(p.projectionRenderer==null) EditorGUILayout.HelpBox("Assign a separate child MeshRenderer using a PSX Ground Light or Blob Shadow material.",MessageType.Warning);
                else EditorGUILayout.LabelField("Projection status",p.projectionRenderer.enabled?"Visible / receiver found":"Hidden / no valid receiver");
            }
            PSXEditorUI.HelpButton("MANUAL-EN.md","Lighting guide");
        }
    }
    [CustomEditor(typeof(PSXLightFlicker)), CanEditMultipleObjects]
    public sealed class PSXLightFlickerInspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            PSXEditorUI.Intro("PSX Light Flicker", "Play Mode animation for a real Unity Light, PSX Fake Light and/or PSX lighting effect renderers.");
            DrawDefaultInspector();
            EditorGUILayout.HelpBox("For fake illumination, assign this component in PSX Fake Light > Flicker. Effect Renderers use the same animation multiplier without modifying their shared materials.",MessageType.Info);
            PSXEditorUI.HelpButton("MANUAL-EN.md","Lighting guide");
        }
    }
}
