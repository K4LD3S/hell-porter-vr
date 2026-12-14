using UnityEditor;
using UnityEngine;
namespace EB.PSXFramework.Editor
{
    // Opt-in inspectors only for our own components. Existing specialist inspectors stay intact.
    internal abstract class PSXBrandedInspector : UnityEditor.Editor
    {
        protected abstract string Guide
        {
            get;
        }
        public override void OnInspectorGUI()
        {
            PSXEditorUI.Brand(ObjectNames.NicifyVariableName(target.GetType().Name));
            DrawDefaultInspector();
            PSXEditorUI.HelpButton(Guide, "Open module guide");
        }
    }
    [CustomEditor(typeof(PSXApplicationFramerate)), CanEditMultipleObjects]
    internal sealed class PSXApplicationFramerateBrandedInspector : PSXBrandedInspector
    {
        protected override string Guide => "MANUAL-EN.md";
    }
    [CustomEditor(typeof(PSXGlobalWetness)), CanEditMultipleObjects]
    internal sealed class PSXGlobalWetnessBrandedInspector : PSXBrandedInspector
    {
        protected override string Guide => "MANUAL-EN.md";
    }
    [CustomEditor(typeof(PSXGlobalWind)), CanEditMultipleObjects]
    internal sealed class PSXGlobalWindBrandedInspector : PSXBrandedInspector
    {
        protected override string Guide => "MANUAL-EN.md";
    }
    [CustomEditor(typeof(PSXLiquidEffects)), CanEditMultipleObjects]
    internal sealed class PSXLiquidEffectsBrandedInspector : PSXBrandedInspector
    {
        protected override string Guide => "MANUAL-EN.md";
    }
    [CustomEditor(typeof(PSXMediaDemoMotion)), CanEditMultipleObjects]
    internal sealed class PSXMediaDemoMotionBrandedInspector : PSXBrandedInspector
    {
        protected override string Guide => "MANUAL-EN.md";
    }
    [CustomEditor(typeof(PSXRetroRendererFeature)), CanEditMultipleObjects]
    internal sealed class PSXRetroRendererFeatureBrandedInspector : PSXBrandedInspector
    {
        protected override string Guide => "MANUAL-EN.md";
    }
    [CustomEditor(typeof(PSXSkyTime)), CanEditMultipleObjects]
    internal sealed class PSXSkyTimeBrandedInspector : PSXBrandedInspector
    {
        protected override string Guide => "MANUAL-EN.md";
    }
    [CustomEditor(typeof(PSXVegetationInteractor)), CanEditMultipleObjects]
    internal sealed class PSXVegetationInteractorBrandedInspector : PSXBrandedInspector
    {
        protected override string Guide => "MANUAL-EN.md";
    }
    [CustomEditor(typeof(PSXVisualFramerate)), CanEditMultipleObjects]
    internal sealed class PSXVisualFramerateBrandedInspector : PSXBrandedInspector
    {
        protected override string Guide => "MANUAL-EN.md";
    }
    [CustomEditor(typeof(PSXWeatherLightning)), CanEditMultipleObjects]
    internal sealed class PSXWeatherLightningBrandedInspector : PSXBrandedInspector
    {
        protected override string Guide => "MANUAL-EN.md";
    }
    [CustomEditor(typeof(PSXCamcorderCanvasGuard)), CanEditMultipleObjects]
    internal sealed class PSXCamcorderCanvasGuardInspector : PSXBrandedInspector
    {
        protected override string Guide => "MANUAL-EN.md";
    }
}
