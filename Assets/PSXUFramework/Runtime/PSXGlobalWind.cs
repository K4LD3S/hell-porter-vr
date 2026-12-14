using UnityEngine.Scripting.APIUpdating;
using System.Collections.Generic;
using UnityEngine;
namespace EB.PSXFramework
{
    [ExecuteAlways, DisallowMultipleComponent, AddComponentMenu("PSX Ultimate Framework/Global Wind")]
    [MovedFrom("PSXFramework")]
    public sealed class PSXGlobalWind : MonoBehaviour
    {
        [Header("Wind")]
        [Tooltip("World X and Z direction. Zero disables directional wind.")] public Vector2 direction = new Vector2(1f, .35f);
        [Min(0), Tooltip("Base horizontal wind velocity in world units per second.")] public float strength = 2f;
        [Header("Gusts")]
        [Tooltip("Maximum variation from the base wind strength.")]
        [Range(0, 1)] public float gustStrength = .35f;
        [Min(0), Tooltip("Gust cycles per second. Zero gives steady wind.")] public float gustFrequency = .25f;
        [Header("Ownership")]
        [Tooltip("Highest priority wins; ties use the most recently enabled controller.")] public int priority;
        static readonly List<PSXGlobalWind> controllers = new List<PSXGlobalWind>();
        static readonly int WindId = Shader.PropertyToID("_PSXGlobalWind");
        static Vector2 current;
        public static Vector2 CurrentVelocity => current;
        public static Vector2 BaseVelocity => ActiveController != null && ActiveController.direction.sqrMagnitude > .000001f
            ? ActiveController.direction.normalized * Mathf.Max(0f, ActiveController.strength)
            : Vector2.zero;
        public static PSXGlobalWind ActiveController
        {
            get;
            private set;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetGlobals()
        {
            current = Vector2.zero;
            ActiveController = null;
            Shader.SetGlobalVector(WindId, Vector4.zero);
        }
        void OnEnable()
        {
            Register();
            Publish();
        }
        void OnDisable()
        {
            controllers.Remove(this);
            Publish();
        }
        void Update()
        {
            Register();
            Publish();
        }
        void Register()
        {
            if (!controllers.Contains(this)) controllers.Add(this);
        }
        static void Publish()
        {
            PSXGlobalWind winner = null;
            for (int i = controllers.Count - 1; i >= 0; i--)
            {
                var c = controllers[i];
                if (c == null || !c.isActiveAndEnabled)
                {
                    controllers.RemoveAt(i);
                    continue;
                }
                if (winner == null || c.priority > winner.priority) winner = c;
            }
            bool ownerChanged = ActiveController != winner;
            ActiveController = winner;
            Vector2 next = Vector2.zero;
            if (winner != null && winner.direction.sqrMagnitude > .000001f)
            {
                // Realtime also permits edit-mode previews without adding a game-time dependency.
                float t = Application.isPlaying ? Time.time : Time.realtimeSinceStartup;
                float gust = winner.gustFrequency > 0 ? Mathf.Sin(t * winner.gustFrequency * Mathf.PI * 2f) * Mathf.Clamp01(winner.gustStrength) : 0f;
                next = winner.direction.normalized * (Mathf.Max(0f, winner.strength) * (1f + gust));
            }
            if (ownerChanged || next != current || winner == null)
            {
                current = next;
                Shader.SetGlobalVector(WindId, new Vector4(next.x, next.y, 0f, 0f));
            }
        }
    }
}
