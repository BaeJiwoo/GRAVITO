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

        [Header("Probe dent")]
        [SerializeField] private bool ballDent = true;
        [SerializeField] private float ballDentDepth = 0.12f;
        [SerializeField] private float ballDentSigma = 0.32f;

        private struct Term
        {
            public float x;
            public float y;
            public float signedAmp;   // sign · A · k
            public float cutoff2;
            public float invCutoff2;
            public bool ball;         // which shape table to use
        }

        // The shape × window only depends on u = d² / cutoff² once the ratio cutoff/σ is fixed
        // (cutoffSigmas for sources, BallCutoffSigmas for balls). Both SampleHeight and SampleGrid
        // read the same tables, so they always agree. Tables are built from GravityMath.SourceHeight.
        private const int LutSize = 1024;
        private const float BallCutoffSigmas = 5f;
        private readonly float[] sourceLut = new float[LutSize + 2];
        private readonly float[] ballLut = new float[LutSize + 2];
        private float lutExponent = -1f;
        private float lutCutoffSigmas = -1f;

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
            lutExponent = -1f;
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

        private void EnsureLuts()
        {
            if (Mathf.Approximately(lutExponent, exponent) && Mathf.Approximately(lutCutoffSigmas, cutoffSigmas))
            {
                return;
            }
            lutExponent = exponent;
            lutCutoffSigmas = cutoffSigmas;
            FillLut(sourceLut, cutoffSigmas);
            FillLut(ballLut, BallCutoffSigmas);
        }

        private void FillLut(float[] lut, float sigmas)
        {
            // σ = 1, cutoff = sigmas  →  d² = u · sigmas²
            float c2 = sigmas * sigmas;
            for (int i = 0; i <= LutSize; i++)
            {
                float u = (float)i / LutSize;
                lut[i] = GravityMath.SourceHeight(u * c2, 1f, 1f, 1f, exponent, c2 + 1e-6f); // = -shape·window
            }
            lut[LutSize] = 0f;
            lut[LutSize + 1] = 0f;
        }

        private static float Lookup(float[] lut, float u)
        {
            float f = u * LutSize;
            int i = (int)f;
            if (i >= LutSize)
            {
                return 0f;
            }
            float t = f - i;
            return lut[i] + (lut[i + 1] - lut[i]) * t;
        }

        private void EnsureCache()
        {
            EnsureLuts();
            int frame = Time.frameCount;
            if (frame == cachedFrame)
            {
                return;
            }
            cachedFrame = frame;
            termCount = 0;

            SpaceView view = SpaceView.Instance;
            MissionManager mission = MissionManager.Instance;
            if (view == null || mission == null || mission.World == null)
            {
                return;
            }

            // Gravity bodies: wells for attracting masses, hills for repelling ones (white holes).
            Gravito.Sim.BodyDef[] bodies = mission.World.bodies;
            int n = Mathf.Min(view.BodyCount, bodies.Length);
            for (int i = 0; i < n && termCount < MaxTerms; i++)
            {
                float mu = bodies[i].mu;
                float k = KFor(Mathf.Abs(mu));
                if (k < 0.01f)
                {
                    continue;
                }
                float sigma = baseSigma * k;
                float cutoff = sigma * cutoffSigmas;
                Vector2 p = view.BodyPosition(i);
                terms[termCount++] = new Term
                {
                    x = p.x,
                    y = p.y,
                    signedAmp = (mu > 0f ? 1f : -1f) * amplitude * k,
                    cutoff2 = cutoff * cutoff,
                    invCutoff2 = 1f / (cutoff * cutoff),
                    ball = false
                };
            }

            // Small dent under the probe.
            if (ballDent && view.ProbeVisible && termCount < MaxTerms)
            {
                float cutoff = ballDentSigma * BallCutoffSigmas;
                Vector2 p = view.ProbePosition;
                terms[termCount++] = new Term
                {
                    x = p.x,
                    y = p.y,
                    signedAmp = ballDentDepth,
                    cutoff2 = cutoff * cutoff,
                    invCutoff2 = 1f / (cutoff * cutoff),
                    ball = true
                };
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
                if (d2 < terms[i].cutoff2)
                {
                    h += terms[i].signedAmp * Lookup(terms[i].ball ? ballLut : sourceLut, d2 * terms[i].invCutoff2);
                }
            }
            return h;
        }

        /// <summary>
        /// Fast path for a regular grid: writes SampleHeight(origin + (x, y) * cell) into
        /// <paramref name="heights"/> (row-major, nx * ny). Same terms and formula as SampleHeight,
        /// but each term is only evaluated inside the grid window covered by its cutoff radius.
        /// </summary>
        public void SampleGrid(Vector2 origin, float cell, int nx, int ny, float[] heights)
        {
            EnsureCache();
            int count = nx * ny;
            for (int i = 0; i < count; i++)
            {
                heights[i] = 0f;
            }

            float invCell = 1f / cell;
            for (int t = 0; t < termCount; t++)
            {
                Term term = terms[t];
                float[] lut = term.ball ? ballLut : sourceLut;
                float r = Mathf.Sqrt(term.cutoff2);
                int x0 = Mathf.Max(0, Mathf.FloorToInt((term.x - r - origin.x) * invCell));
                int x1 = Mathf.Min(nx - 1, Mathf.CeilToInt((term.x + r - origin.x) * invCell));
                int y0 = Mathf.Max(0, Mathf.FloorToInt((term.y - r - origin.y) * invCell));
                int y1 = Mathf.Min(ny - 1, Mathf.CeilToInt((term.y + r - origin.y) * invCell));
                for (int y = y0; y <= y1; y++)
                {
                    float dy = origin.y + y * cell - term.y;
                    float dy2 = dy * dy;
                    int row = y * nx;
                    for (int x = x0; x <= x1; x++)
                    {
                        float dx = origin.x + x * cell - term.x;
                        float d2 = dx * dx + dy2;
                        if (d2 < term.cutoff2)
                        {
                            heights[row + x] += term.signedAmp * Lookup(lut, d2 * term.invCutoff2);
                        }
                    }
                }
            }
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
