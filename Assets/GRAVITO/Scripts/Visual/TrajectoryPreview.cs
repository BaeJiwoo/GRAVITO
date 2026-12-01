using System.Collections.Generic;
using Gravito.Sim;
using UnityEngine;

namespace Gravito
{
    /// <summary>
    /// Draws the predicted path while aiming, computed with the exact flight simulator for the stage's
    /// preview length. Cyan = coast, orange = after the burn node, faint = path the probe would take
    /// without the burn. Also draws the last real flight (ghost), the burn node and the end marker.
    /// </summary>
    [DefaultExecutionOrder(80)]
    public partial class TrajectoryPreview : MonoBehaviour
    {
        public static TrajectoryPreview Instance { get; private set; }

        [SerializeField] private int sampleEvery = 4;
        [SerializeField] private float lift = 0.07f;
        [SerializeField] private float dashLength = 0.26f;

        public readonly List<PathSample> CoastSamples = new List<PathSample>(4096);
        public readonly List<PathSample> PlanSamples = new List<PathSample>(4096);

        public FlightState PlanEnd { get; private set; }
        public uint PredictedBeacons { get; private set; }
        public bool HasBurnNode { get; private set; }
        public Vector2 BurnNodePosition { get; private set; }
        public Vector2 BurnNodeVelocity { get; private set; }

        private LinePool planLines;
        private LinePool ghostLines;
        private Vector3[] buffer = new Vector3[4096];

        private Transform nodeRing;
        private LineRenderer nodeArrow;
        private LineRenderer endMarkA;
        private LineRenderer endMarkB;
        private LineRenderer closestMark;
        private Transform endRing;
        private Material endRingMaterial;

        private int computedVersion = -1;
        private MissionState computedState;

        private static readonly int DashCountId = Shader.PropertyToID("_DashCount");
        private static readonly Color CoastColor = new Color(0.7f, 1f, 1f, 1f);
        private static readonly Color BurnColor = new Color(1f, 0.62f, 0.25f, 1f);
        private static readonly Color AltColor = new Color(0.75f, 0.8f, 0.9f, 0.35f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private void OnEnable()
        {
            Instance = this;
        }

        private void OnDisable()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Start()
        {
            planLines = new LinePool(transform, "Preview", 1.3f, 0.55f, 1.2f, true);
            ghostLines = new LinePool(transform, "FlightGhost", 0.7f, 0.6f, 0f, false);

            nodeRing = VisualLibrary.CreateMeshObject("BurnNode", transform, VisualLibrary.QuadMesh,
                VisualLibrary.AdditiveRadial(BurnColor, 2.2f, 1.2f, 1f)).transform;
            Material arrowMat = VisualLibrary.AdditiveVertexColor(BurnColor, 2.4f);
            nodeArrow = VisualLibrary.CreateLine("BurnArrow", transform, arrowMat, 0.06f, false);
            nodeArrow.positionCount = 3;

            Material red = VisualLibrary.AdditiveVertexColor(VisualLibrary.Red, 2.4f);
            endMarkA = VisualLibrary.CreateLine("EndX1", transform, red, 0.07f, false);
            endMarkB = VisualLibrary.CreateLine("EndX2", transform, red, 0.07f, false);
            endMarkA.positionCount = 2;
            endMarkB.positionCount = 2;
            closestMark = VisualLibrary.CreateLine("ClosestApproach", transform,
                VisualLibrary.AdditiveVertexColor(VisualLibrary.Gold, 1.8f), 0.04f, true);
            closestMark.positionCount = 4;
            endRingMaterial = VisualLibrary.AdditiveRadial(VisualLibrary.Green, 1.8f, 1.2f, 1f);
            endRing = VisualLibrary.CreateMeshObject("EndRing", transform, VisualLibrary.QuadMesh, endRingMaterial).transform;
            HideMarkers();
        }

        private void HideMarkers()
        {
            nodeRing.gameObject.SetActive(false);
            nodeArrow.enabled = false;
            endMarkA.enabled = false;
            endMarkB.enabled = false;
            closestMark.enabled = false;
            endRing.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            MissionManager m = MissionManager.Instance;
            if (m == null || m.World == null || planLines == null)
            {
                return;
            }
            bool visible = VisualSettings.Enabled;
            bool aiming = m.State == MissionState.Aiming;
            DrawGuidance(m, visible && aiming);

            DrawGhost(m, visible && m.State != MissionState.Briefing);

            if (!visible || !aiming)
            {
                HidePlan();
                if (m.State != MissionState.Aiming)
                {
                    computedVersion = -1; // recompute when aiming resumes (world time may have moved)
                }
                return;
            }

            if (computedVersion != m.PlanVersion || computedState != m.State)
            {
                Compute(m);
                computedVersion = m.PlanVersion;
                computedState = m.State;
            }
            DrawPlan(m);
        }

        // ------------------------------------------------------------------ simulation

        private void Compute(MissionManager m)
        {
            StageDefinition st = m.Stage;
            FlightPlan coastPlan = m.Plan;
            coastPlan.burnTime = -1f;
            FlightState coastEnd = FlightSim.Simulate(m.World, st.launch.position, coastPlan, st.previewSeconds, CoastSamples, sampleEvery);

            if (m.Plan.HasBurn)
            {
                PlanEnd = FlightSim.Simulate(m.World, st.launch.position, m.Plan, st.previewSeconds, PlanSamples, sampleEvery);
                HasBurnNode = FindNode(m.Plan.burnTime);
            }
            else
            {
                PlanSamples.Clear();
                PlanSamples.AddRange(CoastSamples);
                PlanEnd = coastEnd;
                HasBurnNode = false;
            }
            PredictedBeacons = PlanEnd.beacons;
        }

        private bool FindNode(float burnTime)
        {
            for (int i = 0; i < CoastSamples.Count; i++)
            {
                if (CoastSamples[i].flightTime >= burnTime - 1e-4f)
                {
                    BurnNodePosition = CoastSamples[i].position;
                    BurnNodeVelocity = CoastSamples[i].velocity;
                    return true;
                }
            }
            return false;
        }

        /// <summary>Closest coast-path sample to a screen point (for placing / dragging the burn node).</summary>
        public bool NearestCoastSample(Camera cam, Vector2 screen, float maxPixels, out PathSample sample)
        {
            sample = default(PathSample);
            float best = maxPixels * maxPixels;
            bool found = false;
            for (int i = 0; i < CoastSamples.Count; i++)
            {
                Vector3 sp = cam.WorldToScreenPoint(GravityFieldSurface.ToSurface(CoastSamples[i].position, lift));
                if (sp.z <= 0f)
                {
                    continue;
                }
                float dx = sp.x - screen.x;
                float dy = sp.y - screen.y;
                float d2 = dx * dx + dy * dy;
                if (d2 < best)
                {
                    best = d2;
                    sample = CoastSamples[i];
                    found = true;
                }
            }
            return found;
        }

        // ------------------------------------------------------------------ drawing

        private void DrawPlan(MissionManager m)
        {
            planLines.Begin();
            bool hasBurn = m.Plan.HasBurn;
            if (hasBurn)
            {
                // Faint: where the probe would go without the burn (from the node on).
                DrawPolylines(planLines, CoastSamples, AltColor, 0.03f, true, m.Plan.burnTime, lift);
            }
            DrawPolylines(planLines, PlanSamples, CoastColor, 0.06f, false, 0f, lift);
            planLines.End();

            // Burn node.
            bool showNode = hasBurn && HasBurnNode;
            nodeRing.gameObject.SetActive(showNode);
            nodeArrow.enabled = showNode;
            if (showNode)
            {
                Vector2 p = BurnNodePosition;
                nodeRing.position = GravityFieldSurface.ToSurface(p, lift + 0.01f);
                nodeRing.rotation = GravityFieldSurface.SurfaceRotation(p);
                nodeRing.localScale = Vector3.one * (0.55f + 0.06f * Mathf.Sin(Time.unscaledTime * 5f));
                Vector2 dir = BurnNodeVelocity.sqrMagnitude > 1e-6f ? BurnNodeVelocity.normalized : Vector2.up;
                if (m.Stage.burnDeltaV < 0f)
                {
                    dir = -dir;
                }
                Vector2 side = new Vector2(-dir.y, dir.x) * 0.14f;
                Vector2 tip = p + dir * 0.75f;
                nodeArrow.SetPosition(0, GravityFieldSurface.ToSurface(tip - dir * 0.22f + side, lift + 0.02f));
                nodeArrow.SetPosition(1, GravityFieldSurface.ToSurface(tip, lift + 0.02f));
                nodeArrow.SetPosition(2, GravityFieldSurface.ToSurface(tip - dir * 0.22f - side, lift + 0.02f));
            }

            // End marker.
            Vector2 end = PlanEnd.position;
            bool crash = PlanEnd.status == FlightStatus.Crashed;
            bool dock = PlanEnd.status == FlightStatus.Docked;
            bool tooFast = PlanEnd.status == FlightStatus.TooFast;
            // At station contact the end ring already marks the approach. Misses get a gold diamond.
            closestMark.enabled = PlanEnd.hasClosestApproach && !dock && !tooFast;
            if (closestMark.enabled)
            {
                Vector2 p = PlanEnd.closestProbePosition;
                const float radius = 0.18f;
                closestMark.SetPosition(0, GravityFieldSurface.ToSurface(p + new Vector2(0f, radius), lift + 0.04f));
                closestMark.SetPosition(1, GravityFieldSurface.ToSurface(p + new Vector2(radius, 0f), lift + 0.04f));
                closestMark.SetPosition(2, GravityFieldSurface.ToSurface(p - new Vector2(0f, radius), lift + 0.04f));
                closestMark.SetPosition(3, GravityFieldSurface.ToSurface(p - new Vector2(radius, 0f), lift + 0.04f));
            }
            endMarkA.enabled = crash;
            endMarkB.enabled = crash;
            endRing.gameObject.SetActive(dock || tooFast);
            if (crash)
            {
                float s = 0.22f;
                endMarkA.SetPosition(0, GravityFieldSurface.ToSurface(end + new Vector2(-s, -s), lift + 0.05f));
                endMarkA.SetPosition(1, GravityFieldSurface.ToSurface(end + new Vector2(s, s), lift + 0.05f));
                endMarkB.SetPosition(0, GravityFieldSurface.ToSurface(end + new Vector2(-s, s), lift + 0.05f));
                endMarkB.SetPosition(1, GravityFieldSurface.ToSurface(end + new Vector2(s, -s), lift + 0.05f));
            }
            if (dock || tooFast)
            {
                endRingMaterial.SetColor("_Color", dock ? VisualLibrary.Green : VisualLibrary.Gold);
                endRing.position = GravityFieldSurface.ToSurface(end, lift + 0.02f);
                endRing.rotation = GravityFieldSurface.SurfaceRotation(end);
                endRing.localScale = Vector3.one * (0.8f + 0.1f * Mathf.Sin(Time.unscaledTime * 6f));
            }
        }

        /// <summary>
        /// Draws samples as polylines, split at wormhole jumps and (for the plan) at the burn.
        /// <paramref name="fromTime"/> skips everything before that flight time (used for the faint alternative).
        /// </summary>
        private void DrawPolylines(LinePool pool, List<PathSample> samples, Color baseColor, float width, bool alternative,
            float fromTime, float height)
        {
            int n = samples.Count;
            int start = 0;
            while (start < n)
            {
                if (alternative && samples[start].flightTime < fromTime)
                {
                    start++;
                    continue;
                }
                int end = start + 1;
                while (end < n && samples[end].segment == samples[start].segment && samples[end].afterBurn == samples[start].afterBurn)
                {
                    end++;
                }
                // Include the first point of the next run so the colors meet at the burn.
                int last = end < n && samples[end].segment == samples[start].segment ? end : end - 1;
                int count = last - start + 1;
                if (count >= 2)
                {
                    Color c = alternative ? baseColor : (samples[start].afterBurn ? BurnColor : baseColor);
                    EmitLine(pool, samples, start, count, c, width, height);
                }
                start = end;
            }
        }

        private void EmitLine(LinePool pool, List<PathSample> samples, int start, int count, Color color, float width, float height)
        {
            if (buffer.Length < count)
            {
                buffer = new Vector3[count * 2];
            }
            float length = 0f;
            for (int i = 0; i < count; i++)
            {
                buffer[i] = GravityFieldSurface.ToSurface(samples[start + i].position, height);
                if (i > 0)
                {
                    length += (buffer[i] - buffer[i - 1]).magnitude;
                }
            }
            pool.Emit(buffer, count, color, width, Mathf.Max(1f, length / dashLength));
        }

        private void HidePlan()
        {
            planLines.Begin();
            planLines.End();
            HideMarkers();
        }

        private void DrawGhost(MissionManager m, bool visible)
        {
            ghostLines.Begin();
            if (visible && m.FlightPath.Count >= 2)
            {
                DrawPolylines(ghostLines, m.FlightPath, GhostColor, 0.035f, false, 0f, 0.04f);
            }
            ghostLines.End();
        }

        private static readonly Color GhostColor = new Color(1f, 1f, 1f, 0.45f);

        /// <summary>Reusable dashed LineRenderers (one material each so dash counts can differ).</summary>
        private sealed class LinePool
        {
            private readonly Transform parent;
            private readonly string name;
            private readonly float intensity;
            private readonly float duty;
            private readonly float scroll;
            private readonly bool fadeTail;
            private readonly List<LineRenderer> lines = new List<LineRenderer>();
            private readonly List<Material> materials = new List<Material>();
            private int used;
            private static Gradient tailFade;
            private static Gradient flat;

            public LinePool(Transform parent, string name, float intensity, float duty, float scroll, bool fadeTail)
            {
                this.parent = parent;
                this.name = name;
                this.intensity = intensity;
                this.duty = duty;
                this.scroll = scroll;
                this.fadeTail = fadeTail;
                if (tailFade == null)
                {
                    tailFade = new Gradient();
                    tailFade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                        new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.85f, 0.7f), new GradientAlphaKey(0.25f, 1f) });
                    flat = new Gradient();
                    flat.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                        new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
                }
            }

            public void Begin()
            {
                used = 0;
            }

            public void Emit(Vector3[] points, int count, Color color, float width, float dashCount)
            {
                if (used >= lines.Count)
                {
                    Material mat = VisualLibrary.DashedLine(color, intensity, duty, scroll);
                    LineRenderer created = VisualLibrary.CreateLine(name + lines.Count, parent, mat, width, false);
                    created.textureMode = LineTextureMode.Stretch;
                    created.numCapVertices = 0;
                    created.colorGradient = fadeTail ? tailFade : flat;
                    lines.Add(created);
                    materials.Add(mat);
                }
                LineRenderer lr = lines[used];
                Material m = materials[used];
                used++;
                if (!lr.enabled)
                {
                    lr.enabled = true;
                }
                lr.positionCount = count;
                for (int i = 0; i < count; i++)
                {
                    lr.SetPosition(i, points[i]);
                }
                lr.widthMultiplier = width;
                m.SetColor("_Color", color);
                m.SetFloat(DashCountId, dashCount);
            }

            public void End()
            {
                for (int i = used; i < lines.Count; i++)
                {
                    if (lines[i].enabled)
                    {
                        lines[i].enabled = false;
                    }
                }
            }
        }
    }
}
