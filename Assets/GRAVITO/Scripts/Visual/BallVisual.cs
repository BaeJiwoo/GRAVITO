using UnityEngine;

namespace Gravito
{
    /// <summary>
    /// Places the ball's glowing orb on the curved surface and draws a glowing contact
    /// shadow under it. The physics transform (XY, Z = 0) is never moved; only children are.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(70)]
    public class BallVisual : MonoBehaviour
    {
        private static Material orbMaterial;
        private static Material shadowMaterial;

        [SerializeField] private float shadowScale = 3.2f;

        private BallController ball;
        private Transform orb;
        private Transform shadow;
        private Transform root;

        /// <summary>The visual orb transform (TrailRenderer attaches here so trails follow the surface).</summary>
        public Transform Orb { get { return orb; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            orbMaterial = null;
            shadowMaterial = null;
        }

        private void Awake()
        {
            ball = GetComponent<BallController>();
            if (orbMaterial == null)
            {
                orbMaterial = VisualLibrary.EnergySphere(VisualLibrary.White, VisualLibrary.Cyan, 1.6f, 2.4f, 0f);
                shadowMaterial = VisualLibrary.AdditiveRadial(VisualLibrary.Cyan, 0.9f, 2.2f, 0f);
            }

            root = new GameObject("Visual").transform;
            root.SetParent(transform, false);

            float r = ball != null ? ball.Radius : 0.22f;
            MeshRenderer orbRenderer = VisualLibrary.CreateMeshObject("Orb", root, VisualLibrary.SphereMesh, orbMaterial);
            orb = orbRenderer.transform;
            orb.localScale = Vector3.one * (r * 2f);

            MeshRenderer shadowRenderer = VisualLibrary.CreateMeshObject("Shadow", root, VisualLibrary.QuadMesh, shadowMaterial);
            shadow = shadowRenderer.transform;
            shadow.localScale = Vector3.one * (r * shadowScale);

            UpdatePlacement();
        }

        private void LateUpdate()
        {
            bool visible = VisualSettings.Enabled;
            if (root.gameObject.activeSelf != visible)
            {
                root.gameObject.SetActive(visible);
            }
            if (visible)
            {
                UpdatePlacement();
            }
        }

        private void UpdatePlacement()
        {
            Vector3 p3 = transform.position; // interpolated physics position
            Vector2 p = new Vector2(p3.x, p3.y);
            float r = ball != null ? ball.Radius : 0.22f;

            orb.position = GravityFieldSurface.ToSurface(p, r);
            orb.rotation = Quaternion.identity;

            shadow.position = GravityFieldSurface.ToSurface(p, 0.015f);
            shadow.rotation = GravityFieldSurface.SurfaceRotation(p);
        }
    }
}
