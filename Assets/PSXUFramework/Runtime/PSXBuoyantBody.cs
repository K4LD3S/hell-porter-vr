using UnityEngine.Scripting.APIUpdating;
using UnityEngine;

namespace EB.PSXFramework
{
    /// <summary>
    /// Applies simple buoyancy and emits surface effects while an object intersects a PSX liquid.
    /// Movement wakes are based on horizontal transform displacement, not angular point velocity,
    /// so floating and rocking objects do not continuously draw unwanted ripples.
    /// </summary>
    [DisallowMultipleComponent, RequireComponent(typeof(Rigidbody))]
    [AddComponentMenu("PSX Ultimate Framework/Liquids/Buoyant Body")]
    [MovedFrom("PSXFramework")]
    public sealed class PSXBuoyantBody : MonoBehaviour
    {
        [Header("Liquid selection")]
        [Tooltip("Optional explicit volume. Empty searches active liquid volumes.")]
        public PSXLiquidVolume liquid;

        [Header("Buoyancy")]
        [Min(.01f), Tooltip("Relative density, independent of Rigidbody mass. Below liquid density floats; above sinks.")]
        public float bodyDensity = .55f;
        [Min(.01f), Tooltip("World-space vertical transition thickness for each sample. Set approximately to body height.")]
        public float immersionBand = 1f;
        [Tooltip("Local sample points distributed around the center of the object. Defaults suit a unit cube.")]
        public Vector3[] samplePoints =
        {
            new Vector3(-.35f, 0, -.35f),
            new Vector3(.35f, 0, -.35f),
            new Vector3(-.35f, 0, .35f),
            new Vector3(.35f, 0, .35f)
        };
        [Min(0), Tooltip("Scales the liquid damping for this body.")]
        public float dragMultiplier = 1f;

        [Header("Visual reaction")]
        [Tooltip("Enable optional surface ripples and splashes from this body.")]
        public bool emitEffects = true;
        [Min(0), Tooltip("Minimum vertical speed for a splash when entering or leaving the liquid.")]
        public float splashSpeedThreshold = .75f;
        [Min(0), Tooltip("Minimum horizontal movement speed for a continuous wake.")]
        public float rippleSpeedThreshold = .12f;
        [Min(.05f), Tooltip("Minimum seconds between emitted wake ripples.")]
        public float rippleInterval = .16f;
        [Min(.01f), Tooltip("Initial radius of impact ripples.")]
        public float rippleRadius = .2f;

        [Header("Movement wake")]
        [Tooltip("Leave a continuous wake while the object translates through the liquid.")]
        public bool createMovementWake = true;
        [Range(0, 2), Tooltip("Scales wake strength based on horizontal speed and approximate body size.")]
        public float wakeStrength = .65f;
        [Min(.05f), Tooltip("World-space distance travelled before another wake ripple is emitted.")]
        public float wakeSpacing = .24f;
        [Min(.01f), Tooltip("Maximum radius of movement wake ripples.")]
        public float wakeMaxRadius = .75f;

        public float SubmergedFraction { get; private set; }
        public PSXLiquidVolume CurrentLiquid { get; private set; }

        Rigidbody body;
        float nextWake;
        float nextSplash;
        Vector3 lastContact;
        Vector3 lastWakePoint;
        Vector3 lastObservedPosition;
        bool hasWakePoint;
        bool hasObservedPosition;
        bool isSubmerged;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            ResetMovementTracking();
        }

        void OnEnable()
        {
            if (body == null) body = GetComponent<Rigidbody>();
            ResetMovementTracking();
        }

        void ResetMovementTracking()
        {
            lastObservedPosition = transform.position;
            hasObservedPosition = true;
            hasWakePoint = false;
            isSubmerged = false;
        }

        void OnDisable()
        {
            SubmergedFraction = 0f;
            CurrentLiquid = null;
            nextWake = 0f;
            nextSplash = 0f;
            hasWakePoint = false;
            hasObservedPosition = false;
            isSubmerged = false;
        }

        void FixedUpdate()
        {
            if (body == null)
            {
                SubmergedFraction = 0f;
                CurrentLiquid = null;
                return;
            }

            float deltaTime = Mathf.Max(.0001f, Time.fixedDeltaTime);
            float time = Time.fixedTime;

            // Tracking root translation also supports kinematic bodies and objects moved by Transform.
            // It intentionally ignores rotation around the object's own origin.
            Vector3 currentPosition = transform.position;
            Vector3 measuredVelocity = hasObservedPosition
                ? (currentPosition - lastObservedPosition) / deltaTime
                : Vector3.zero;
            lastObservedPosition = currentPosition;
            hasObservedPosition = true;

            int sampleCount = samplePoints != null && samplePoints.Length > 0 ? samplePoints.Length : 1;
            float band = Mathf.Max(.01f, immersionBand);
            float mass = body.mass;
            float total = 0f;
            float angular = 0f;
            float nearest = float.PositiveInfinity;
            float selectedWeight = 0f;
            PSXLiquidVolume selected = null;
            PSXLiquidVolume nearVolume = null;
            Vector3 nearPoint = Vector3.zero;

            for (int i = 0; i < sampleCount; i++)
            {
                Vector3 sample = samplePoints != null && samplePoints.Length > 0
                    ? transform.TransformPoint(samplePoints[i])
                    : body.worldCenterOfMass;

                PSXLiquidVolume volume = liquid;
                float signedDepth;
                if (volume != null)
                {
                    if (!volume.TrySample(sample, time, band * .5f, out signedDepth)) continue;
                }
                else if (!PSXLiquidVolume.TryFind(sample, time, band * .5f, out volume, out signedDepth))
                {
                    continue;
                }

                float immersion = Mathf.Clamp01(.5f + signedDepth / band);
                if (immersion <= 0f) continue;

                total += immersion / sampleCount;
                angular += volume.angularDrag * immersion / sampleCount;

                if (immersion > selectedWeight)
                {
                    selectedWeight = immersion;
                    selected = volume;
                }

                if (!body.isKinematic)
                {
                    float densityRatio = Mathf.Clamp(volume.density / Mathf.Max(.01f, bodyDensity), 0f, 20f);
                    Vector3 force = Vector3.up *
                        (body.useGravity ? Mathf.Max(0f, -Physics.gravity.y) * densityRatio : 0f);

                    // Limit damping per fixed step so high values cannot reverse velocity in one step.
                    float damping = Mathf.Min(
                        Mathf.Max(0f, volume.drag * dragMultiplier),
                        .5f / deltaTime);

                    force += (volume.CurrentVelocity - body.GetPointVelocity(sample)) * damping;
                    body.AddForceAtPosition(force * (mass * immersion / sampleCount), sample, ForceMode.Force);
                }

                if (Mathf.Abs(signedDepth) < nearest)
                {
                    nearest = Mathf.Abs(signedDepth);
                    nearVolume = volume;
                    nearPoint = new Vector3(sample.x, sample.y + signedDepth, sample.z);
                }
            }

            if (!body.isKinematic && total > 0f)
            {
                float angularDamping = Mathf.Min(
                    Mathf.Max(0f, angular * dragMultiplier),
                    .5f / deltaTime);
                body.AddTorque(-body.angularVelocity * angularDamping, ForceMode.Acceleration);
            }

            // Hysteresis prevents tiny wave/physics fluctuations from repeatedly entering and leaving water.
            bool wasSubmerged = isSubmerged;
            const float enterThreshold = .02f;
            const float exitThreshold = .006f;
            bool submerged = wasSubmerged ? total > exitThreshold : total > enterThreshold;

            PSXLiquidVolume previousLiquid = CurrentLiquid;
            SubmergedFraction = total;
            CurrentLiquid = selected;
            isSubmerged = submerged;

            if (!emitEffects) return;

            if (submerged && nearVolume != null)
            {
                if (!wasSubmerged || previousLiquid != selected)
                {
                    hasWakePoint = false;
                }

                lastContact = nearPoint;
                PSXLiquidEffects effects = nearVolume.effects;
                if (effects == null || !effects.isActiveAndEnabled) return;

                float verticalSpeed = Mathf.Max(
                    Mathf.Abs(measuredVelocity.y),
                    body.isKinematic ? 0f : Mathf.Abs(body.linearVelocity.y));

                if (!wasSubmerged && verticalSpeed >= splashSpeedThreshold && time >= nextSplash)
                {
                    effects.Splash(nearPoint, verticalSpeed, rippleRadius);
                    nextSplash = time + .3f;
                }

                Vector3 relativeMotion = measuredVelocity - nearVolume.CurrentVelocity;
                Vector2 horizontalMotion = new Vector2(relativeMotion.x, relativeMotion.z);
                float horizontalSpeed = horizontalMotion.magnitude;

                if (createMovementWake && nearest <= band * .5f &&
                    horizontalSpeed >= rippleSpeedThreshold)
                {
                    Vector3 travel = new Vector3(horizontalMotion.x, 0f, horizontalMotion.y).normalized;
                    float sizeFactor = GetBodySizeFactor();

                    // Use the body's root position so rocking or rotating sample points do not
                    // create a false wake. Project it onto the animated surface.
                    Vector3 surfacePoint = transform.position;
                    surfacePoint.y = nearVolume.SurfaceHeight(surfacePoint, time);
                    if (!nearVolume.ContainsXZ(surfacePoint)) surfacePoint = nearPoint;

                    Vector3 wakePoint = surfacePoint -
                        travel * Mathf.Clamp(sizeFactor * .35f, .08f, .65f);
                    if (!nearVolume.ContainsXZ(wakePoint)) wakePoint = surfacePoint;

                    if (!hasWakePoint || !nearVolume.ContainsXZ(lastWakePoint))
                    {
                        lastWakePoint = wakePoint;
                        hasWakePoint = true;
                    }

                    float travelled = Vector2.Distance(
                        new Vector2(lastWakePoint.x, lastWakePoint.z),
                        new Vector2(wakePoint.x, wakePoint.z));

                    // A cap keeps old serialized components from producing overly sparse trails.
                    float spacing = Mathf.Clamp(wakeSpacing, .05f, .35f);
                    if (travelled >= spacing && time >= nextWake)
                    {
                        int samples = Mathf.Clamp(Mathf.FloorToInt(travelled / spacing), 1, 4);
                        float radius = Mathf.Clamp(
                            rippleRadius + sizeFactor * .12f + horizontalSpeed * .025f,
                            Mathf.Max(.01f, rippleRadius),
                            Mathf.Max(rippleRadius, wakeMaxRadius));
                        float speedFactor = Mathf.Lerp(
                            .25f, 1f, Mathf.InverseLerp(rippleSpeedThreshold, 3f, horizontalSpeed));
                        float strength = Mathf.Clamp01(wakeStrength * sizeFactor * speedFactor);

                        for (int sample = 1; sample <= samples; sample++)
                        {
                            Vector3 point = Vector3.Lerp(lastWakePoint, wakePoint, sample / (float)samples);
                            if (!nearVolume.ContainsXZ(point)) continue;
                            point.y = nearVolume.SurfaceHeight(point, time);
                            effects.Wake(point, radius, strength, travel);
                        }

                        lastWakePoint = wakePoint;
                        nextWake = time + Mathf.Max(.04f, rippleInterval * .5f);
                    }
                }
                else if (horizontalSpeed < rippleSpeedThreshold * .65f)
                {
                    hasWakePoint = false;
                }
            }
            else
            {
                hasWakePoint = false;
                if (wasSubmerged && previousLiquid != null &&
                    previousLiquid.effects != null && previousLiquid.effects.isActiveAndEnabled &&
                    verticalSpeedForExit(measuredVelocity) >= splashSpeedThreshold &&
                    previousLiquid.ContainsXZ(lastContact) && time >= nextSplash)
                {
                    previousLiquid.effects.Splash(lastContact, verticalSpeedForExit(measuredVelocity), rippleRadius);
                    nextSplash = time + .3f;
                }
            }
        }

        float verticalSpeedForExit(Vector3 measuredVelocity)
        {
            return Mathf.Max(
                Mathf.Abs(measuredVelocity.y),
                body != null && !body.isKinematic ? Mathf.Abs(body.linearVelocity.y) : 0f);
        }

        float GetBodySizeFactor()
        {
            Collider collider = GetComponent<Collider>();
            if (collider == null) return .5f;

            Vector3 size = collider.bounds.size;
            float volume = Mathf.Max(.001f, size.x * size.y * size.z);
            return Mathf.Clamp(Mathf.Pow(volume, 1f / 3f), .2f, 2.5f);
        }

        [ContextMenu("Fit samples to collider bounds")]
        public void FitSamples()
        {
            Collider collider = GetComponent<Collider>();
            if (collider == null) return;

            Vector3 center;
            Vector3 size;
            if (collider is BoxCollider box)
            {
                center = box.center;
                size = box.size;
            }
            else if (collider is SphereCollider sphere)
            {
                center = sphere.center;
                size = Vector3.one * sphere.radius * 2f;
            }
            else
            {
                center = transform.InverseTransformPoint(collider.bounds.center);
                Vector3 bounds = collider.bounds.size;
                Vector3 scale = transform.lossyScale;
                size = new Vector3(
                    bounds.x / Mathf.Max(.001f, Mathf.Abs(scale.x)),
                    bounds.y / Mathf.Max(.001f, Mathf.Abs(scale.y)),
                    bounds.z / Mathf.Max(.001f, Mathf.Abs(scale.z)));
            }

            float x = size.x * .35f;
            float z = size.z * .35f;
            samplePoints = new[]
            {
                center + new Vector3(-x, 0f, -z),
                center + new Vector3(x, 0f, -z),
                center + new Vector3(-x, 0f, z),
                center + new Vector3(x, 0f, z)
            };
            immersionBand = Mathf.Max(.01f, Mathf.Abs(size.y * transform.lossyScale.y));
        }

        void OnDrawGizmosSelected()
        {
            if (samplePoints == null) return;
            Gizmos.color = Color.cyan;
            foreach (Vector3 point in samplePoints)
                Gizmos.DrawWireSphere(transform.TransformPoint(point), .055f);
        }
    }
}
