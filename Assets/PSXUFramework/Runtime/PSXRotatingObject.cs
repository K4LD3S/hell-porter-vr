using UnityEngine;

namespace EB.PSXFramework
{
    [DisallowMultipleComponent]
    [AddComponentMenu("PSX Ultimate Framework/Utilities/Rotating Object")]
    public sealed class PSXRotatingObject : MonoBehaviour
    {
        [Header("Rotation")]
        [Tooltip("Degrees per second on each local axis. Set an axis to zero to disable it.")]
        public Vector3 rotationDegreesPerSecond = new Vector3(0f, 90f, 0f);
        [Tooltip("Rotate relative to the object's parent instead of world space.")]
        public bool useLocalRotation = true;

        [Header("Floating")]
        [Tooltip("Enable a smooth up-and-down loop, useful for collectible items.")]
        public bool bob = true;
        [Tooltip("Direction of the floating motion, in local or world space according to the option below.")]
        public Vector3 bobAxis = Vector3.up;
        [Tooltip("Maximum distance from the starting position.")]
        [Min(0f)] public float bobAmplitude = 0.2f;
        [Tooltip("Complete up-and-down cycles per second.")]
        [Min(0f)] public float bobFrequency = 1f;
        [Tooltip("Use the local coordinate system for the floating direction.")]
        public bool useLocalBob = true;
        [Tooltip("Continue animating when Time.timeScale is zero.")]
        public bool useUnscaledTime;
        [Tooltip("Offset the animation phase in radians.")]
        public float phaseOffset;

        Quaternion initialLocalRotation;
        Quaternion initialWorldRotation;
        Vector3 initialLocalPosition;
        Vector3 initialWorldPosition;
        float startTime;

        void OnEnable()
        {
            initialLocalRotation = transform.localRotation;
            initialWorldRotation = transform.rotation;
            initialLocalPosition = transform.localPosition;
            initialWorldPosition = transform.position;
            startTime = useUnscaledTime ? Time.unscaledTime : Time.time;
        }

        void Update()
        {
            float now = useUnscaledTime ? Time.unscaledTime : Time.time;
            float elapsed = Mathf.Max(0f, now - startTime);
            Quaternion delta = Quaternion.Euler(rotationDegreesPerSecond * elapsed);
            if (useLocalRotation) transform.localRotation = initialLocalRotation * delta;
            else transform.rotation = initialWorldRotation * delta;

            if (bob)
            {
                float phase = elapsed * bobFrequency * Mathf.PI * 2f + phaseOffset;
                Vector3 axis = bobAxis.sqrMagnitude > 0.0001f ? bobAxis.normalized : Vector3.up;
                Vector3 offset = axis * (Mathf.Sin(phase) * bobAmplitude);
                if (useLocalBob) transform.localPosition = initialLocalPosition + offset;
                else transform.position = initialWorldPosition + offset;
            }
        }

        void OnValidate()
        {
            bobAmplitude = Mathf.Max(0f, bobAmplitude);
            bobFrequency = Mathf.Max(0f, bobFrequency);
        }
    }
}
