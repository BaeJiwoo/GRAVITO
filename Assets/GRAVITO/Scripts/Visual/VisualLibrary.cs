using System.Collections.Generic;
using UnityEngine;

namespace Gravito
{
    /// <summary>
    /// Procedural materials, meshes and palette. Shaders live in Resources/Shaders so
    /// Shader.Find works in player builds.
    /// </summary>
    public static class VisualLibrary
    {
        // Palette (HDR values > 1 feed the bloom).
        public static readonly Color Cyan = new Color(0.15f, 0.95f, 1f, 1f);
        public static readonly Color Violet = new Color(0.72f, 0.42f, 1f, 1f);
        public static readonly Color White = new Color(1f, 1f, 1f, 1f);
        public static readonly Color PanelBlue = new Color(0.03f, 0.08f, 0.14f, 0.82f);
        public static readonly Color Gold = new Color(1f, 0.78f, 0.25f, 1f);
        public static readonly Color Orange = new Color(1f, 0.55f, 0.15f, 1f);
        public static readonly Color Red = new Color(1f, 0.25f, 0.2f, 1f);
        public static readonly Color Green = new Color(0.3f, 1f, 0.65f, 1f);
        public static readonly Color Magenta = new Color(0.95f, 0.35f, 1f, 1f);

        private static readonly Mesh[] rockMeshes = new Mesh[6];
        private static Mesh octahedron;

        private static readonly Dictionary<string, Shader> shaders = new Dictionary<string, Shader>();
        private static Mesh sphereMesh;
        private static Mesh quadMesh;
        private static Material gridMaterial;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            shaders.Clear();
            gridMaterial = null;
        }

        public static Shader FindShader(string name)
        {
            Shader s;
            if (shaders.TryGetValue(name, out s) && s != null)
            {
                return s;
            }
            s = Shader.Find(name);
            if (s == null)
            {
                Debug.LogWarning("[GRAVITO] Shader not found: " + name + " (falling back to Sprites/Default)");
                s = Shader.Find("Sprites/Default");
            }
            shaders[name] = s;
            return s;
        }

        public static Material NewMaterial(string shaderName)
        {
            Material m = new Material(FindShader(shaderName));
            m.name = shaderName.Replace("GRAVITO/", "") + " (runtime)";
            return m;
        }

        public static Material GridMaterial
        {
            get
            {
                if (gridMaterial == null)
                {
                    gridMaterial = NewMaterial("GRAVITO/GravityGrid");
                }
                return gridMaterial;
            }
        }

        public static Material EnergySphere(Color core, Color rim, float coreIntensity, float rimIntensity, float pulse)
        {
            Material m = NewMaterial("GRAVITO/EnergySphere");
            m.SetColor("_CoreColor", core);
            m.SetColor("_RimColor", rim);
            m.SetFloat("_CoreIntensity", coreIntensity);
            m.SetFloat("_RimIntensity", rimIntensity);
            m.SetFloat("_Pulse", pulse);
            return m;
        }

        public static Material AdditiveRadial(Color color, float intensity, float falloff, float ring)
        {
            Material m = NewMaterial("GRAVITO/AdditiveRadial");
            m.SetColor("_Color", color);
            m.SetFloat("_Intensity", intensity);
            m.SetFloat("_Falloff", falloff);
            m.SetFloat("_Ring", ring);
            return m;
        }

        public static Material AdditiveVertexColor(Color tint, float intensity)
        {
            Material m = NewMaterial("GRAVITO/AdditiveVertexColor");
            m.SetColor("_Color", tint);
            m.SetFloat("_Intensity", intensity);
            return m;
        }

        public static Material Planet(Color a, Color b, Color atmosphere, float seed, float bandScale, float emission)
        {
            Material m = NewMaterial("GRAVITO/Planet");
            m.SetColor("_ColorA", a);
            m.SetColor("_ColorB", b);
            m.SetColor("_AtmoColor", atmosphere);
            m.SetFloat("_Seed", seed);
            m.SetFloat("_BandScale", bandScale);
            m.SetFloat("_Emission", emission);
            return m;
        }

        public static Material DashedLine(Color color, float intensity, float duty, float scroll)
        {
            Material m = NewMaterial("GRAVITO/DashedLine");
            m.SetColor("_Color", color);
            m.SetFloat("_Intensity", intensity);
            m.SetFloat("_Duty", duty);
            m.SetFloat("_Scroll", scroll);
            return m;
        }

        /// <summary>Low-poly rock (flat shaded, unit diameter). A few variants are cached.</summary>
        public static Mesh RockMesh(int seed)
        {
            int k = ((seed % rockMeshes.Length) + rockMeshes.Length) % rockMeshes.Length;
            if (rockMeshes[k] == null)
            {
                rockMeshes[k] = BuildRock(k);
            }
            return rockMeshes[k];
        }

        /// <summary>Unit-diameter octahedron (flat shaded) for beacons.</summary>
        public static Mesh Octahedron
        {
            get
            {
                if (octahedron == null)
                {
                    Vector3[] p =
                    {
                        new Vector3(0f, 0.5f, 0f), new Vector3(0f, -0.5f, 0f), new Vector3(0.5f, 0f, 0f),
                        new Vector3(-0.5f, 0f, 0f), new Vector3(0f, 0f, 0.5f), new Vector3(0f, 0f, -0.5f)
                    };
                    int[] faces = { 0, 4, 2, 0, 2, 5, 0, 5, 3, 0, 3, 4, 1, 2, 4, 1, 5, 2, 1, 3, 5, 1, 4, 3 };
                    octahedron = FlatMesh("GRAVITO Octahedron", p, faces);
                }
                return octahedron;
            }
        }

        private static Mesh BuildRock(int seed)
        {
            // Icosahedron with per-vertex radial noise.
            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            Vector3[] v =
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1)
            };
            int[] f =
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
            };
            for (int i = 0; i < v.Length; i++)
            {
                uint h = (uint)(i * 73856093) ^ (uint)(seed * 19349663 + 7);
                h ^= h >> 13;
                h *= 0x5bd1e995;
                float r = 0.78f + 0.3f * ((h & 1023) / 1023f);
                v[i] = v[i].normalized * (0.5f * r);
            }
            return FlatMesh("GRAVITO Rock " + seed, v, f);
        }

        private static Mesh FlatMesh(string name, Vector3[] points, int[] faces)
        {
            Vector3[] verts = new Vector3[faces.Length];
            int[] tris = new int[faces.Length];
            for (int i = 0; i < faces.Length; i += 3)
            {
                Vector3 a = points[faces[i]];
                Vector3 b = points[faces[i + 1]];
                Vector3 c = points[faces[i + 2]];
                // Unity front faces: cross(b - a, c - a) must point outward (convex shape around the origin).
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c) < 0f)
                {
                    Vector3 tmp = b;
                    b = c;
                    c = tmp;
                }
                verts[i] = a;
                verts[i + 1] = b;
                verts[i + 2] = c;
                tris[i] = i;
                tris[i + 1] = i + 1;
                tris[i + 2] = i + 2;
            }
            Mesh m = new Mesh();
            m.name = name;
            m.vertices = verts;
            m.triangles = tris;
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        public static Mesh SphereMesh
        {
            get
            {
                if (sphereMesh == null)
                {
                    sphereMesh = BuildSphere(24, 16);
                }
                return sphereMesh;
            }
        }

        /// <summary>Unit quad in the XY plane, facing -Z (toward the camera), UV 0..1.</summary>
        public static Mesh QuadMesh
        {
            get
            {
                if (quadMesh == null)
                {
                    quadMesh = new Mesh();
                    quadMesh.name = "GRAVITO Quad";
                    quadMesh.vertices = new[]
                    {
                        new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f),
                        new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f)
                    };
                    quadMesh.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) };
                    quadMesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
                    quadMesh.RecalculateNormals();
                    quadMesh.RecalculateBounds();
                }
                return quadMesh;
            }
        }

        private static Mesh BuildSphere(int segments, int rings)
        {
            List<Vector3> verts = new List<Vector3>();
            List<Vector3> normals = new List<Vector3>();
            List<int> tris = new List<int>();
            for (int r = 0; r <= rings; r++)
            {
                float v = (float)r / rings;
                float phi = v * Mathf.PI;
                for (int s = 0; s <= segments; s++)
                {
                    float u = (float)s / segments;
                    float theta = u * Mathf.PI * 2f;
                    Vector3 n = new Vector3(Mathf.Sin(phi) * Mathf.Cos(theta), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(theta));
                    verts.Add(n * 0.5f);
                    normals.Add(n);
                }
            }
            int stride = segments + 1;
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segments; s++)
                {
                    int a = r * stride + s;
                    int b = a + stride;
                    tris.Add(a); tris.Add(a + 1); tris.Add(b);
                    tris.Add(a + 1); tris.Add(b + 1); tris.Add(b);
                }
            }
            Mesh m = new Mesh();
            m.name = "GRAVITO Sphere";
            m.SetVertices(verts);
            m.SetNormals(normals);
            m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Creates a child object with a mesh renderer (no colliders, no shadows).</summary>
        public static MeshRenderer CreateMeshObject(string name, Transform parent, Mesh mesh, Material material)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return mr;
        }

        public static LineRenderer CreateLine(string name, Transform parent, Material material, float width, bool loop)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            LineRenderer lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = material;
            lr.useWorldSpace = true;
            lr.loop = loop;
            lr.widthMultiplier = width;
            lr.numCapVertices = 2;
            lr.alignment = LineAlignment.View;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            return lr;
        }
    }
}
