using UnityEngine;

namespace Gravito
{
    /// <summary>
    /// The one visual height function of the gravity field.
    ///
    ///   height(p) = − Σ sign_i · A · k_i / (1 + d_i² / σ_i²)^n
    ///   k_i = sqrt(strength_i / referenceStrength),  σ_i = baseSigma · k_i
    ///
    /// plus a small dent under every ball. Gravity wells go negative (funnel, away from the
    /// camera: z = −height &gt; 0), anti-gravity goes positive (hill, toward the camera).
    ///
    /// Everything drawn "on the surface" (grid, balls, shadows, trails, predicted path, orbs,
    /// obstacle bases, goal portal) must use <see cref="SampleHeight"/> / <see cref="ToSurface"/>.
    /// Visual only: physics never reads it.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class GravityFieldSurface : MonoBehaviour
    {
        public static GravityFieldSurface Instance { get; private set; }

        [Header("Source deformation")]
        [Tooltip("A: depth/height scale.")]
        [SerializeField] private float amplitude = 1.5f;

        [Tooltip("Strength that maps to k = 1.")]
        [Min(0.01f)]
        [SerializeField] private float referenceStrength = 10f;

        [Tooltip("σ at reference strength (world units). Width grows with sqrt(strength).")]
        [Min(0.05f)]
        [SerializeField] private float baseSigma = 1.1f;

        [Tooltip("n: shape exponent. ~0.9 gives a funnel with long soft tails.")]
        [Range(0.3f, 2f)]
        [SerializeField] private float exponent = 0.9f;

        [Tooltip("Contribution is windowed to zero at σ × this (performance). Large = closer to the pure formula.")]
        [Min(2f)]
        [SerializeField] private float cutoffSigmas = 7f;

        [Header("Ball dent")]
        [SerializeField] private bool ballDent = true;
        [SerializeField] private float ballDentDepth = 0.12f;
        [SerializeField] private float ballDentSigma = 0.32f;

        private struct Term
        {
            public float x;
            public float y;
            public float signedAmp;   // sign · A · k
            public float invSigma2;
            public float cutoff2;
        }

        private const int MaxTerms = 96;
        private readonly Term[] terms = new Term[MaxTerms];
        private int termCount;
        private int cachedFrame = -1;

        public float Amplitude { get { return amplitude; } }
        public float ReferenceStrength { get { return referenceStrength; } }
        public float BaseSigma { get { return baseSigma; } }
        public float Exponent { get { return exponent; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private void OnEnable()
        {
            Instance = this;
            cachedFrame = -1;
        }

        private void OnDisable()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void OnValidate()
        {
            cachedFrame = -1;
        }

        /// <summary>Forces the source/ball snapshot to be rebuilt on the next sample.</summary>
        public void Invalidate()
        {
            cachedFrame = -1;
        }

        public float KFor(float strength)
        {
            return Mathf.Sqrt(Mathf.Max(0f, strength) / referenceStrength);
        }

        /// <summary>Approximate absolute height at the center of a source with this strength.</summary>
        public float PeakHeight(float strength)
        {
            return amplitude * KFor(strength);
        }

        private void EnsureCache()
        {
            int frame = Time.frameCount;
            if (frame == cachedFrame)
            {
                return;
            }
            cachedFrame = frame;
            termCount = 0;

            var sources = GravityManager.Sources;
            for (int i = 0; i < sources.Count && termCount < MaxTerms; i++)
            {
                GravitySource s = sources[i];
                float k = KFor(s.Strength);
                if (k < 0.01f)
                {
                    continue;
                }
                float sigma = baseSigma * k;
                float cutoff = sigma * cutoffSigmas;
                Vector2 p = s.Position;
                terms[termCount++] = new Term
                {
                    x = p.x,
                    y = p.y,
                    signedAmp = s.Sign * amplitude * k,
                    invSigma2 = 1f / (sigma * sigma),
                    cutoff2 = cutoff * cutoff
                };
            }

            if (ballDent)
            {
                var balls = BallSpawner.Active;
                float cutoff = ballDentSigma * 5f;
                for (int i = 0; i < balls.Count && termCount < MaxTerms; i++)
                {
                    BallController b = balls[i];
                    if (b == null)
                    {
                        continue;
                    }
                    Vector3 p = b.transform.position; // interpolated
                    terms[termCount++] = new Term
                    {
                        x = p.x,
                        y = p.y,
                        signedAmp = ballDentDepth,
                        invSigma2 = 1f / (ballDentSigma * ballDentSigma),
                        cutoff2 = cutoff * cutoff
                    };
                }
            }
        }

        /// <summary>Visual surface height at a plane point. Positive = toward the camera (hill).</summary>
        public float SampleHeight(Vector2 worldXY)
        {
            EnsureCache();
            float h = 0f;
            for (int i = 0; i < termCount; i++)
            {
                float dx = worldXY.x - terms[i].x;
                float dy = worldXY.y - terms[i].y;
                float d2 = dx * dx + dy * dy;
                h += GravityMath.SourceHeight(d2, 1f, terms[i].signedAmp, terms[i].invSigma2, exponent, terms[i].cutoff2);
            }
            return h;
        }

        /// <summary>Static access; returns 0 if no surface exists (flat plane).</summary>
        public static float Height(Vector2 worldXY)
        {
            return Instance != null ? Instance.SampleHeight(worldXY) : 0f;
        }

        /// <summary>World position on the surface. <paramref name="lift"/> moves toward the camera.</summary>
        public static Vector3 ToSurface(Vector2 worldXY, float lift)
        {
            float h = Height(worldXY);
            return new Vector3(worldXY.x, worldXY.y, -(h + lift));
        }

        public static Vector3 ToSurface(Vector2 worldXY)
        {
            return ToSurface(worldXY, 0f);
        }

        /// <summary>Unit surface normal pointing toward the camera side (-Z when flat).</summary>
        public static Vector3 Normal(Vector2 worldXY)
        {
            const float e = 0.05f;
            float hx = (Height(new Vector2(worldXY.x + e, worldXY.y)) - Height(new Vector2(worldXY.x - e, worldXY.y))) / (2f * e);
            float hy = (Height(new Vector2(worldXY.x, worldXY.y + e)) - Height(new Vector2(worldXY.x, worldXY.y - e))) / (2f * e);
            // Surface z = -h(x,y).  F = z + h = 0, grad F = (hx, hy, 1) points +Z (away from camera).
            return new Vector3(-hx, -hy, -1f).normalized;
        }

        /// <summary>Rotation that makes a -Z facing quad lie flat on the surface.</summary>
        public static Quaternion SurfaceRotation(Vector2 worldXY)
        {
            Vector3 n = Normal(worldXY);
            return Quaternion.LookRotation(-n, Vector3.up);
        }
    }
}
