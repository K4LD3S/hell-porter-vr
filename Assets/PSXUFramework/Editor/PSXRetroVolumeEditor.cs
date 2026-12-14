using UnityEditor;
using UnityEngine;
namespace EB.PSXFramework.Editor
{
    [CustomEditor(typeof(PSXRetroVolume))]
    public sealed class PSXRetroVolumeEditor : PSXVolumeInspectorBase
    {
        public override void OnInspectorGUI()
        {
            Intro("Retro Screen", "Start here for the PSX look. Overrides are blended by the Unity Volume system.");
            Field("intensity", "Global Intensity", "Master effect blend; zero disables Retro Screen.");
            {
                Field("pixelation", "Pixelation Intensity", "Blend between original and virtual pixels.");
                Field("pixelMode", "Mode", "Fixed vertical resolution or fractional pixel blocks.");
                var mode = Unpack(serializedObject.FindProperty("pixelMode"));
                if (mode.value.hasMultipleDifferentValues || mode.value.enumValueIndex == 0 || mode.overrideState.hasMultipleDifferentValues || !mode.overrideState.boolValue)
                Field("verticalPixels", "Resolution (vertical)", "Zero uses native render resolution; does not change URP Render Scale.");
                if (mode.value.hasMultipleDifferentValues || mode.value.enumValueIndex == 1 || mode.overrideState.hasMultipleDifferentValues || !mode.overrideState.boolValue)
                Field("pixelScalePrecision", "Pixel Scale (0 = off)", "Integer N uses blocks of N+1 pixels; fractions blend adjacent grids.");
            }
            {
                Field("quantization", "Color Intensity", "Zero keeps original colors and disables color dithering.");
                Field("colorBitsPrecision", "Color Bits", "Fractional values blend adjacent bit depths. Five bits approximates RGB555.");
            }
            {
                Field("dithering", "Dither Intensity", "Dither strength before quantization.");
                Field("ditherPattern", "Dither Pattern", "Ordered Bayer patterns or static noise.");
                Field("ditherScale", "Dither Scale", "Size of the pattern in virtual pixels.");
            }
            PSXEditorUI.HelpButton("MANUAL-EN.md", "Retro Screen help");
        }
    }
}
