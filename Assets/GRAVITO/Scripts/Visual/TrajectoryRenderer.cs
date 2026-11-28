using UnityEngine;

namespace Gravito
{
    /// <summary>
    /// Glowing trail of a ball's actual path. The TrailRenderer sits on the surface-following
    /// orb (BallVisual), so the trail follows the curved surface automatically.
    /// </summary>
    [RequireComponent(typeof(BallVisual))]
    [DisallowMultipleComponent]
    public class TrajectoryRenderer : MonoBehaviour
    {
        private static Material trailMaterial;

        [SerializeField] private float trailTime = 1.1f;
        [SerializeField] private float width = 0.16f;

        private TrailRenderer trail;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            trailMaterial = null;
        }

        private void Start()
        {
            BallVisual visual = GetComponent<BallVisual>();
            if (visual == null || visual.Orb == null)
            {
                return;
            }
            if (trailMaterial == null)
            {
                trailMaterial = VisualLibrary.AdditiveVertexColor(new Color(1f, 1f, 1f, 1f), 1.6f);
            }

            trail = visual.Orb.gameObject.AddComponent<TrailRenderer>();
            trail.sharedMaterial = trailMaterial;
            trail.time = trailTime;
            trail.minVertexDistance = 0.04f;
            trail.widthMultiplier = width;
            trail.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
            trail.numCapVertices = 2;
            trail.alignment = LineAlignment.View;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.receiveShadows = false;

            Gradient g = new Gradient();
            g.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(0.85f, 1f, 1f), 0f),
                    new GradientColorKey(VisualLibrary.Cyan, 0.35f),
                    new GradientColorKey(new Color(0.1f, 0.5f, 1f), 1f)
                },
                new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0.45f, 0.4f), new GradientAlphaKey(0f, 1f) });
            trail.colorGradient = g;
        }
    }
}
