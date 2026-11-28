using System.Collections.Generic;
using Gravito.Sim;
using UnityEngine;

namespace Gravito
{
    /// <summary>
    /// Builds and animates every visual object of the current stage: bodies (with orbit tracks),
    /// beacons, station, wormholes, launch pad, probe and short-lived effects. Reads positions from
    /// SpaceView only; gameplay never depends on anything here.
    /// </summary>
    [DefaultExecutionOrder(70)]
    public class SpaceVisuals : MonoBehaviour
    {
        public static SpaceVisuals Instance { get; private set; }

        private Transform root;
        private Transform bodyRoot;
        private readonly List<BodyView> bodies = new List<BodyView>();
        private readonly List<BeaconView> beacons = new List<BeaconView>();
        private readonly List<WormholeView> wormholes = new List<WormholeView>();
        private StationView station;
        private PadView pad;
        private ProbeView probe;
        private readonly List<FxRing> effects = new List<FxRing>();
        private BodyDef[] builtBodies;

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
            MissionManager m = MissionManager.Instance;
            if (m == null)
            {
                return;
            }
            m.StageLoaded += Rebuild;
            m.PlanChanged += OnPlanChanged;
            m.StateChanged += OnStateChanged;
            m.FlightEnded += OnFlightEnded;
            m.BeaconCollected += OnBeacon;
            m.WormholeJumped += OnJump;
            m.BurnFired += OnBurn;
            if (m.Stage != null)
            {
                Rebuild();
            }
        }

        private void OnDestroy()
        {
            MissionManager m = MissionManager.Instance;
            if (m == null)
            {
                return;
            }
            m.StageLoaded -= Rebuild;
            m.PlanChanged -= OnPlanChanged;
            m.StateChanged -= OnStateChanged;
            m.FlightEnded -= OnFlightEnded;
            m.BeaconCollected -= OnBeacon;
            m.WormholeJumped -= OnJump;
            m.BurnFired -= OnBurn;
        }

        // ------------------------------------------------------------------ build

        private void Rebuild()
        {
            if (root != null)
            {
                Destroy(root.gameObject);
            }
            bodies.Clear();
            beacons.Clear();
            wormholes.Clear();
            effects.Clear();

            MissionManager m = MissionManager.Instance;
            StageDefinition st = m.Stage;
            root = new GameObject("StageVisuals").transform;
            root.SetParent(transform, false);

            RebuildBodies();
            for (int i = 0; i < st.beacons.Count; i++)
            {
                beacons.Add(new BeaconView(root, st.beacons[i], i));
            }
            for (int i = 0; i < st.wormholes.Count; i++)
            {
                wormholes.Add(new WormholeView(root, st.wormholes[i]));
            }
            station = new StationView(root, st.station);
            pad = new PadView(root, st.launch);
            probe = new ProbeView(root, m.World.probeRadius);

            if (CameraRig.Instance != null)
            {
                CameraRig.Instance.MarkDirty();
            }
        }

        private void RebuildBodies()
        {
            if (bodyRoot != null)
            {
                Destroy(bodyRoot.gameObject);
            }
            bodies.Clear();
            bodyRoot = new GameObject("Bodies").transform;
            bodyRoot.SetParent(root, false);
            BodyDef[] defs = MissionManager.Instance.World.bodies;
            for (int i = 0; i < defs.Length; i++)
            {
                bodies.Add(new BodyView(bodyRoot, defs[i], i));
            }
            builtBodies = defs;
        }

        private void OnPlanChanged()
        {
            MissionManager m = MissionManager.Instance;
            if (root != null && m.World != null && m.World.bodies != builtBodies)
            {
                RebuildBodies(); // anchors added or removed
            }
        }

        private void OnStateChanged()
        {
            MissionManager m = MissionManager.Instance;
            if (m.State == MissionState.Flying && probe != null)
            {
                probe.ClearTrail();
            }
        }

        // ------------------------------------------------------------------ events -> effects

        private void OnFlightEnded(FlightState f)
        {
            Vector2 p = f.position;
            switch (f.status)
            {
                case FlightStatus.Docked:
                    Spawn(p, VisualLibrary.Green, 0.4f, 3.2f, 0.9f, 2.5f);
                    Spawn(p, Color.white, 0.2f, 1.6f, 0.5f, 3f);
                    if (station != null)
                    {
                        station.Flash();
                    }
                    break;
                case FlightStatus.Crashed:
                    Spawn(p, VisualLibrary.Orange, 0.2f, 2.4f, 0.7f, 3.5f);
                    Spawn(p, VisualLibrary.Red, 0.1f, 1.2f, 0.45f, 4f);
                    break;
                case FlightStatus.TooFast:
                    Spawn(p, VisualLibrary.Red, 0.3f, 2.6f, 0.8f, 2.5f);
                    break;
            }
        }

        private void OnBeacon(int index)
        {
            if (index >= 0 && index < beacons.Count)
            {
                Spawn(beacons[index].Position, VisualLibrary.Gold, 0.2f, 1.6f, 0.6f, 2.5f);
            }
        }

        private void OnJump(Vector2 from, Vector2 to)
        {
            Spawn(from, VisualLibrary.Magenta, 0.2f, 1.4f, 0.5f, 2.5f);
            Spawn(to, VisualLibrary.Magenta, 1.4f, 0.2f, 0.5f, 2.5f);
            if (probe != null)
            {
                probe.ClearTrail();
            }
        }

        private void OnBurn(Vector2 at)
        {
            Spawn(at, VisualLibrary.Orange, 0.15f, 1.3f, 0.45f, 3f);
        }

        public void Spawn(Vector2 position, Color color, float fromSize, float toSize, float duration, float intensity)
        {
            if (root != null)
            {
                effects.Add(new FxRing(root, position, color, fromSize, toSize, duration, intensity));
            }
        }

        // ------------------------------------------------------------------ per frame

        private void LateUpdate()
        {
            MissionManager m = MissionManager.Instance;
            SpaceView view = SpaceView.Instance;
            if (root == null || m == null || view == null || m.World == null)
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

            Camera cam = CameraRig.Instance != null ? CameraRig.Instance.Camera : Camera.main;
            float time = Time.unscaledTime;

            // Light for planets: the first star (if any).
            int starIndex = -1;
            for (int i = 0; i < bodies.Count; i++)
            {
                if (bodies[i].Def.kind == BodyKind.Star)
                {
                    starIndex = i;
                    break;
                }
            }

            for (int i = 0; i < bodies.Count; i++)
            {
                bool selected = bodies[i].Def.playerPlaced && m.SelectedAnchor >= 0 &&
                                m.SelectedAnchor == i - (bodies.Count - m.Anchors.Count) && m.CanEditPlan;
                bodies[i].Update(view, cam, starIndex >= 0 && starIndex != i ? bodies[starIndex].Center : (Vector3?)null, selected, time);
            }

            uint collected = 0;
            if (m.State == MissionState.Flying)
            {
                collected = m.Flight.beacons;
            }
            else if (m.State == MissionState.Result && m.HasResult)
            {
                collected = m.LastResult.beacons;
            }
            uint predicted = m.State == MissionState.Aiming && TrajectoryPreview.Instance != null ? TrajectoryPreview.Instance.PredictedBeacons : 0u;
            for (int i = 0; i < beacons.Count; i++)
            {
                beacons[i].Update(cam, (collected & (1u << i)) != 0, (predicted & (1u << i)) != 0, time);
            }
            for (int i = 0; i < wormholes.Count; i++)
            {
                wormholes[i].Update(time);
            }
            station.Update(view.StationPosition, time);
            pad.Update(m, time);
            probe.Update(view, cam);

            for (int i = effects.Count - 1; i >= 0; i--)
            {
                if (!effects[i].Update(Time.unscaledDeltaTime))
                {
                    effects.RemoveAt(i);
                }
            }
        }

        // ------------------------------------------------------------------ shared helpers

        internal static void CircleOnSurface(LineRenderer line, Vector3[] buffer, Vector2 center, float radius, float lift)
        {
            int n = buffer.Length;
            for (int i = 0; i < n; i++)
            {
                float a = (Mathf.PI * 2f * i) / n;
                buffer[i] = GravityFieldSurface.ToSurface(new Vector2(center.x + Mathf.Cos(a) * radius, center.y + Mathf.Sin(a) * radius), lift);
            }
            line.positionCount = n;
            line.SetPositions(buffer);
        }

        internal static void Billboard(Transform t, Vector3 center, float behind, float size, Camera cam)
        {
            if (cam == null)
            {
                return;
            }
            Vector3 toCam = (cam.transform.position - center).normalized;
            t.position = center - toCam * behind;
            t.rotation = Quaternion.LookRotation(-toCam, cam.transform.up);
            t.localScale = Vector3.one * size;
        }
    }

    // ====================================================================== bodies

    internal sealed class BodyView
    {
        private const int OrbitSegments = 96;

        public readonly BodyDef Def;
        private readonly int index;
        private readonly Transform go;
        private readonly Transform sphere;
        private readonly Transform halo;
        private readonly Transform ground;
        private readonly Material material;
        private readonly Material groundMaterial;
        private readonly LineRenderer orbit;
        private readonly Material orbitMaterial;
        private readonly LineRenderer selection;
        private readonly Vector3[] orbitPoints = new Vector3[OrbitSegments];
        private readonly Vector3[] selectionPoints = new Vector3[48];
        private readonly float lift;
        private readonly float spinSpeed;
        private float spin;

        public Vector3 Center { get; private set; }

        public BodyView(Transform parent, BodyDef def, int index)
        {
            Def = def;
            this.index = index;
            go = new GameObject(def.name + " #" + index).transform;
            go.SetParent(parent, false);

            Mesh mesh = VisualLibrary.SphereMesh;
            Color glowColor;
            float haloSize = 0f;
            float groundSize;
            float groundIntensity;
            switch (def.kind)
            {
                case BodyKind.Star:
                    material = VisualLibrary.EnergySphere(new Color(1f, 0.92f, 0.75f), new Color(1f, 0.55f, 0.15f), 1.15f, 2.3f, 0.4f);
                    glowColor = new Color(1f, 0.6f, 0.2f);
                    haloSize = def.radius * 6f;
                    groundSize = def.radius * 8f;
                    groundIntensity = 0.35f;
                    lift = def.radius * 0.5f;
                    break;
                case BodyKind.WhiteHole:
                    material = VisualLibrary.EnergySphere(Color.white, VisualLibrary.Violet, 1.8f, 3.2f, 1f);
                    glowColor = VisualLibrary.Violet;
                    haloSize = def.radius * 6f;
                    groundSize = def.radius * 7f;
                    groundIntensity = 0.5f;
                    lift = def.radius * 1.0f;
                    break;
                case BodyKind.BlackHole:
                    material = VisualLibrary.EnergySphere(Color.black, VisualLibrary.Magenta, 0f, 3f, 0f);
                    glowColor = VisualLibrary.Magenta;
                    haloSize = def.radius * 5f;
                    groundSize = def.radius * 6f;
                    groundIntensity = 0.6f;
                    lift = def.radius * 0.5f;
                    break;
                case BodyKind.Anchor:
                    material = VisualLibrary.EnergySphere(new Color(0.75f, 1f, 1f), VisualLibrary.Cyan, 1.5f, 3f, 1f);
                    glowColor = VisualLibrary.Cyan;
                    haloSize = 1.4f;
                    groundSize = 2.2f;
                    groundIntensity = 0.45f;
                    lift = def.radius * 1.2f;
                    break;
                case BodyKind.Asteroid:
                    float shade = 0.75f + 0.25f * Mathf.Repeat(index * 0.37f, 1f);
                    material = VisualLibrary.Planet(new Color(0.3f, 0.29f, 0.28f) * shade, new Color(0.52f, 0.49f, 0.45f) * shade,
                        new Color(0.25f, 0.5f, 0.65f), index * 1.7f, 2f, 0.06f);
                    mesh = VisualLibrary.RockMesh(index);
                    glowColor = VisualLibrary.Cyan;
                    groundSize = 0f;
                    groundIntensity = 0f;
                    lift = def.radius * 0.85f;
                    break;
                default:
                    Color a;
                    Color b;
                    Color atmo;
                    Palette(def, out a, out b, out atmo);
                    material = VisualLibrary.Planet(a, b, atmo, index * 3.1f, def.kind == BodyKind.Moon ? 2f : 5f, 0f);
                    glowColor = atmo;
                    groundSize = def.radius * 4f;
                    groundIntensity = 0.22f;
                    lift = def.radius * 0.6f;
                    break;
            }

            sphere = VisualLibrary.CreateMeshObject("Body", go, mesh, material).transform;
            sphere.localScale = Vector3.one * (def.radius * 2f);
            spinSpeed = def.kind == BodyKind.Asteroid ? 15f + 20f * Mathf.Repeat(index * 0.61f, 1f) : 6f;

            if (haloSize > 0f)
            {
                halo = VisualLibrary.CreateMeshObject("Halo", go, VisualLibrary.QuadMesh,
                    VisualLibrary.AdditiveRadial(glowColor, def.kind == BodyKind.Star ? 0.5f : 0.55f, 2.8f, 0f)).transform;
                halo.localScale = Vector3.one * haloSize;
            }
            if (groundSize > 0f)
            {
                groundMaterial = VisualLibrary.AdditiveRadial(glowColor, groundIntensity, 1.6f, def.kind == BodyKind.WhiteHole ? 0.6f : 0f);
                ground = VisualLibrary.CreateMeshObject("Glow", go, VisualLibrary.QuadMesh, groundMaterial).transform;
                ground.localScale = Vector3.one * groundSize;
            }
            if (def.motion.IsOrbit)
            {
                orbitMaterial = VisualLibrary.DashedLine(new Color(0.55f, 0.85f, 1f, 0.45f), 0.8f, 0.45f, 0.2f);
                orbit = VisualLibrary.CreateLine("Orbit", go, orbitMaterial, 0.035f, true);
                orbit.textureMode = LineTextureMode.Stretch;
                orbitMaterial.SetFloat("_DashCount", Mathf.Max(12f, Mathf.PI * 2f * def.motion.orbitRadius / 0.3f));
            }
            if (def.playerPlaced)
            {
                selection = VisualLibrary.CreateLine("Selection", go,
                    VisualLibrary.DashedLine(def.mu < 0f ? VisualLibrary.Violet : VisualLibrary.Cyan, 1.4f, 0.55f, 0.8f), 0.04f, true);
                selection.textureMode = LineTextureMode.Stretch;
                selection.sharedMaterial.SetFloat("_DashCount", 16f);
            }
        }

        private static void Palette(BodyDef def, out Color a, out Color b, out Color atmo)
        {
            string n = def.name ?? "";
            if (def.kind == BodyKind.Moon || n == "Luna")
            {
                a = new Color(0.42f, 0.42f, 0.46f);
                b = new Color(0.7f, 0.7f, 0.72f);
                atmo = new Color(0.4f, 0.5f, 0.6f);
            }
            else if (n == "Ares")
            {
                a = new Color(0.6f, 0.2f, 0.1f);
                b = new Color(0.95f, 0.55f, 0.3f);
                atmo = new Color(1.2f, 0.5f, 0.3f);
            }
            else if (n == "Zeus")
            {
                a = new Color(0.72f, 0.56f, 0.4f);
                b = new Color(0.95f, 0.86f, 0.7f);
                atmo = new Color(1f, 0.8f, 0.5f);
            }
            else
            {
                a = new Color(0.12f, 0.3f, 0.72f);
                b = new Color(0.25f, 0.62f, 0.45f);
                atmo = new Color(0.35f, 0.75f, 1.4f);
            }
        }

        public void Update(SpaceView view, Camera cam, Vector3? lightFrom, bool selected, float time)
        {
            Vector2 p = view.BodyPosition(index);
            Center = GravityFieldSurface.ToSurface(p, lift);
            sphere.position = Center;
            spin += spinSpeed * Time.deltaTime;
            sphere.rotation = Quaternion.Euler(20f + index * 13f, spin, index * 29f);

            if (material.HasProperty("_LightDir"))
            {
                Vector3 l = lightFrom.HasValue ? (lightFrom.Value - Center).normalized : new Vector3(-0.4f, 0.5f, -0.75f);
                material.SetVector("_LightDir", new Vector4(l.x, l.y, l.z, 0f));
            }

            if (halo != null)
            {
                float pulse = Def.kind == BodyKind.Star ? 1f + 0.04f * Mathf.Sin(time * 2.1f + index) : 1f;
                SpaceVisuals.Billboard(halo, Center, Def.radius * 1.05f, HaloSize() * pulse, cam);
            }
            if (ground != null)
            {
                ground.position = GravityFieldSurface.ToSurface(p, 0.02f);
                ground.rotation = GravityFieldSurface.SurfaceRotation(p);
                if (Def.kind == BodyKind.WhiteHole)
                {
                    float k = Mathf.Repeat(time * 0.6f, 1f);
                    ground.localScale = Vector3.one * (Def.radius * (2f + 6f * k));
                    groundMaterial.SetFloat("_Intensity", 0.6f * (1f - k));
                }
            }
            if (orbit != null)
            {
                Vector2 c = Def.motion.aroundBody ? view.BodyPosition(Def.motion.body) : Def.motion.position;
                SpaceVisuals.CircleOnSurface(orbit, orbitPoints, c, Def.motion.orbitRadius, 0.03f);
            }
            if (selection != null)
            {
                if (selection.enabled != selected)
                {
                    selection.enabled = selected;
                }
                if (selected)
                {
                    SpaceVisuals.CircleOnSurface(selection, selectionPoints, p, Mathf.Max(0.5f, Def.radius + 0.35f), 0.05f);
                }
            }
        }

        private float HaloSize()
        {
            switch (Def.kind)
            {
                case BodyKind.Star: return Def.radius * 6f;
                case BodyKind.WhiteHole: return Def.radius * 6f;
                case BodyKind.BlackHole: return Def.radius * 5f;
                default: return 1.4f;
            }
        }
    }

    // ====================================================================== beacons

    internal sealed class BeaconView
    {
        private readonly Transform go;
        private readonly Transform gem;
        private readonly Transform halo;
        private readonly Transform ring;
        private readonly Material haloMaterial;
        private readonly Material ringMaterial;
        private readonly float phase;
        private float visibility = 1f;

        public Vector2 Position { get; private set; }

        public BeaconView(Transform parent, BeaconDef def, int index)
        {
            Position = def.position;
            phase = index * 1.3f;
            go = new GameObject("Beacon " + index).transform;
            go.SetParent(parent, false);
            gem = VisualLibrary.CreateMeshObject("Gem", go, VisualLibrary.Octahedron,
                VisualLibrary.EnergySphere(new Color(1f, 0.95f, 0.7f), VisualLibrary.Gold, 1.6f, 2.6f, 0f)).transform;
            haloMaterial = VisualLibrary.AdditiveRadial(VisualLibrary.Gold, 0.5f, 2.6f, 0f);
            halo = VisualLibrary.CreateMeshObject("Halo", go, VisualLibrary.QuadMesh, haloMaterial).transform;
            ringMaterial = VisualLibrary.AdditiveRadial(VisualLibrary.Gold, 0f, 1.5f, 1f);
            ring = VisualLibrary.CreateMeshObject("Ring", go, VisualLibrary.QuadMesh, ringMaterial).transform;
        }

        public void Update(Camera cam, bool collected, bool predicted, float time)
        {
            visibility = Mathf.MoveTowards(visibility, collected ? 0f : 1f, Time.unscaledDeltaTime * 4f);
            bool show = visibility > 0.01f;
            if (go.gameObject.activeSelf != show)
            {
                go.gameObject.SetActive(show);
            }
            if (!show)
            {
                return;
            }
            float bob = 0.06f * Mathf.Sin(time * 2f + phase);
            Vector3 c = GravityFieldSurface.ToSurface(Position, 0.32f + bob);
            gem.position = c;
            gem.rotation = Quaternion.Euler(0f, time * 90f + phase * 40f, 0f) * Quaternion.Euler(90f, 0f, 0f);
            gem.localScale = Vector3.one * (0.32f * visibility);
            SpaceVisuals.Billboard(halo, c, 0.18f, 1.1f * visibility, cam);
            haloMaterial.SetFloat("_Intensity", predicted ? 0.95f : 0.45f);

            ring.position = GravityFieldSurface.ToSurface(Position, 0.02f);
            ring.rotation = GravityFieldSurface.SurfaceRotation(Position);
            float k = Mathf.Repeat(time * 0.8f + phase, 1f);
            ring.localScale = Vector3.one * (predicted ? 0.7f + 0.5f * k : 0.75f);
            ringMaterial.SetFloat("_Intensity", predicted ? 1.4f * (1f - k) : 0.35f);
        }
    }

    // ====================================================================== station

    internal sealed class StationView
    {
        private const int Segments = 64;
        private static readonly float[] RingScales = { 1f, 0.7f, 0.42f };

        private readonly StationDef def;
        private readonly LineRenderer[] rings = new LineRenderer[3];
        private readonly LineRenderer limitRing;
        private readonly Vector3[] points = new Vector3[Segments];
        private readonly Transform disc;
        private readonly Material discMaterial;
        private readonly Transform pillar;
        private readonly Material pillarMaterial;
        private float flash;

        public StationView(Transform parent, StationDef def)
        {
            this.def = def;
            Transform go = new GameObject("Station").transform;
            go.SetParent(parent, false);
            Color c = VisualLibrary.Green;
            for (int i = 0; i < rings.Length; i++)
            {
                rings[i] = VisualLibrary.CreateLine("Ring" + i, go, VisualLibrary.AdditiveVertexColor(c, 1.9f - i * 0.4f), 0.06f - i * 0.012f, true);
            }
            if (def.maxDockSpeed > 0f)
            {
                Material m = VisualLibrary.DashedLine(VisualLibrary.Gold, 1.2f, 0.5f, -0.6f);
                limitRing = VisualLibrary.CreateLine("SpeedLimit", go, m, 0.045f, true);
                limitRing.textureMode = LineTextureMode.Stretch;
                m.SetFloat("_DashCount", 22f);
            }
            discMaterial = VisualLibrary.AdditiveRadial(c, 0.5f, 1.4f, 0.35f);
            disc = VisualLibrary.CreateMeshObject("Disc", go, VisualLibrary.QuadMesh, discMaterial).transform;
            pillarMaterial = VisualLibrary.AdditiveVertexColor(c, 1f);
            pillar = VisualLibrary.CreateMeshObject("Pillar", go, BuildPillar(), pillarMaterial).transform;
        }

        public void Flash()
        {
            flash = 1f;
        }

        private static Mesh BuildPillar()
        {
            const int n = 32;
            Vector3[] v = new Vector3[(n + 1) * 2];
            Color32[] c = new Color32[v.Length];
            int[] t = new int[n * 6];
            for (int i = 0; i <= n; i++)
            {
                float a = (Mathf.PI * 2f * i) / n;
                v[i * 2] = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                v[i * 2 + 1] = new Vector3(Mathf.Cos(a), Mathf.Sin(a), -1f);
                c[i * 2] = new Color32(255, 255, 255, 70);
                c[i * 2 + 1] = new Color32(255, 255, 255, 0);
            }
            for (int i = 0, k = 0; i < n; i++)
            {
                int a = i * 2;
                t[k++] = a; t[k++] = a + 2; t[k++] = a + 1;
                t[k++] = a + 1; t[k++] = a + 2; t[k++] = a + 3;
            }
            Mesh m = new Mesh();
            m.name = "GRAVITO Pillar";
            m.vertices = v;
            m.colors32 = c;
            m.triangles = t;
            m.RecalculateBounds();
            return m;
        }

        public void Update(Vector2 center, float time)
        {
            flash = Mathf.MoveTowards(flash, 0f, Time.unscaledDeltaTime * 1.2f);
            float r = def.radius;
            for (int ri = 0; ri < rings.Length; ri++)
            {
                float phase = Mathf.Repeat(time * 0.6f - ri * 0.33f, 1f);
                SpaceVisuals.CircleOnSurface(rings[ri], points, center, r * RingScales[ri] * (0.94f + 0.06f * phase), 0.03f);
                Color col = new Color(1f, 1f, 1f, Mathf.Clamp01(0.55f + 0.45f * (1f - phase) + flash));
                rings[ri].startColor = col;
                rings[ri].endColor = col;
            }
            if (limitRing != null)
            {
                SpaceVisuals.CircleOnSurface(limitRing, points, center, r * 1.4f, 0.03f);
            }
            disc.position = GravityFieldSurface.ToSurface(center, 0.02f);
            disc.rotation = GravityFieldSurface.SurfaceRotation(center);
            disc.localScale = Vector3.one * (r * 2.8f);
            discMaterial.SetFloat("_Intensity", 0.5f + flash * 1.5f);
            pillar.position = GravityFieldSurface.ToSurface(center, 0f);
            pillar.rotation = Quaternion.identity;
            pillar.localScale = new Vector3(r * 0.85f, r * 0.85f, 2.4f * (1f + flash * 0.4f));
            pillarMaterial.SetFloat("_Intensity", 0.9f + 0.15f * Mathf.Sin(time * 2f) + flash * 2f);
        }
    }

    // ====================================================================== wormholes

    internal sealed class WormholeView
    {
        private readonly WormholeDef def;
        private readonly Transform[] outer = new Transform[2];
        private readonly Transform[] inner = new Transform[2];
        private readonly Material[] innerMaterials = new Material[2];

        public WormholeView(Transform parent, WormholeDef def)
        {
            this.def = def;
            Transform go = new GameObject("Wormhole").transform;
            go.SetParent(parent, false);
            for (int i = 0; i < 2; i++)
            {
                outer[i] = VisualLibrary.CreateMeshObject("Mouth" + i, go, VisualLibrary.QuadMesh,
                    VisualLibrary.AdditiveRadial(VisualLibrary.Magenta, 1.1f, 1.2f, 0.85f)).transform;
                innerMaterials[i] = VisualLibrary.AdditiveRadial(new Color(0.6f, 0.35f, 1f), 0.9f, 1.2f, 1f);
                inner[i] = VisualLibrary.CreateMeshObject("Swirl" + i, go, VisualLibrary.QuadMesh, innerMaterials[i]).transform;
            }
        }

        public void Update(float time)
        {
            for (int i = 0; i < 2; i++)
            {
                Vector2 c = i == 0 ? def.a : def.b;
                Quaternion rot = GravityFieldSurface.SurfaceRotation(c);
                outer[i].position = GravityFieldSurface.ToSurface(c, 0.03f);
                outer[i].rotation = rot;
                outer[i].localScale = Vector3.one * (def.radius * 2.4f);
                // Rings flow inward on mouth A and outward on mouth B.
                float k = Mathf.Repeat(time * 0.9f, 1f);
                float s = i == 0 ? 1f - k : k;
                inner[i].position = GravityFieldSurface.ToSurface(c, 0.04f);
                inner[i].rotation = rot;
                inner[i].localScale = Vector3.one * (def.radius * (0.4f + 1.8f * s));
                innerMaterials[i].SetFloat("_Intensity", 1.2f * Mathf.Sin(s * Mathf.PI));
            }
        }
    }

    // ====================================================================== launch pad

    internal sealed class PadView
    {
        private readonly LaunchDef def;
        private readonly Transform baseRing;
        private readonly LineRenderer arrow;
        private readonly LineRenderer head;
        private readonly LineRenderer powerCircle;
        private readonly Vector3[] circle = new Vector3[72];
        private readonly Vector3[] headPoints = new Vector3[3];
        private readonly Transform root;

        public PadView(Transform parent, LaunchDef def)
        {
            this.def = def;
            root = new GameObject("LaunchPad").transform;
            root.SetParent(parent, false);
            baseRing = VisualLibrary.CreateMeshObject("Base", root, VisualLibrary.QuadMesh,
                VisualLibrary.AdditiveRadial(VisualLibrary.Cyan, 0.9f, 1.2f, 0.7f)).transform;
            Material arrowMat = VisualLibrary.AdditiveVertexColor(new Color(0.6f, 1f, 1f), 2f);
            arrow = VisualLibrary.CreateLine("AimArrow", root, arrowMat, 0.07f, false);
            arrow.positionCount = 2;
            head = VisualLibrary.CreateLine("AimHead", root, arrowMat, 0.07f, false);
            head.positionCount = 3;
            Material circleMat = VisualLibrary.DashedLine(new Color(0.5f, 0.9f, 1f, 0.35f), 0.7f, 0.35f, 0f);
            powerCircle = VisualLibrary.CreateLine("PowerRange", root, circleMat, 0.025f, true);
            powerCircle.textureMode = LineTextureMode.Stretch;
            circleMat.SetFloat("_DashCount", 40f);
        }

        public void Update(MissionManager m, float time)
        {
            Vector2 p = def.position;
            baseRing.position = GravityFieldSurface.ToSurface(p, 0.02f);
            baseRing.rotation = GravityFieldSurface.SurfaceRotation(p);
            baseRing.localScale = Vector3.one * (0.9f + 0.05f * Mathf.Sin(time * 3f));

            bool aiming = m.State == MissionState.Aiming || (m.State == MissionState.Result && !m.LastDocked);
            if (arrow.enabled != aiming)
            {
                arrow.enabled = aiming;
                head.enabled = aiming;
                powerCircle.enabled = aiming;
            }
            if (!aiming)
            {
                return;
            }
            Vector2 dir = FlightSim.Direction(m.Plan.angleDeg);
            float len = 0.45f + m.Power * (def.aimRadius - 0.45f);
            Vector2 tip = p + dir * len;
            arrow.SetPosition(0, GravityFieldSurface.ToSurface(p + dir * 0.3f, 0.08f));
            arrow.SetPosition(1, GravityFieldSurface.ToSurface(tip, 0.08f));
            Vector2 side = new Vector2(-dir.y, dir.x) * 0.18f;
            headPoints[0] = GravityFieldSurface.ToSurface(tip - dir * 0.28f + side, 0.08f);
            headPoints[1] = GravityFieldSurface.ToSurface(tip, 0.08f);
            headPoints[2] = GravityFieldSurface.ToSurface(tip - dir * 0.28f - side, 0.08f);
            head.SetPositions(headPoints);
            SpaceVisuals.CircleOnSurface(powerCircle, circle, p, def.aimRadius, 0.03f);
        }
    }

    // ====================================================================== probe

    internal sealed class ProbeView
    {
        private readonly Transform root;
        private readonly Transform orb;
        private readonly Transform halo;
        private readonly TrailRenderer trail;
        private readonly float radius;

        public ProbeView(Transform parent, float radius)
        {
            this.radius = radius;
            root = new GameObject("Probe").transform;
            root.SetParent(parent, false);
            orb = VisualLibrary.CreateMeshObject("Orb", root, VisualLibrary.SphereMesh,
                VisualLibrary.EnergySphere(Color.white, VisualLibrary.Cyan, 1.8f, 2.6f, 0f)).transform;
            orb.localScale = Vector3.one * (radius * 2.2f);
            halo = VisualLibrary.CreateMeshObject("Halo", root, VisualLibrary.QuadMesh,
                VisualLibrary.AdditiveRadial(VisualLibrary.Cyan, 0.6f, 2.5f, 0f)).transform;

            trail = orb.gameObject.AddComponent<TrailRenderer>();
            trail.sharedMaterial = VisualLibrary.AdditiveVertexColor(Color.white, 1.6f);
            trail.time = 1.2f;
            trail.minVertexDistance = 0.04f;
            trail.widthMultiplier = 0.14f;
            trail.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
            trail.numCapVertices = 2;
            trail.alignment = LineAlignment.View;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.receiveShadows = false;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(new Color(0.85f, 1f, 1f), 0f), new GradientColorKey(VisualLibrary.Cyan, 0.35f), new GradientColorKey(new Color(0.1f, 0.5f, 1f), 1f) },
                new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0.45f, 0.4f), new GradientAlphaKey(0f, 1f) });
            trail.colorGradient = g;
        }

        public void ClearTrail()
        {
            trail.Clear();
        }

        public void Update(SpaceView view, Camera cam)
        {
            bool show = view.ProbeVisible;
            if (root.gameObject.activeSelf != show)
            {
                root.gameObject.SetActive(show);
            }
            if (!show)
            {
                return;
            }
            trail.emitting = view.ProbeFlying;
            Vector3 c = GravityFieldSurface.ToSurface(view.ProbePosition, radius * 1.2f);
            orb.position = c;
            SpaceVisuals.Billboard(halo, c, radius, radius * 9f, cam);
        }
    }

    // ====================================================================== effects

    internal sealed class FxRing
    {
        private readonly Transform t;
        private readonly Material material;
        private readonly Vector2 position;
        private readonly float fromSize;
        private readonly float toSize;
        private readonly float duration;
        private readonly float intensity;
        private float age;

        public FxRing(Transform parent, Vector2 position, Color color, float fromSize, float toSize, float duration, float intensity)
        {
            this.position = position;
            this.fromSize = fromSize;
            this.toSize = toSize;
            this.duration = Mathf.Max(0.05f, duration);
            this.intensity = intensity;
            material = VisualLibrary.AdditiveRadial(color, intensity, 1.3f, 0.85f);
            t = VisualLibrary.CreateMeshObject("Fx", parent, VisualLibrary.QuadMesh, material).transform;
            Update(0f);
        }

        /// <summary>Returns false (and destroys itself) when finished.</summary>
        public bool Update(float dt)
        {
            age += dt;
            float k = Mathf.Clamp01(age / duration);
            if (k >= 1f)
            {
                Object.Destroy(t.gameObject);
                Object.Destroy(material);
                return false;
            }
            float e = 1f - (1f - k) * (1f - k);
            t.position = GravityFieldSurface.ToSurface(position, 0.05f);
            t.rotation = GravityFieldSurface.SurfaceRotation(position);
            t.localScale = Vector3.one * Mathf.Lerp(fromSize, toSize, e);
            material.SetFloat("_Intensity", intensity * (1f - k));
            return true;
        }
    }
}
