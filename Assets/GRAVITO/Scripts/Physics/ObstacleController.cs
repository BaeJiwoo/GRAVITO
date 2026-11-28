using UnityEngine;

namespace Gravito
{
    /// <summary>
    /// Static polygon obstacle. Collision is a PolygonCollider2D on the XY plane;
    /// the extruded prism look is produced separately by ObstacleVisual.
    /// Points are in local space; use rotation around Z only and uniform scale 1.
    /// </summary>
    [RequireComponent(typeof(PolygonCollider2D))]
    [DisallowMultipleComponent]
    public class ObstacleController : MonoBehaviour
    {
        public const int ObstacleLayer = 0; // Default: hit by trajectory casts.

        [Tooltip("Convex polygon, counter-clockwise, local XY.")]
        [SerializeField] private Vector2[] points =
        {
            new Vector2(-1f, -0.25f), new Vector2(1f, -0.25f), new Vector2(1f, 0.25f), new Vector2(-1f, 0.25f)
        };

        [Tooltip("Visual prism height (toward the camera). Visual only.")]
        [SerializeField] private float prismHeight = 0.8f;

        [SerializeField, Range(0f, 1f)] private float bounciness = 0.35f;

        private static PhysicsMaterial2D sharedMaterial;

        public Vector2[] Points { get { return points; } }
        public float PrismHeight { get { return prismHeight; } }

        public void SetShape(Vector2[] localPoints, float height)
        {
            points = localPoints;
            prismHeight = height;
            ApplyCollider();
        }

        private void Awake()
        {
            gameObject.layer = ObstacleLayer;
            ApplyCollider();
        }

        private void OnValidate()
        {
            if (points != null && points.Length >= 3)
            {
                ApplyCollider();
            }
        }

        private void ApplyCollider()
        {
            PolygonCollider2D col = GetComponent<PolygonCollider2D>();
            if (col == null || points == null || points.Length < 3)
            {
                return;
            }
            col.pathCount = 1;
            col.SetPath(0, points);

            if (!Application.isPlaying)
            {
                return; // keep scenes free of runtime-only physics materials
            }
            if (sharedMaterial == null)
            {
                sharedMaterial = new PhysicsMaterial2D("GravitoObstacle");
                sharedMaterial.friction = 0.05f;
            }
            sharedMaterial.bounciness = bounciness;
            col.sharedMaterial = sharedMaterial;
        }

        private void OnDrawGizmos()
        {
            if (points == null || points.Length < 2)
            {
                return;
            }
            Gizmos.color = new Color(0.4f, 0.8f, 1f, 0.8f);
            for (int i = 0; i < points.Length; i++)
            {
                Vector3 a = transform.TransformPoint(points[i]);
                Vector3 b = transform.TransformPoint(points[(i + 1) % points.Length]);
                Gizmos.DrawLine(a, b);
            }
        }
    }
}
