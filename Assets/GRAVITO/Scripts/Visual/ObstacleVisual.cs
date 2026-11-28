using UnityEngine;

namespace Gravito
{
    /// <summary>
    /// Translucent extruded prism for an obstacle. The base follows the curved surface
    /// (SampleHeight at each base vertex); the prism rises toward the camera by PrismHeight.
    /// The top rim is a glowing loop line, the base rim a fainter one.
    /// </summary>
    [RequireComponent(typeof(ObstacleController))]
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(70)]
    public class ObstacleVisual : MonoBehaviour
    {
        private static Material prismMaterial;
        private static Material rimMaterial;

        private ObstacleController obstacle;
        private Transform root;
        private Mesh mesh;
        private Vector3[] verts;
        private LineRenderer topRim;
        private LineRenderer baseRim;
        private Vector3[] topPoints;
        private Vector3[] basePoints;
        private Vector2[] worldXY;
        private int n;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            prismMaterial = null;
            rimMaterial = null;
        }

        private void Start()
        {
            obstacle = GetComponent<ObstacleController>();
            Vector2[] pts = obstacle.Points;
            if (pts == null || pts.Length < 3)
            {
                enabled = false;
                return;
            }
            if (prismMaterial == null)
            {
                prismMaterial = VisualLibrary.NewMaterial("GRAVITO/Hologram");
                rimMaterial = VisualLibrary.AdditiveVertexColor(Color.white, 2.2f);
            }

            n = pts.Length;
            root = new GameObject("Visual").transform;
            root.SetParent(transform, false);

            // Sides: 4 unique vertices per edge (flat normals). Top cap: n vertices (fan).
            verts = new Vector3[n * 4 + n];
            Vector2[] uvs = new Vector2[verts.Length];
            Color32[] cols = new Color32[verts.Length];
            int[] tris = new int[n * 6 + (n - 2) * 3];
            int t = 0;
            for (int i = 0; i < n; i++)
            {
                int v = i * 4;
                uvs[v] = new Vector2(0f, 0f);
                uvs[v + 1] = new Vector2(1f, 0f);
                uvs[v + 2] = new Vector2(1f, 1f);
                uvs[v + 3] = new Vector2(0f, 1f);
                for (int c = 0; c < 4; c++)
                {
                    cols[v + c] = new Color32(255, 255, 255, 255);
                }
                tris[t++] = v; tris[t++] = v + 1; tris[t++] = v + 2;
                tris[t++] = v; tris[t++] = v + 2; tris[t++] = v + 3;
            }
            int cap = n * 4;
            for (int i = 0; i < n; i++)
            {
                uvs[cap + i] = new Vector2(0.5f, 0.55f);
                cols[cap + i] = new Color32(255, 255, 255, 140);
            }
            for (int i = 1; i < n - 1; i++)
            {
                tris[t++] = cap; tris[t++] = cap + i; tris[t++] = cap + i + 1;
            }

            mesh = new Mesh();
            mesh.name = "GRAVITO Prism";
            mesh.MarkDynamic();
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.colors32 = cols;
            mesh.triangles = tris;

            MeshRenderer mr = VisualLibrary.CreateMeshObject("Prism", root, mesh, prismMaterial);
            mr.transform.localPosition = Vector3.zero;

            topRim = VisualLibrary.CreateLine("TopRim", root, rimMaterial, 0.045f, true);
            topRim.startColor = new Color(0.45f, 1f, 1f, 1f);
            topRim.endColor = new Color(0.45f, 1f, 1f, 1f);
            baseRim = VisualLibrary.CreateLine("BaseRim", root, rimMaterial, 0.03f, true);
            baseRim.startColor = new Color(0.2f, 0.7f, 1f, 0.45f);
            baseRim.endColor = new Color(0.2f, 0.7f, 1f, 0.45f);
            topRim.positionCount = n;
            baseRim.positionCount = n;
            topPoints = new Vector3[n];
            basePoints = new Vector3[n];
            worldXY = new Vector2[n];

            UpdateShape();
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
            if (visible)
            {
                UpdateShape();
            }
        }

        private void UpdateShape()
        {
            Vector2[] pts = obstacle.Points;
            float height = obstacle.PrismHeight;
            float topZ = float.MaxValue;

            for (int i = 0; i < n; i++)
            {
                Vector3 w = transform.TransformPoint(new Vector3(pts[i].x, pts[i].y, 0f));
                worldXY[i] = new Vector2(w.x, w.y);
                basePoints[i] = GravityFieldSurface.ToSurface(worldXY[i], 0f);
                topZ = Mathf.Min(topZ, basePoints[i].z);
            }
            // Flat top, `height` above the highest base point (toward camera = -Z).
            topZ -= height;

            for (int i = 0; i < n; i++)
            {
                topPoints[i] = new Vector3(worldXY[i].x, worldXY[i].y, topZ);
            }

            // Mesh is a child with identity local transform under a Z-rotated parent: convert to local.
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                int v = i * 4;
                verts[v] = transform.InverseTransformPoint(basePoints[i]);
                verts[v + 1] = transform.InverseTransformPoint(basePoints[j]);
                verts[v + 2] = transform.InverseTransformPoint(topPoints[j]);
                verts[v + 3] = transform.InverseTransformPoint(topPoints[i]);
                verts[n * 4 + i] = transform.InverseTransformPoint(topPoints[i]);
            }
            mesh.vertices = verts;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            topRim.SetPositions(topPoints);
            for (int i = 0; i < n; i++)
            {
                basePoints[i].z -= 0.02f;
            }
            baseRim.SetPositions(basePoints);
        }
    }
}
