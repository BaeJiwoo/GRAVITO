using UnityEngine;

namespace Gravito
{
    /// <summary>
    /// Ball physics on the XY plane. Built-in Rigidbody2D gravity is disabled;
    /// the custom field from GravityManager is integrated in FixedUpdate.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(CircleCollider2D))]
    [DisallowMultipleComponent]
    public class BallController : MonoBehaviour
    {
        public const int BallLayer = 2; // "Ignore Raycast": excluded from trajectory casts.

        [SerializeField] private float radius = 0.22f;
        [SerializeField] private float mass = 1f;
        [SerializeField] private Vector2 initialVelocity = new Vector2(0f, -0.5f);
        [Tooltip("Speed clamp (world units / s).")]
        [SerializeField] private float maxSpeed = 14f;
        [Tooltip("Seconds before an orbiting / stuck ball is removed. 0 = never.")]
        [SerializeField] private float maxLifetime = 30f;
        [SerializeField, Range(0f, 1f)] private float bounciness = 0.45f;
        [SerializeField, Range(0f, 1f)] private float friction = 0.05f;

        private static PhysicsMaterial2D sharedMaterial;

        private Rigidbody2D body;
        private float age;
        private bool removed;

        public float Radius { get { return radius; } }
        public Rigidbody2D Body { get { return body; } }
        public float MaxSpeed { get { return maxSpeed; } }
        public Vector2 Position { get { return body != null ? body.position : (Vector2)transform.position; } }

        /// <summary>Raised once when the ball leaves play (goal, out of bounds, lifetime).</summary>
        public event System.Action<BallController> Removed;

        public void Configure(float ballRadius, float ballMass, Vector2 startVelocity, float speedClamp, float lifetime)
        {
            radius = ballRadius;
            mass = ballMass;
            initialVelocity = startVelocity;
            maxSpeed = speedClamp;
            maxLifetime = lifetime;
            ApplySettings();
            SetVelocity(body, initialVelocity);
        }

        private void Awake()
        {
            gameObject.layer = BallLayer;
            body = GetComponent<Rigidbody2D>();
            ApplySettings();
        }

        private void Start()
        {
            SetVelocity(body, initialVelocity);
        }

        private void ApplySettings()
        {
            if (body == null)
            {
                body = GetComponent<Rigidbody2D>();
            }

            body.gravityScale = 0f;
            body.mass = Mathf.Max(0.01f, mass);
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;

            CircleCollider2D col = GetComponent<CircleCollider2D>();
            col.radius = radius;
            if (sharedMaterial == null)
            {
                sharedMaterial = new PhysicsMaterial2D("GravitoBall");
            }
            sharedMaterial.bounciness = bounciness;
            sharedMaterial.friction = friction;
            col.sharedMaterial = sharedMaterial;
        }

        private void FixedUpdate()
        {
            if (removed)
            {
                return;
            }

            GravityManager manager = GravityManager.Instance;
            if (manager != null)
            {
                Vector2 a = manager.ComputeAcceleration(body.position);
                Vector2 v = GetVelocity(body) + a * Time.fixedDeltaTime;
                SetVelocity(body, GravityMath.ClampMagnitude(v, maxSpeed));
            }

            age += Time.fixedDeltaTime;
            if (maxLifetime > 0f && age > maxLifetime)
            {
                Remove(BallRemoveReason.Expired);
                return;
            }

            StageManager stage = StageManager.Instance;
            if (stage != null && !stage.IsInsideKillBounds(body.position))
            {
                Remove(BallRemoveReason.OutOfBounds);
            }
        }

        public void Remove(BallRemoveReason reason)
        {
            if (removed)
            {
                return;
            }
            removed = true;
            LastRemoveReason = reason;
            if (Removed != null)
            {
                Removed(this);
            }
            Destroy(gameObject);
        }

        public BallRemoveReason LastRemoveReason { get; private set; }

        // Rigidbody2D.velocity was renamed to linearVelocity in Unity 6.
        public static Vector2 GetVelocity(Rigidbody2D rb)
        {
#if UNITY_6000_0_OR_NEWER
            return rb.linearVelocity;
#else
            return rb.velocity;
#endif
        }

        public static void SetVelocity(Rigidbody2D rb, Vector2 v)
        {
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = v;
#else
            rb.velocity = v;
#endif
        }
    }

    public enum BallRemoveReason
    {
        Goal,
        OutOfBounds,
        Expired,
        Cleared
    }
}
