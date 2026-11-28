using UnityEngine;

namespace Gravito
{
    /// <summary>Draws the procedural nebula background as a clip-space quad behind everything.</summary>
    [RequireComponent(typeof(Camera))]
    public class BackgroundRenderer : MonoBehaviour
    {
        private GameObject quad;

        private void Start()
        {
            Mesh mesh = new Mesh();
            mesh.name = "GRAVITO Background";
            mesh.vertices = new[]
            {
                new Vector3(-1f, -1f, 0f), new Vector3(1f, -1f, 0f), new Vector3(1f, 1f, 0f), new Vector3(-1f, 1f, 0f)
            };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            // Never culled: the shader ignores the transform anyway.
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 100000f);

            MeshRenderer mr = VisualLibrary.CreateMeshObject("Background", transform, mesh, VisualLibrary.NewMaterial("GRAVITO/Background"));
            quad = mr.gameObject;
            quad.transform.localPosition = new Vector3(0f, 0f, 5f);
        }
    }
}
