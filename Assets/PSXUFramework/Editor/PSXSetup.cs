using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace EB.PSXFramework.Editor
{
    public sealed class PSXSetup : EditorWindow
    {
        private const string LegacyName = "PSX Screen (Alpha)";
        private const string ShaderPath = "Assets/PSXUFramework/Shaders/RetroScreen.shader";
        [MenuItem("Tools/PSX Ultimate Framework/Setup")]
        private static void Open() => GetWindow<PSXSetup>("PSX Setup");
        private List<UniversalRendererData> FindRenderers()
        {
            var result = new List<UniversalRendererData>();
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset asset)
            {
                var serialized = new SerializedObject(asset);
                var list = serialized.FindProperty("m_RendererDataList");
                if (list != null && list.isArray)
                for (int i = 0; i < list.arraySize; i++)
                if (list.GetArrayElementAtIndex(i).objectReferenceValue is UniversalRendererData data && !result.Contains(data))
                result.Add(data);
            }
            return result;
        }
        private void OnGUI()
        {
            PSXEditorUI.Brand("Renderer Setup");
            EditorGUILayout.HelpBox("Configuracao opcional. Tambem pode adicionar PSX Retro Renderer Feature diretamente ao Renderer no Inspector. Depois use o Volume normalmente.", MessageType.Info);
            var renderers = FindRenderers();
            foreach (var data in renderers)
            {
                bool installed = data.rendererFeatures.Exists(f => f is PSXRetroRendererFeature && f.isActive);
                EditorGUILayout.LabelField(data.name, installed ? "Instalado" : "Nao instalado");
            }
            using (new EditorGUI.DisabledScope(renderers.Count == 0 || EditorApplication.isPlayingOrWillChangePlaymode))
            {
                if (GUILayout.Button("Ativar efeitos PSX")) Change(renderers, true);
                if (GUILayout.Button("Desativar efeitos PSX")) Change(renderers, false);
            }
            if (GUILayout.Button("Selecionar shader Retro Screen"))
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
            if (GUILayout.Button("Abrir documentacao"))
            PSXEditorUI.OpenDoc("MANUAL-PT-BR.md");
        }
        private static void Change(List<UniversalRendererData> targets, bool enable)
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
            if (enable && (shader == null || !shader.isSupported))
            {
                if (shader != null) foreach (var message in ShaderUtil.GetShaderMessages(shader)) Debug.LogError("PSX shader: " + message.message + " (" + message.file + ":" + message.line + ")", shader);
                EditorUtility.DisplayDialog("PSX Ultimate Framework", "Shader Retro Screen indisponivel ou incompativel. Selecione a shader no Inspector e confira os erros no Console.", "OK");
                return;
            }
            var names = string.Join(", ", targets.ConvertAll(x => x.name));
            if (!EditorUtility.DisplayDialog("PSX Ultimate Framework", (enable ? "Ativar" : "Desativar") + " os efeitos nestes renderers?\n" + names + "\nA feature antiga PSX sera desativada; materiais existentes serao preservados.", "Confirmar", "Cancelar")) return;
            foreach (var data in targets)
            {
                if (!AssetDatabase.IsOpenForEdit(data))
                {
                    Debug.LogWarning("PSX: renderer somente leitura: " + data.name);
                    continue;
                }
                Undo.RegisterCompleteObjectUndo(data, "PSX Setup");
                PSXRetroRendererFeature current = null;
                foreach (var feature in data.rendererFeatures)
                {
                    if (feature is PSXRetroRendererFeature retro)
                    {
                        Undo.RecordObject(retro, "PSX Setup");
                        if (current == null)
                        {
                            current = retro;
                            retro.SetActive(enable);
                        }
                        else retro.SetActive(false);
                        EditorUtility.SetDirty(retro);
                    }
                    else if (feature is FullScreenPassRendererFeature && feature.name == LegacyName)
                    {
                        Undo.RecordObject(feature, "Disable legacy PSX pass");
                        feature.SetActive(false);
                        EditorUtility.SetDirty(feature);
                    }
                }
                if (enable)
                {
                    if (current == null)
                    {
                        current = CreateInstance<PSXRetroRendererFeature>();
                        current.name = "PSX Retro Effects";
                        current.SetShader(shader);
                        AssetDatabase.AddObjectToAsset(current, data);
                        Undo.RegisterCreatedObjectUndo(current, "Create PSX effects");
                        data.rendererFeatures.Add(current);
                    }
                    current.SetShader(shader);
                    current.SetActive(true);
                    current.Create();
                    EditorUtility.SetDirty(current);
                    // Preserve Unity's serialized feature map when adding a subasset.
                    var serialized = new SerializedObject(data);
                    var features = serialized.FindProperty("m_RendererFeatures");
                    var map = serialized.FindProperty("m_RendererFeatureMap");
                    if (features != null && map != null && features.isArray && map.isArray)
                    {
                        int oldSize = map.arraySize;
                        map.arraySize = features.arraySize;
                        for (int i = 0; i < features.arraySize; i++)
                        {
                            var entry = features.GetArrayElementAtIndex(i).objectReferenceValue;
                            if (entry != null && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(entry, out string _, out long id))
                            map.GetArrayElementAtIndex(i).longValue = id;
                            else if (i >= oldSize) map.GetArrayElementAtIndex(i).longValue = 0;
                        }
                        serialized.ApplyModifiedPropertiesWithoutUndo();
                    }
                }
                data.SetDirty();
                EditorUtility.SetDirty(data);
            }
            AssetDatabase.SaveAssets();
            Debug.Log(enable ? "PSX: configuracao concluida. Adicione Retro Screen ao Volume e ajuste Intensity." : "PSX: efeitos de tela desativados.");
        }
    }
}
