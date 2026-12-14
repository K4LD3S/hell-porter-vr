using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;
namespace EB.PSXFramework.Editor
{
    public abstract class PSXVolumeInspectorBase : VolumeComponentEditor
    {
        protected void Field(string name, string label, string tip)
        {
            var prop = serializedObject.FindProperty(name);
            if (prop != null) PropertyField(Unpack(prop), new GUIContent(label, tip));
        }
        protected void Intro(string title, string description) => PSXEditorUI.Intro(title, description);
    }
    [CustomEditor(typeof(PSXFogVolume))]
    public sealed class PSXFogInspector : PSXVolumeInspectorBase
    {
        public override void OnInspectorGUI()
        {
            Intro("Distance Fog", "Atmosphere based on visible surface depth. Local zones work independently; Horizon Match preserves full fog at the far edge.");
            base.OnInspectorGUI();
            PSXEditorUI.HelpButton("MANUAL-EN.md", "Advanced atmosphere help");
            PSXEditorUI.HelpButton("MANUAL-EN.md", "Basic fog and depth help");
        }
    }
    [CustomEditor(typeof(PSXBloomVolume))]
    public sealed class PSXBloomInspector : PSXVolumeInspectorBase
    {
        public override void OnInspectorGUI()
        {
            Intro("Retro Bloom", "A local stylized halo; use bright or emissive materials.");
            base.OnInspectorGUI();
            PSXEditorUI.HelpButton("MANUAL-EN.md", "Effect help");
        }
    }
    [CustomEditor(typeof(PSXVignetteVolume))]
    public sealed class PSXVignetteInspector : PSXVolumeInspectorBase
    {
        public override void OnInspectorGUI()
        {
            Intro("Vignette", "Tint the edges of the screen.");
            base.OnInspectorGUI();
            PSXEditorUI.HelpButton("MANUAL-EN.md", "Effect help");
        }
    }
    [CustomEditor(typeof(PSXRGBSplitVolume))]
    public sealed class PSXRGBSplitInspector : PSXVolumeInspectorBase
    {
        public override void OnInspectorGUI()
        {
            Intro("RGB Split", "Offset color channels for optical or signal artifacts.");
            base.OnInspectorGUI();
            PSXEditorUI.HelpButton("MANUAL-EN.md", "Effect help");
        }
    }
    [CustomEditor(typeof(PSXBleachVolume))]
    public sealed class PSXBleachInspector : PSXVolumeInspectorBase
    {
        public override void OnInspectorGUI()
        {
            Intro("Bleach Bypass", "Stylized contrast and desaturation.");
            base.OnInspectorGUI();
            PSXEditorUI.HelpButton("MANUAL-EN.md", "Effect help");
        }
    }
    [CustomEditor(typeof(PSXGrainVolume))]
    public sealed class PSXGrainInspector : PSXVolumeInspectorBase
    {
        public override void OnInspectorGUI()
        {
            Intro("Film Grain", "Fine procedural noise applied after pixelization.");
            base.OnInspectorGUI();
            PSXEditorUI.HelpButton("MANUAL-EN.md", "Effect help");
        }
    }
    [CustomEditor(typeof(PSXCRTVolume))]
    public sealed class PSXCRTInspector : PSXVolumeInspectorBase
    {
        public override void OnInspectorGUI()
        {
            Intro("CRT Display", "Simulate the display, independently of PSX and VHS.");
            base.OnInspectorGUI();
            PSXEditorUI.HelpButton("MANUAL-EN.md", "Effect help");
        }
    }
    [CustomEditor(typeof(PSXVHSVolume))]
    public sealed class PSXVHSInspector : PSXVolumeInspectorBase
    {
        public override void OnInspectorGUI()
        {
            Intro("VHS Signal", "Simulate tape and signal degradation independently of CRT.");
            base.OnInspectorGUI();
            PSXEditorUI.HelpButton("MANUAL-EN.md", "Effect help");
        }
    }
    [CustomEditor(typeof(PSXScreenEffectsVolume))]
    public sealed class PSXScreenEffectsInspector : PSXVolumeInspectorBase
    {
        public override void OnInspectorGUI()
        {
            Intro("Screen Effects", "Mosaic, animated wobble and a visual-only damage overlay. These effects do not implement health or gameplay logic.");
            base.OnInspectorGUI();
            PSXEditorUI.HelpButton("MANUAL-EN.md", "Screen effects and runtime control");
        }
    }

}
