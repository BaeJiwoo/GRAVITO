using UnityEngine;

namespace Gravito
{
    /// <summary>
    /// A single gravity (attract) or anti-gravity (repel) source on the XY plane.
    /// Both polarities share this component; only the sign differs.
    /// The transform stays at Z = 0; visuals live on a separate component.
    /// </summary>
    [DisallowMultipleComponent]
    public class GravitySource : MonoBehaviour
    {
        [SerializeField] private Polarity polarity = Polarity.Gravity;

        [Tooltip("Force strength S. Acceleration = S / (d² + ε²)^(p/2).")]
        [Range(0f, 60f)]
        [SerializeField] private float strength = 10f;

        [Tooltip("Influence radius in world units. Force fades to zero at this distance.")]
        [Min(0.1f)]
        [SerializeField] private float range = 5f;

        [Tooltip("Stage preset: cannot be moved, removed or re-tuned by the player.")]
        [SerializeField] private bool locked;

        [SerializeField] private string displayName = "G-01";

        public Polarity Polarity
        {
            get { return polarity; }
            set { polarity = value; }
        }

        public float Strength
        {
            get { return strength; }
            set { strength = Mathf.Max(0f, value); }
        }

        public float Range
        {
            get { return range; }
            set { range = Mathf.Max(0.1f, value); }
        }

        public bool Locked
        {
            get { return locked; }
            set { locked = value; }
        }

        public string DisplayName
        {
            get { return displayName; }
            set { displayName = value; }
        }

        public float Sign
        {
            get { return GravityMath.Sign(polarity); }
        }

        public Vector2 Position
        {
            get
            {
                Vector3 p = transform.position;
                return new Vector2(p.x, p.y);
            }
            set { transform.position = new Vector3(value.x, value.y, 0f); }
        }

        private void OnEnable()
        {
            GravityManager.Register(this);
        }

        private void OnDisable()
        {
            GravityManager.Unregister(this);
        }

        private void OnValidate()
        {
            strength = Mathf.Max(0f, strength);
            range = Mathf.Max(0.1f, range);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = polarity == Polarity.Gravity
                ? new Color(0.2f, 1f, 0.95f, 0.6f)
                : new Color(0.75f, 0.4f, 1f, 0.6f);
            Gizmos.DrawWireSphere(transform.position, 0.3f);
            Gizmos.color = new Color(Gizmos.color.r, Gizmos.color.g, Gizmos.color.b, 0.15f);
            Gizmos.DrawWireSphere(transform.position, range);
        }
    }
}
