using UnityEngine;

namespace Gravito
{
    /// <summary>
    /// Builds a grid mesh larger than the play area and deforms it every frame on the CPU
    /// from GravityFieldSurface.SampleHeight. Grid lines are drawn by the GravityGrid shader
    /// from the undeformed plane coordinates stored in UV0.
    /// </summary>
    [RequireComponent(typeof(GravityFieldSurface))]
    [DefaultExecutionOrder(60)]
    public class GravityFieldRenderer : MonoBehaviour
    {
        [Header("Mesh")]
        [Tooltip("Vertex spacing (world). Smaller = smoother funnels, more CPU.")]
        [Range(0.1f, 1f)]
        [SerializeField] private float cellSize = 0.25f;

        [Tooltip("Extra width on each side beyond the play bounds.")]
        [SerializeField] private float sideMargin = 9f;

        [Tooltip("Extra length beyond the far (top) edge. Perspective makes the far side wide.")]
        [SerializeField] private float farMargin = 26f;

        [Tooltip("Extra length beyond the near (bottom) edge.")]
        [SerializeField] private float nearMargin = 4f;

        [SerializeField] private Rect fallbackBounds = new Rect(-4.5f, -8f, 9f, 16f);

        [Header("Look")]
        [Tooltip("|height| that maps to full deformation glow.")]
        [SerializeField] private float glowHeight = 1.1f;

        [SerializeField] private float gridSpacing = 0.5f;
        [SerializeField] private float lineWidthPixels = 1.3f;
        [SerializeField] private float fadeStart = 14f;
        [SerializeField] private float fadeEnd = 46f;

        private GravityFieldSurface surface;
        private Mesh mesh;
        private MeshRenderer meshRenderer;
        private Material material;
        private Vector2[] planePoints;
        private Vector3[] vertices;
        private Color32[] colors;
        private float[] heights;
        private Rect meshRect;
        private int gridNx;
        private int gridNy;

        [Tooltip("Use the windowed grid sampler (same result as per-vertex SampleHeight, much faster).")]
        [SerializeField] private bool useFastSampler = true;

        public int VertexCount { get { return vertices != null ? vertices.Length : 0; } }

        public float CellSize { get { return cellSize; } }

        /// <summary>Rebuilds the grid at a new resolution (used by DebugTools for profiling).</summary>
        public void SetCellSize(float size)
        {
            cellSize = Mathf.Clamp(size, 0.1f, 1f);
            Build();
        }

        /// <summary>Milliseconds spent deforming the mesh last frame (for profiling).</summary>
        public float LastUpdateMs { get; private set; }

        private void Awake()
        {
            surface = GetComponent<GravityFieldSurface>();
        }

        private Rect builtFor;

        private void Start()
        {
            Build();
            if (MissionManager.Instance != null)
            {
                MissionManager.Instance.StageLoaded += OnStageLoaded;
            }
        }

        private void OnStageLoaded()
        {
            StageDefinition st = MissionManager.Instance.Stage;
            Rect r = new Rect(st.viewMin.x, st.viewMin.y, st.viewMax.x - st.viewMin.x, st.viewMax.y - st.viewMin.y);
            if (r != builtFor)
            {
                Build();
            }
        }

        private void OnDestroy()
        {
            if (MissionManager.Instance != null)
            {
                MissionManager.Instance.StageLoaded -= OnStageLoaded;
            }
            if (mesh != null)
            {
                Destroy(mesh);
            }
        }

        public void Build()
        {
            Rect play = fallbackBounds;
            MissionManager mission = MissionManager.Instance;
            if (mission != null && mission.Stage != null)
            {
                StageDefinition st = mission.Stage;
                play = new Rect(st.viewMin.x, st.viewMin.y, st.viewMax.x - st.viewMin.x, st.viewMax.y - st.viewMin.y);
            }
            builtFor = play;
            meshRect = new Rect(play.xMin - sideMargin, play.yMin - nearMargin,
                play.width + sideMargin * 2f, play.height + nearMargin + farMargin);

            int nx = Mathf.Max(2, Mathf.CeilToInt(meshRect.width / cellSize) + 1);
            int ny = Mathf.Max(2, Mathf.CeilToInt(meshRect.height / cellSize) + 1);
            int count = nx * ny;

            gridNx = nx;
            gridNy = ny;
            heights = new float[count];
            planePoints = new Vector2[count];
            vertices = new Vector3[count];
            colors = new Color32[count];
            Vector2[] uvs = new Vector2[count];

            for (int y = 0; y < ny; y++)
            {
                float wy = meshRect.yMin + y * cellSize;
                for (int x = 0; x < nx; x++)
                {
                    int i = y * nx + x;
                    float wx = meshRect.xMin + x * cellSize;
                    planePoints[i] = new Vector2(wx, wy);
                    vertices[i] = new Vector3(wx, wy, 0f);
                    uvs[i] = planePoints[i];
                    colors[i] = new Color32(0, 0, 0, 255);
                }
            }

            int[] tris = new int[(nx - 1) * (ny - 1) * 6];
            int t = 0;
            for (int y = 0; y < ny - 1; y++)
            {
                for (int x = 0; x < nx - 1; x++)
                {
                    int a = y * nx + x;
                    int b = a + 1;
                    int c = a + nx;
                    int d = c + 1;
                    tris[t++] = a; tris[t++] = c; tris[t++] = b;
                    tris[t++] = b; tris[t++] = c; tris[t++] = d;
                }
            }

            if (mesh == null)
            {
                mesh = new Mesh();
                mesh.name = "GRAVITO Field Grid";
                mesh.MarkDynamic();
            }
            mesh.Clear();
            mesh.indexFormat = count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colors);
            mesh.SetTriangles(tris, 0);
            // Fixed generous bounds: avoids RecalculateBounds every frame.
            mesh.bounds = new Bounds(new Vector3(meshRect.center.x, meshRect.center.y, 0f),
                new Vector3(meshRect.width, meshRect.height, 30f));

            if (meshRenderer == null)
            {
                material = new Material(VisualLibrary.GridMaterial);
                meshRenderer = VisualLibrary.CreateMeshObject("FieldGrid", transform, mesh, material);
                meshRenderer.transform.position = Vector3.zero;
                meshRenderer.transform.rotation = Quaternion.identity;
            }
            ApplyMaterial();
        }

        private void ApplyMaterial()
        {
            if (material == null)
            {
                return;
            }
            material.SetFloat("_Spacing", gridSpacing);
            material.SetFloat("_LineWidth", lineWidthPixels);
            material.SetFloat("_FadeStart", fadeStart);
            material.SetFloat("_FadeEnd", fadeEnd);
            material.SetVector("_EdgeRect", new Vector4(meshRect.xMin, meshRect.yMin, meshRect.xMax, meshRect.yMax));
            material.SetFloat("_EdgeSoft", Mathf.Min(sideMargin, farMargin) * 0.6f);
        }

        private void OnValidate()
        {
            ApplyMaterial();
        }

        private void LateUpdate()
        {
            if (mesh == null)
            {
                return;
            }

            bool visible = VisualSettings.Enabled;
            if (meshRenderer.enabled != visible)
            {
                meshRenderer.enabled = visible;
            }
            if (!visible)
            {
                return;
            }

            float t0 = Time.realtimeSinceStartup;
            float invGlow = 1f / Mathf.Max(0.01f, glowHeight);
            int n = vertices.Length;
            if (useFastSampler)
            {
                surface.SampleGrid(new Vector2(meshRect.xMin, meshRect.yMin), cellSize, gridNx, gridNy, heights);
            }
            else
            {
                for (int i = 0; i < n; i++)
                {
                    heights[i] = surface.SampleHeight(planePoints[i]);
                }
            }
            for (int i = 0; i < n; i++)
            {
                float h = heights[i];
                vertices[i].z = -h;

                float g = Mathf.Abs(h) * invGlow;
                if (g > 1f)
                {
                    g = 1f;
                }
                byte gb = (byte)(g * 255f);
                colors[i].r = gb;
                colors[i].g = h > 0f ? gb : (byte)0;
            }
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            LastUpdateMs = (Time.realtimeSinceStartup - t0) * 1000f;
        }
    }
}
