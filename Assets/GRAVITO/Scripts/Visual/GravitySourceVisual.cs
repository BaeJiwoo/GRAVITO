using UnityEngine;

namespace Gravito
{
    /// <summary>
    /// Energy orb for a gravity source: cyan orb resting at the funnel bottom, or violet orb on
    /// the hill top for anti-gravity. Adds a surface glow, a camera-facing halo, and a dashed
    /// influence ring on the surface while selected.
    /// </summary>
    [RequireComponent(typeof(GravitySource))]
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(70)]
    public class GravitySourceVisual : MonoBehaviour
    {
        private const int RingSegments = 72;

        [SerializeField] private float baseOrbRadius = 0.26f;
        [SerializeField] private float orbRadiusPerK = 0.1f;

        private GravitySource source;
        private Transform root;
        private Transform orb;
        private Transform halo;
        private Transform groundGlow;
        private LineRenderer ring;
        private Material ringMaterial;
        private Polarity builtFor;
        private readonly Vector3[] ringPoints = new Vector3[RingSegments];
        private static readonly int DashCountId = Shader.PropertyToID("_DashCount");

        private static Material gravityOrb, antiOrb, gravityHalo, antiHalo, gravityGround, antiGround;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            gravityOrb = null;
        }

        private static void EnsureMaterials()
        {
            if (gravityOrb != null)
            {
                return;
            }
            gravityOrb = VisualLibrary.EnergySphere(new Color(0.75f, 1f, 1f), VisualLibrary.Cyan, 1.5f, 3f, 1f);
            antiOrb = VisualLibrary.EnergySphere(new Color(0.95f, 0.85f, 1f), VisualLibrary.Violet, 1.5f, 3f, 1f);
            gravityHalo = VisualLibrary.AdditiveRadial(VisualLibrary.Cyan, 0.55f, 2.5f, 0f);
            antiHalo = VisualLibrary.AdditiveRadial(VisualLibrary.Violet, 0.55f, 2.5f, 0f);
            gravityGround = VisualLibrary.AdditiveRadial(VisualLibrary.Cyan, 0.45f, 1.6f, 0f);
            antiGround = VisualLibrary.AdditiveRadial(VisualLibrary.Violet, 0.45f, 1.6f, 0f);
        }

        private void Awake()
        {
            source = GetComponent<GravitySource>();
            EnsureMaterials();
            Build();
        }

        private void Build()
        {
            if (root != null)
            {
                Destroy(root.gameObject);
            }
            builtFor = source.Polarity;
            bool g = builtFor == Polarity.Gravity;

            root = new GameObject("Visual").transform;
            root.SetParent(transform, false);

            groundGlow = VisualLibrary.CreateMeshObject("GroundGlow", root, VisualLibrary.QuadMesh, g ? gravityGround : antiGround).transform;
            halo = VisualLibrary.CreateMeshObject("Halo", root, VisualLibrary.QuadMesh, g ? gravityHalo : antiHalo).transform;
            orb = VisualLibrary.CreateMeshObject("Orb", root, VisualLibrary.SphereMesh, g ? gravityOrb : antiOrb).transform;

            ringMaterial = VisualLibrary.NewMaterial("GRAVITO/DashedLine");
            ringMaterial.SetColor("_Color", g ? VisualLibrary.Cyan : VisualLibrary.Violet);
            ringMaterial.SetFloat("_Intensity", 1.4f);
            ringMaterial.SetFloat("_Duty", 0.55f);
            ringMaterial.SetFloat("_Scroll", 0.6f);
            ring = VisualLibrary.CreateLine("InfluenceRing", root, ringMaterial, 0.05f, true);
            ring.textureMode = LineTextureMode.Stretch;
            ring.positionCount = RingSegments;
            ring.enabled = false;
        }

        private void OnDestroy()
        {
            if (ringMaterial != null)
            {
                Destroy(ringMaterial);
            }
        }

        private void LateUpdate()
        {
            bool visible = VisualSettings.Enabled;
            if (root.gameObject.activeSelf != visible)
            {
                root.gameObject.SetActive(visible);
            }
            if (!visible)
            {
                return;
            }
            if (source.Polarity != builtFor)
            {
                Build();
            }

            Vector2 p = source.Position;
            GravityFieldSurface surface = GravityFieldSurface.Instance;
            float k = surface != null ? surface.KFor(source.Strength) : 1f;
            float orbRadius = baseOrbRadius + orbRadiusPerK * k;
            bool g = source.Polarity == Polarity.Gravity;

            // Funnel bottom: sink the orb slightly into the well. Hill top: rest on the peak.
            Vector3 orbPos = GravityFieldSurface.ToSurface(p, g ? orbRadius * 0.7f : orbRadius);
            orb.position = orbPos;
            orb.localScale = Vector3.one * (orbRadius * 2f);

            Camera cam = CameraRig.Instance != null ? CameraRig.Instance.Camera : Camera.main;
            if (cam != null)
            {
                Vector3 toCam = (cam.transform.position - orbPos).normalized;
                halo.position = orbPos - toCam * orbRadius; // just behind the orb
                halo.rotation = Quaternion.LookRotation(-toCam, cam.transform.up);
            }
            halo.localScale = Vector3.one * (orbRadius * 5.5f);

            float sigma = surface != null ? surface.BaseSigma * k : 1f;
            groundGlow.position = GravityFieldSurface.ToSurface(p, 0.02f);
            groundGlow.rotation = GravityFieldSurface.SurfaceRotation(p);
            groundGlow.localScale = Vector3.one * Mathf.Max(1f, sigma * 2.6f);

            bool selected = GameManager.Instance != null && GameManager.Instance.Selected == source;
            if (ring.enabled != selected)
            {
                ring.enabled = selected;
            }
            if (selected)
            {
                UpdateRing(p, source.Range);
            }
        }

        private void UpdateRing(Vector2 center, float radius)
        {
            for (int i = 0; i < RingSegments; i++)
            {
                float a = (Mathf.PI * 2f * i) / RingSegments;
                Vector2 q = new Vector2(center.x + Mathf.Cos(a) * radius, center.y + Mathf.Sin(a) * radius);
                ringPoints[i] = GravityFieldSurface.ToSurface(q, 0.04f);
            }
            ring.SetPositions(ringPoints);
            float circumference = Mathf.PI * 2f * radius;
            ringMaterial.SetFloat(DashCountId, Mathf.Max(8f, circumference / 0.35f));
        }

        /// <summary>World position of the orb (used for labels).</summary>
        public Vector3 OrbPosition
        {
            get { return orb != null ? orb.position : transform.position; }
        }
    }
}
