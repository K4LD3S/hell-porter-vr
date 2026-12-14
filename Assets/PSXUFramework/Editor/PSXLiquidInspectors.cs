using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace EB.PSXFramework.Editor
{
    [CustomEditor(typeof(PSXLiquidVolume)), CanEditMultipleObjects]
    internal sealed class PSXLiquidVolumeInspector:UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            PSXEditorUI.Brand(ObjectNames.NicifyVariableName(target.GetType().Name));
            EditorGUILayout.Space(5);
            EditorGUILayout.LabelField("Liquid Region",EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Horizontal environmental simulation. A solid surface collider blocks entry; use a separate basin floor.",MessageType.Info);
            DrawDefaultInspector();
            foreach(var obj in targets) if(obj is PSXLiquidVolume volume && !volume.IsHorizontal)
            {
                EditorGUILayout.HelpBox("The liquid surface is tilted. Only horizontal surfaces are supported.",MessageType.Warning);
                break;
            }

            if (targets.Length == 1 && target is PSXLiquidVolume selectedVolume)
            {
                Renderer surface = selectedVolume.surfaceRenderer != null
                    ? selectedVolume.surfaceRenderer
                    : selectedVolume.GetComponent<Renderer>();
                if (surface != null)
                {
                    bool supportsReflections = false;
                    bool reflectionsEnabled = false;
                    foreach (var material in surface.sharedMaterials)
                    {
                        if (material == null || !material.HasProperty("_EnableReflections")) continue;
                        supportsReflections = true;
                        reflectionsEnabled |= material.GetFloat("_EnableReflections") > .5f;
                    }

                    if (supportsReflections)
                    {
                        var reflection = surface.GetComponent<PSXWaterReflection>();
                        if (reflection == null)
                        {
                            EditorGUILayout.Space(6);
                            EditorGUILayout.HelpBox(
                                reflectionsEnabled
                                    ? "The water material has reflections enabled, but this surface has no PSX Water Reflection component. Add it below."
                                    : "Planar reflections are optional. Add the component here, then enable reflections in the water material.",
                                reflectionsEnabled ? MessageType.Warning : MessageType.Info);
                            if (GUILayout.Button("Add PSX Water Reflection Component"))
                            {
                                Undo.AddComponent<PSXWaterReflection>(surface.gameObject);
                                EditorSceneManager.MarkSceneDirty(surface.gameObject.scene);
                            }
                        }
                        else
                        {
                            EditorGUILayout.HelpBox("PSX Water Reflection component detected on the water renderer.", MessageType.Info);
                        }
                    }
                }
            }
            EditorGUILayout.Space(8);
            PSXEditorUI.HelpButton("MANUAL-EN.md","Liquid physics guide");
        }
    }
    [CustomEditor(typeof(PSXBuoyantBody)), CanEditMultipleObjects]
    internal sealed class PSXBuoyantBodyInspector:UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            PSXEditorUI.Brand(ObjectNames.NicifyVariableName(target.GetType().Name));
            EditorGUILayout.Space(5);
            EditorGUILayout.LabelField("Environmental Buoyancy",EditorStyles.boldLabel);
            DrawDefaultInspector();
            if(!Application.isPlaying && GUILayout.Button("Fit samples to collider bounds")) foreach(var obj in targets) if(obj is PSXBuoyantBody b)
            {
                Undo.RecordObject(b,"Fit buoyancy samples");
                b.FitSamples();
                EditorUtility.SetDirty(b);
                PrefabUtility.RecordPrefabInstancePropertyModifications(b);
            }
            if(Application.isPlaying && targets.Length==1 && target is PSXBuoyantBody body)
            {
                EditorGUILayout.Space(8);
                EditorGUILayout.LabelField("Runtime status",EditorStyles.boldLabel);
                EditorGUILayout.LabelField("Liquid",body.CurrentLiquid!=null?body.CurrentLiquid.name:"None");
                EditorGUI.ProgressBar(EditorGUILayout.GetControlRect(),Mathf.Clamp01(body.SubmergedFraction),"Submerged: "+(body.SubmergedFraction*100).ToString("0.0")+"%");
            }
            EditorGUILayout.Space(8);
            PSXEditorUI.HelpButton("MANUAL-EN.md","Liquid physics guide");
        }
        public override bool RequiresConstantRepaint()=>Application.isPlaying;
    }
    [CustomEditor(typeof(PSXUnderwaterView))]
    internal sealed class PSXUnderwaterViewInspector:UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            PSXEditorUI.Brand(ObjectNames.NicifyVariableName(target.GetType().Name));
            EditorGUILayout.Space(5);
            EditorGUILayout.HelpBox("Assign a dedicated Volume, not your normal post-processing Volume. Enable Preview In Scene View to test from the editor camera. Other cameras using its layer may see the effect.",MessageType.Info);
            DrawDefaultInspector();
            if(Application.isPlaying && target is PSXUnderwaterView view)
            {
                EditorGUILayout.LabelField("Underwater",view.IsUnderwater?"Yes":"No");
                EditorGUILayout.LabelField("Depth",view.Depth.ToString("0.00")+" m");
            }
            PSXEditorUI.HelpButton("MANUAL-EN.md","Liquid physics guide");
        }
        public override bool RequiresConstantRepaint()=>Application.isPlaying;
    }

    [CustomEditor(typeof(PSXWaterReflection)), CanEditMultipleObjects]
    internal sealed class PSXWaterReflectionInspector:UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            PSXEditorUI.Brand("Water Reflection");
            EditorGUILayout.Space(5);
            EditorGUILayout.HelpBox("A secondary camera renders the reflection outside the active camera render loop. The updated image is used on the next frame. Enable Reflections in the water material; main-camera fog and post-processing remain in front of the water.",MessageType.Info);
            DrawDefaultInspector();
            EditorGUILayout.Space(8);
            PSXEditorUI.HelpButton("MANUAL-EN.md","Water reflections and performance guide");
        }
    }
}
