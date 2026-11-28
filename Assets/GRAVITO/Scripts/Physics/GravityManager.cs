using System.Collections.Generic;
using UnityEngine;

namespace Gravito
{
    /// <summary>
    /// Registry of gravity sources and the single place where the gravity field is evaluated.
    /// Used by BallController (FixedUpdate) and TrajectoryPredictor (same math → same path).
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GravityManager : MonoBehaviour
    {
        private static readonly List<GravitySource> sources = new List<GravitySource>(16);

        public static GravityManager Instance { get; private set; }

        /// <summary>All active sources. Do not modify the list directly.</summary>
        public static List<GravitySource> Sources
        {
            get { return sources; }
        }

        [Header("Base gravity (plane -Y = screen down)")]
        [SerializeField] private Vector2 baseGravity = new Vector2(0f, -2.5f);

        [Header("Source force")]
        [Tooltip("Softening ε: prevents the force from diverging at the source center.")]
        [Min(0.01f)]
        [SerializeField] private float softening = 0.6f;

        [Tooltip("Falloff exponent p in S / (d² + ε²)^(p/2). 2 = inverse square.")]
        [Range(0.5f, 3f)]
        [SerializeField] private float falloffExponent = 2f;

        [Tooltip("Acceleration clamp (world units / s²).")]
        [Min(0.1f)]
        [SerializeField] private float maxAcceleration = 40f;

        [Header("Defaults for new sources")]
        [SerializeField] private float defaultStrength = 10f;
        [SerializeField] private float defaultRange = 5f;
        [SerializeField] private float minStrength = 2f;
        [SerializeField] private float maxStrength = 30f;

        public Vector2 BaseGravity { get { return baseGravity; } set { baseGravity = value; } }
        public float Softening { get { return softening; } }
        public float FalloffExponent { get { return falloffExponent; } }
        public float MaxAcceleration { get { return maxAcceleration; } }
        public float DefaultStrength { get { return defaultStrength; } set { defaultStrength = Mathf.Clamp(value, minStrength, maxStrength); } }
        public float DefaultRange { get { return defaultRange; } }
        public float MinStrength { get { return minStrength; } }
        public float MaxStrength { get { return maxStrength; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            // Supports "Enter Play Mode Options" with domain reload disabled.
            sources.Clear();
            Instance = null;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("[GRAVITO] Multiple GravityManagers in scene; using the first.");
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public static void Register(GravitySource source)
        {
            if (source != null && !sources.Contains(source))
            {
                sources.Add(source);
            }
        }

        public static void Unregister(GravitySource source)
        {
            sources.Remove(source);
        }

        /// <summary>
        /// Total acceleration at <paramref name="p"/>: base gravity + Σ source accelerations, clamped.
        /// </summary>
        public Vector2 ComputeAcceleration(Vector2 p)
        {
            Vector2 a = baseGravity;
            for (int i = 0; i < sources.Count; i++)
            {
                GravitySource s = sources[i];
                a += GravityMath.SourceAcceleration(p, s.Position, s.Sign, s.Strength, s.Range,
                    softening, falloffExponent);
            }
            return GravityMath.ClampMagnitude(a, maxAcceleration);
        }

        /// <summary>Nearest source within <paramref name="maxDistance"/> (world units), or null.</summary>
        public static GravitySource FindNearest(Vector2 p, float maxDistance)
        {
            GravitySource best = null;
            float bestD2 = maxDistance * maxDistance;
            for (int i = 0; i < sources.Count; i++)
            {
                float d2 = (sources[i].Position - p).sqrMagnitude;
                if (d2 <= bestD2)
                {
                    bestD2 = d2;
                    best = sources[i];
                }
            }
            return best;
        }

        public static int Count(Polarity polarity, bool includeLocked)
        {
            int n = 0;
            for (int i = 0; i < sources.Count; i++)
            {
                if (sources[i].Polarity == polarity && (includeLocked || !sources[i].Locked))
                {
                    n++;
                }
            }
            return n;
        }
    }
}
