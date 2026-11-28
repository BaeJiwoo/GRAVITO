using UnityEngine;

namespace Gravito
{
    /// <summary>
    /// Predicts the path of the next dropped ball with the same 2D math as BallController
    /// (GravityManager.ComputeAcceleration, same dt, same speed clamp) and draws it as a
    /// dashed line lying on the curved surface. Stops at the first obstacle contact or goal.
    /// Ball-to-ball collisions are not predicted.
    /// </summary>
    [DefaultExecutionOrder(80)]
    public class TrajectoryPredictor : MonoBehaviour
    {
        [SerializeField] private int maxSteps = 320;
        [Tooltip("Record a line point every N simulation steps.")]
        [SerializeField] private int recordEvery = 2;
        [SerializeField] private float dashLength = 0.28f;
        [SerializeField] private float lineWidth = 0.07f;
        [SerializeField] private float surfaceLift = 0.08f;

        private LineRenderer line;
        private Material material;
        private Vector3[] points;
        private Vector2[] planePoints;
        private int pointCount;
        private static readonly int DashCountId = Shader.PropertyToID("_DashCount");

        /// <summary>True if the last prediction ended inside a goal.</summary>
        public bool PredictsGoal { get; private set; }

        private void Start()
        {
            int cap = maxSteps / Mathf.Max(1, recordEvery) + 4;
            points = new Vector3[cap];
            planePoints = new Vector2[cap];
            material = VisualLibrary.NewMaterial("GRAVITO/DashedLine");
            material.SetColor("_Color", new Color(0.7f, 1f, 1f, 1f));
            material.SetFloat("_Intensity", 1.1f);
            material.SetFloat("_Duty", 0.5f);
            material.SetFloat("_Scroll", 1.5f);
            line = VisualLibrary.CreateLine("PredictedPath", transform, material, lineWidth, false);
            line.textureMode = LineTextureMode.Stretch;
            line.numCapVertices = 0;

            Gradient g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0.6f, 0.6f), new GradientAlphaKey(0f, 1f) });
            line.colorGradient = g;
        }

        private void LateUpdate()
        {
            if (line == null)
            {
                return;
            }
            GameManager game = GameManager.Instance;
            bool show = VisualSettings.Enabled && game != null && !game.IsFinished &&
                        (StageManager.Instance == null || StageManager.Instance.HasBallBudget);
            if (line.enabled != show)
            {
                line.enabled = show;
            }
            if (!show)
            {
                return;
            }

            Simulate(game.AimPoint);

            float length = 0f;
            for (int i = 0; i < pointCount; i++)
            {
                points[i] = GravityFieldSurface.ToSurface(planePoints[i], surfaceLift);
                if (i > 0)
                {
                    length += (points[i] - points[i - 1]).magnitude;
                }
            }
            line.positionCount = pointCount;
            for (int i = 0; i < pointCount; i++)
            {
                line.SetPosition(i, points[i]);
            }
            material.SetFloat(DashCountId, Mathf.Max(1f, length / dashLength));
        }

        private void Simulate(Vector2 start)
        {
            GravityManager gm = GravityManager.Instance;
            BallSpawner spawner = BallSpawner.Instance;
            StageManager stage = StageManager.Instance;

            float radius = spawner != null ? spawner.BallRadius : 0.22f;
            float maxSpeed = spawner != null ? spawner.MaxSpeed : 14f;
            Vector2 v = spawner != null ? spawner.InitialVelocity : Vector2.zero;
            Vector2 p = start;
            float dt = Time.fixedDeltaTime;
            int mask = 1 << ObstacleController.ObstacleLayer;

            pointCount = 0;
            planePoints[pointCount++] = p;
            PredictsGoal = false;

            for (int step = 1; step <= maxSteps; step++)
            {
                Vector2 a = gm != null ? gm.ComputeAcceleration(p) : Vector2.zero;
                v = GravityMath.ClampMagnitude(v + a * dt, maxSpeed);
                Vector2 delta = v * dt;
                float dist = delta.magnitude;

                if (dist > 1e-5f)
                {
                    RaycastHit2D hit = Physics2D.CircleCast(p, radius, delta / dist, dist, mask);
                    if (hit.collider != null)
                    {
                        AddPoint(hit.centroid);
                        return;
                    }
                }
                p += delta;

                if (InsideGoal(p))
                {
                    PredictsGoal = true;
                    AddPoint(p);
                    return;
                }
                if (stage != null && !stage.IsInsideKillBounds(p))
                {
                    AddPoint(p);
                    return;
                }
                if (step % recordEvery == 0)
                {
                    AddPoint(p);
                }
            }
        }

        private void AddPoint(Vector2 p)
        {
            if (pointCount < planePoints.Length)
            {
                planePoints[pointCount++] = p;
            }
        }

        private GoalController[] goals;

        private bool InsideGoal(Vector2 p)
        {
            if (goals == null)
            {
#if UNITY_2023_1_OR_NEWER
                goals = Object.FindObjectsByType<GoalController>(FindObjectsSortMode.None);
#else
                goals = Object.FindObjectsOfType<GoalController>();
#endif
            }
            for (int i = 0; i < goals.Length; i++)
            {
                if (goals[i] != null && goals[i].Contains(p))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
