using UnityEditor;
using UnityEngine;
namespace EB.PSXFramework.Editor
{
    internal static class PSXEnvironmentTools
    {
        [MenuItem("Tools/PSX Ultimate Framework/Create Material/Retro Surface")] static void Surface()=>Create("Surface","Retro Surface");
        [MenuItem("Tools/PSX Ultimate Framework/Create Material/Vegetation")] static void Vegetation()=>Create("Environment/Vegetation","Retro Vegetation");
        [MenuItem("Tools/PSX Ultimate Framework/Create Material/Opaque Water")] static void Water()=>Create("Water/Opaque","Retro Water");
        [MenuItem("Tools/PSX Ultimate Framework/Create Material/Transparent Water")] static void Transparent()=>Create("Water/Transparent","Transparent Water");
        [MenuItem("Tools/PSX Ultimate Framework/Create Material/URP Terrain Compatible")] static void Terrain()=>Create("Universal Render Pipeline/Terrain/Lit","Retro Terrain",true);
        [MenuItem("Tools/PSX Ultimate Framework/Water/Reset Selected Material Queues")]
        static void ResetWaterQueues()
        {
            int count=0;
            foreach(var obj in Selection.objects)
            {
                if(!(obj is Material mat) || mat.shader==null) continue;
                if(mat.shader.name!="PSX Framework/Water/Opaque" && mat.shader.name!="PSX Framework/Water/Transparent") continue;
                Undo.RecordObject(mat,"Reset PSX Water Queue");
                mat.renderQueue=-1;
                EditorUtility.SetDirty(mat);
                count++;
            }
            if(count>0) AssetDatabase.SaveAssets();
            EditorUtility.DisplayDialog("PSX Ultimate Framework",count+" water material(s) reset to shader default queue.","OK");
        }
        static void Create(string shaderName,string title,bool native=false)
        {
            var shader=Shader.Find(native?shaderName:"PSX Framework/"+shaderName);
            if(shader==null || !shader.isSupported)
            {
                EditorUtility.DisplayDialog("PSX Ultimate Framework","Shader unavailable: "+shaderName,"OK");
                return;
            }
            var path=EditorUtility.SaveFilePanelInProject("Create Material",title,"mat","Choose destination");
            if(string.IsNullOrEmpty(path))return;
            var material=new Material(shader);
            AssetDatabase.CreateAsset(material,AssetDatabase.GenerateUniqueAssetPath(path));
            AssetDatabase.SaveAssets();
            Selection.activeObject=material;
            EditorGUIUtility.PingObject(material);
        }
    }
}
