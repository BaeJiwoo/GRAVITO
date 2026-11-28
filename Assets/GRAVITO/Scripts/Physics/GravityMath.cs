using UnityEngine;

namespace Gravito
{
    public enum Polarity
    {
        Gravity = 0,
        AntiGravity = 1
    }

    /// <summary>
    /// Pure math helpers shared by physics (BallController, TrajectoryPredictor)
    /// and visualization (GravityFieldSurface). No state, no allocations.
    /// </summary>
    public static class GravityMath
    {
        public static float Sign(Polarity polarity)
        {
            return polarity == Polarity.Gravity ? 1f : -1f;
        }

        /// <summary>
        /// Acceleration applied to a point <paramref name="p"/> by one source.
        /// Inverse-power law with softening; fades smoothly to zero near <paramref name="range"/>.
        /// Positive sign pulls toward the source, negative pushes away.
        /// </summary>
        public static Vector2 SourceAcceleration(Vector2 p, Vector2 source, float sign, float strength,
            float range, float softening, float falloffExponent)
        {
            float dx = source.x - p.x;
            float dy = source.y - p.y;
            float r2 = dx * dx + dy * dy;
            if (r2 >= range * range || r2 < 1e-10f)
            {
                return Vector2.zero;
            }

            float r = Mathf.Sqrt(r2);
            float denom = Mathf.Pow(r2 + softening * softening, falloffExponent * 0.5f);
            float magnitude = strength / Mathf.Max(denom, 1e-6f);

            // Smooth edge so the force does not "pop" at the range boundary.
            float t = r / range;
            float fade = 1f - SmoothStep(0.75f, 1f, t);

            float scale = sign * magnitude * fade / r;
            return new Vector2(dx * scale, dy * scale);
        }

        public static Vector2 ClampMagnitude(Vector2 v, float max)
        {
            float m2 = v.sqrMagnitude;
            if (max > 0f && m2 > max * max)
            {
                return v * (max / Mathf.Sqrt(m2));
            }
            return v;
        }

        public static float SmoothStep(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        /// <summary>
        /// Game height function for one source (visual only):
        /// h = -sign * A * k / (1 + d²/σ²)^n, with k = sqrt(S/S_ref), σ = σ_base * k.
        /// <paramref name="cutoffRadius"/> applies a smooth window so far vertices can skip the source.
        /// </summary>
        public static float SourceHeight(float d2, float sign, float amplitudeK, float invSigma2,
            float exponent, float cutoffRadius2)
        {
            if (d2 >= cutoffRadius2)
            {
                return 0f;
            }

            float x = 1f + d2 * invSigma2;
            // x^-n == exp(-n * ln x)
            float shape = Mathf.Exp(-exponent * Mathf.Log(x));

            // Window: 1 inside 60% of cutoff, smoothly to 0 at cutoff (on squared distance, cheap).
            float w = 1f - SmoothStep(0.36f, 1f, d2 / cutoffRadius2);
            return -sign * amplitudeK * shape * w;
        }
    }
}
