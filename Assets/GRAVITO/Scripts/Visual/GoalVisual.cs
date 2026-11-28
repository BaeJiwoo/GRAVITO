using UnityEngine;

namespace Gravito
{
    /// <summary>
    /// Goal portal: concentric glowing rings lying on the surface, a soft disc glow, and a
    /// light pillar rising toward the camera. Flashes when a ball scores.
    /// </summary>
    [RequireComponent(typeof(GoalController))]
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(70)]
    public class GoalVisual : MonoBehaviour
    {
        private const int RingSegments = 64;
        private const int PillarSegments = 32;

        [SerializeField] private float pillarHeight = 2.6f;
        [SerializeField] private Color color = new Color(0.25f, 1f, 0.85f, 1f);

        private GoalController goal;
        private Transform root;
        private LineRenderer[] rings;
        private Material[] ringMaterials;
        private Vector3[] ringPoints;
        private Transform disc;
        private Transform pillar;
        private Material pillarMaterial;
        private Material discMaterial;
        private float flash;

        private static readonly float[] RingScales = { 1f, 0.72f, 0.44f };

        private void OnEnable()
        {
            GoalController.BallScored += HandleScored;
        }

        private void OnDisable()
        {
            GoalController.BallScored -= HandleScored;
        }

        private void HandleScored(GoalController g, BallController ball)
        {
            if (g == goal)
            {
                flash = 1f;
            }
        }

        private void Start()
        {
            goal = GetComponent<GoalController>();
            root = new GameObject("Visual").transform;
            root.SetParent(transform, false);

            ringPoints = new Vector3[RingSegments];
            rings = new LineRenderer[RingScales.Length];
            ringMaterials = new Material[RingScales.Length];
            for (int i = 0; i < rings.Length; i++)
            {
                ringMaterials[i] = VisualLibrary.AdditiveVertexColor(color, 1.8f - i * 0.35f);
                rings[i] = VisualLibrary.CreateLine("Ring" + i, root, ringMaterials[i], 0.06f - i * 0.012f, true);
                rings[i].positionCount = RingSegments;
            }

            discMaterial = VisualLibrary.AdditiveRadial(color, 0.5f, 1.4f, 0.35f);
            disc = VisualLibrary.CreateMeshObject("Disc", root, VisualLibrary.QuadMesh, discMaterial).transform;

            pillarMaterial = VisualLibrary.AdditiveVertexColor(color, 1f);
            pillar = VisualLibrary.CreateMeshObject("Pillar", root, BuildPillarMesh(), pillarMaterial).transform;
        }

        private Mesh BuildPillarMesh()
        {
            // Open cylinder, unit radius, from z = 0 (surface) to z = -1 (toward camera).
            int count = (PillarSegments + 1) * 2;
            Vector3[] v = new Vector3[count];
            Color32[] c = new Color32[count];
            int[] tris = new int[PillarSegments * 6];
            for (int i = 0; i <= PillarSegments; i++)
            {
                float a = (Mathf.PI * 2f * i) / PillarSegments;
                float x = Mathf.Cos(a);
                float y = Mathf.Sin(a);
                v[i * 2] = new Vector3(x, y, 0f);
                v[i * 2 + 1] = new Vector3(x, y, -1f);
                c[i * 2] = new Color32(255, 255, 255, 70);
                c[i * 2 + 1] = new Color32(255, 255, 255, 0);
            }
            int t = 0;
            for (int i = 0; i < PillarSegments; i++)
            {
                int a = i * 2;
                tris[t++] = a; tris[t++] = a + 2; tris[t++] = a + 1;
                tris[t++] = a + 1; tris[t++] = a + 2; tris[t++] = a + 3;
            }
            Mesh m = new Mesh();
            m.name = "GRAVITO Pillar";
            m.vertices = v;
            m.colors32 = c;
            m.triangles = tris;
            m.RecalculateBounds();
            return m;
        }

        private void LateUpdate()
        {
            if (root == null)
            {
                return;
            }
            bool visible = VisualSettings.Enabled;
            if (root.gameObject.activeSelf != visible)
            {
                root.gameObject.SetActive(visible);
            }
            if (!visible)
            {
                return;
            }

            flash = Mathf.MoveTowards(flash, 0f, Time.unscaledDeltaTime * 1.5f);
            float t = Time.unscaledTime;
            Vector2 c = goal.Position;
            float r = goal.Radius;

            for (int ri = 0; ri < rings.Length; ri++)
            {
                // Rings breathe outward one after another.
                float phase = Mathf.Repeat(t * 0.6f - ri * 0.33f, 1f);
                float radius = r * RingScales[ri] * (0.94f + 0.06f * phase);
                for (int i = 0; i < RingSegments; i++)
                {
                    float a = (Mathf.PI * 2f * i) / RingSegments + t * (0.3f + ri * 0.2f);
                    Vector2 q = new Vector2(c.x + Mathf.Cos(a) * radius, c.y + Mathf.Sin(a) * radius);
                    ringPoints[i] = GravityFieldSurface.ToSurface(q, 0.03f);
                }
                rings[ri].SetPositions(ringPoints);
                float alpha = 0.55f + 0.45f * (1f - phase) + flash;
                Color col = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
                rings[ri].startColor = col;
                rings[ri].endColor = col;
            }

            disc.position = GravityFieldSurface.ToSurface(c, 0.02f);
            disc.rotation = GravityFieldSurface.SurfaceRotation(c);
            disc.localScale = Vector3.one * (r * 2.8f);
            discMaterial.SetFloat("_Intensity", 0.5f + flash * 1.5f);

            pillar.position = GravityFieldSurface.ToSurface(c, 0f);
            pillar.rotation = Quaternion.identity;
            pillar.localScale = new Vector3(r * 0.85f, r * 0.85f, pillarHeight * (1f + flash * 0.4f));
            pillarMaterial.SetFloat("_Intensity", 0.9f + 0.15f * Mathf.Sin(t * 2f) + flash * 2f);
        }
    }
}
