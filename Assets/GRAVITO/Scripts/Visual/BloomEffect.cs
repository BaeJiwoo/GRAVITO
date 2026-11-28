using UnityEngine;

namespace Gravito
{
    /// <summary>
    /// Lightweight HDR bloom for the Built-in Render Pipeline (no package dependency).
    /// If a Scriptable Render Pipeline is active OnRenderImage is not called; use that
    /// pipeline's own Bloom instead.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Camera))]
    public class BloomEffect : MonoBehaviour
    {
        [Tooltip("HDR brightness above which pixels bloom. Keep > 1 so the flat grid does not glow.")]
        [Range(0f, 4f)]
        [SerializeField] private float threshold = 1.05f;

        [Range(0f, 1f)]
        [SerializeField] private float softKnee = 0.5f;

        [Range(0f, 3f)]
        [SerializeField] private float intensity = 0.85f;

        [Range(1, 8)]
        [SerializeField] private int iterations = 5;

        [Tooltip("Start the chain at half resolution (recommended on mobile).")]
        [SerializeField] private bool halfResolution = true;

        private const int MaxIterations = 8;
        private readonly RenderTexture[] chain = new RenderTexture[MaxIterations];
        private Material material;

        private static readonly int FilterId = Shader.PropertyToID("_Filter");
        private static readonly int IntensityId = Shader.PropertyToID("_Intensity");
        private static readonly int BloomTexId = Shader.PropertyToID("_BloomTex");

        public float Intensity { get { return intensity; } set { intensity = Mathf.Max(0f, value); } }

        private void OnEnable()
        {
            Camera c = GetComponent<Camera>();
            c.allowHDR = true;
        }

        private void OnDisable()
        {
            if (material != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(material);
                }
                else
                {
                    DestroyImmediate(material);
                }
                material = null;
            }
        }

        private bool EnsureMaterial()
        {
            if (material != null)
            {
                return true;
            }
            Shader s = Shader.Find("Hidden/GRAVITO/Bloom");
            if (s == null || !s.isSupported)
            {
                return false;
            }
            material = new Material(s);
            material.hideFlags = HideFlags.HideAndDontSave;
            return true;
        }

        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (intensity <= 0f || !EnsureMaterial())
            {
                Graphics.Blit(source, destination);
                return;
            }

            float knee = threshold * softKnee + 1e-5f;
            material.SetVector(FilterId, new Vector4(threshold, threshold - knee, 2f * knee, 0.25f / knee));
            material.SetFloat(IntensityId, intensity);

            RenderTextureFormat format = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.DefaultHDR)
                ? RenderTextureFormat.DefaultHDR
                : RenderTextureFormat.Default;

            int w = halfResolution ? source.width / 2 : source.width;
            int h = halfResolution ? source.height / 2 : source.height;

            RenderTexture current = RenderTexture.GetTemporary(Mathf.Max(1, w), Mathf.Max(1, h), 0, format);
            chain[0] = current;
            Graphics.Blit(source, current, material, 0);

            int count = 1;
            for (int i = 1; i < Mathf.Min(iterations, MaxIterations); i++)
            {
                w /= 2;
                h /= 2;
                if (w < 4 || h < 4)
                {
                    break;
                }
                RenderTexture next = RenderTexture.GetTemporary(w, h, 0, format);
                Graphics.Blit(current, next, material, 1);
                chain[i] = next;
                current = next;
                count++;
            }

            for (int i = count - 2; i >= 0; i--)
            {
                Graphics.Blit(current, chain[i], material, 2);
                current = chain[i];
            }

            material.SetTexture(BloomTexId, current);
            Graphics.Blit(source, destination, material, 3);

            for (int i = 0; i < count; i++)
            {
                RenderTexture.ReleaseTemporary(chain[i]);
                chain[i] = null;
            }
        }
    }
}
