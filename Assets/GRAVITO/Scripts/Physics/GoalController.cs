using System;
using UnityEngine;

namespace Gravito
{
    /// <summary>
    /// Goal portal trigger. A ball entering the circle scores and is removed.
    /// </summary>
    [RequireComponent(typeof(CircleCollider2D))]
    [DisallowMultipleComponent]
    public class GoalController : MonoBehaviour
    {
        public const int GoalLayer = 1; // TransparentFX: ignored by trajectory casts.

        [SerializeField] private float radius = 0.8f;

        public static event Action<GoalController, BallController> BallScored;

        public float Radius { get { return radius; } }

        public Vector2 Position
        {
            get { return new Vector2(transform.position.x, transform.position.y); }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            BallScored = null;
        }

        public void SetRadius(float r)
        {
            radius = Mathf.Max(0.1f, r);
            Apply();
        }

        private void Awake()
        {
            gameObject.layer = GoalLayer;
            Apply();
        }

        private void OnValidate()
        {
            Apply();
        }

        private void Apply()
        {
            CircleCollider2D col = GetComponent<CircleCollider2D>();
            if (col != null)
            {
                col.isTrigger = true;
                col.radius = radius;
            }
        }

        /// <summary>True if the point lies inside the goal (used by the predictor).</summary>
        public bool Contains(Vector2 p)
        {
            return (p - Position).sqrMagnitude <= radius * radius;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            BallController ball = other.GetComponent<BallController>();
            if (ball == null)
            {
                return;
            }

            if (BallScored != null)
            {
                BallScored(this, ball);
            }
            ball.Remove(BallRemoveReason.Goal);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.3f, 1f, 0.8f, 0.8f);
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
