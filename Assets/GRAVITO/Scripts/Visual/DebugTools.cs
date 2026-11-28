using UnityEngine;

namespace Gravito
{
    /// <summary>
    /// PoC verification helpers (PC keys):
    ///   F1       toggle performance overlay (FPS, grid deform ms, vertices, bodies)
    ///   [ / ]    grid resolution finer / coarser (cell 0.15 … 0.6)
    ///   V        visualization on/off (physics unaffected)
    /// The overlay uses OnGUI and allocates; it is for measurement only.
    /// </summary>
    public class DebugTools : MonoBehaviour
    {
        [SerializeField] private bool showOverlay;

        private static readonly float[] CellSizes = { 0.15f, 0.2f, 0.25f, 0.35f, 0.5f, 0.6f };

        private GravityFieldRenderer field;
        private float fpsSmoothed;
        private float msSmoothed;
        private float worstFrameMs;
        private float worstTimer;

        private void Start()
        {
#if UNITY_2023_1_OR_NEWER
            field = Object.FindFirstObjectByType<GravityFieldRenderer>();
#else
            field = Object.FindObjectOfType<GravityFieldRenderer>();
#endif
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt > 0f)
            {
                fpsSmoothed = Mathf.Lerp(fpsSmoothed <= 0f ? 1f / dt : fpsSmoothed, 1f / dt, 0.05f);
            }
            if (field != null)
            {
                msSmoothed = Mathf.Lerp(msSmoothed, field.LastUpdateMs, 0.05f);
            }
            worstTimer += dt;
            worstFrameMs = Mathf.Max(worstFrameMs, dt * 1000f);
            if (worstTimer > 2f)
            {
                worstTimer = 0f;
                worstFrameMs = dt * 1000f;
            }

            if (Input.GetKeyDown(KeyCode.F1))
            {
                showOverlay = !showOverlay;
            }
            if (Input.GetKeyDown(KeyCode.V))
            {
                VisualSettings.Enabled = !VisualSettings.Enabled;
            }
            if (field != null && Input.GetKeyDown(KeyCode.LeftBracket))
            {
                StepResolution(-1);
            }
            if (field != null && Input.GetKeyDown(KeyCode.RightBracket))
            {
                StepResolution(1);
            }
        }

        private void StepResolution(int dir)
        {
            int idx = 0;
            for (int i = 0; i < CellSizes.Length; i++)
            {
                if (Mathf.Abs(CellSizes[i] - field.CellSize) < Mathf.Abs(CellSizes[idx] - field.CellSize))
                {
                    idx = i;
                }
            }
            idx = Mathf.Clamp(idx + dir, 0, CellSizes.Length - 1);
            field.SetCellSize(CellSizes[idx]);
        }

        private void OnGUI()
        {
            if (!showOverlay)
            {
                return;
            }
            GUI.color = Color.white;
            string text =
                "FPS " + fpsSmoothed.ToString("0") + "  (worst " + worstFrameMs.ToString("0.0") + " ms)\n" +
                "Grid deform " + msSmoothed.ToString("0.00") + " ms  |  " + (field != null ? field.VertexCount : 0) +
                " verts  |  cell " + (field != null ? field.CellSize.ToString("0.00") : "-") + "\n" +
                "Bodies " + (MissionManager.Instance != null && MissionManager.Instance.World != null ? MissionManager.Instance.World.BodyCount : 0) +
                "  |  Visuals " + (VisualSettings.Enabled ? "ON" : "OFF") + "\n" +
                "[F1] overlay  [ [ / ] ] grid res  [V] visuals";
            GUI.Box(new Rect(10, 10, 560, 96), text);
        }
    }
}
