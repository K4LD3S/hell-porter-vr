using UnityEngine;

namespace EB.PSXFramework
{
    /// <summary>Keeps a generated root Canvas hidden if its controller is inactive or missing.</summary>
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(Canvas)), AddComponentMenu("")]
    public sealed class PSXCamcorderCanvasGuard : MonoBehaviour
    {
        [Header("Canvas ownership")]
        [Tooltip("Owner of this generated Canvas. The Canvas is hidden when its owner is inactive or missing.")]
        public PSXCamcorderOverlay owner;
        Canvas canvas;

        void OnEnable() => Sync();
        void LateUpdate() => Sync();
        void OnDisable()
        {
            if (canvas != null) canvas.enabled = false;
        }

        public void Sync()
        {
            if (canvas == null) canvas = GetComponent<Canvas>();
            if (canvas == null) return;
            bool visible = isActiveAndEnabled && owner != null && owner.isActiveAndEnabled;
            if (canvas.enabled != visible) canvas.enabled = visible;
        }
    }
}
