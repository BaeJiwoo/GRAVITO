using Gravito.Sim;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Gravito
{
    /// <summary>
    /// Mouse / touch / keyboard input for missions. Screen points become plane points through
    /// CameraRig.ScreenToPlane (camera ray ∩ Z = 0). Gestures that start on UI never reach the world.
    ///
    /// Press priority: burn node → player mass → current tool (aim / place anchor / place burn node).
    /// </summary>
    [DefaultExecutionOrder(-60)]
    public class MissionInput : MonoBehaviour
    {
        [Tooltip("Pick radius for masses and the burn node, in dp (1 dp = 1 px at 160 dpi).")]
        [SerializeField] private float pickRadiusDp = 38f;

        [Tooltip("How far from the predicted path a press may be to place the burn node, in dp.")]
        [SerializeField] private float pathPickDp = 60f;

        private enum Drag
        {
            None,
            Aim,
            Anchor,
            Node
        }

        private bool pointerActive;
        private bool pointerBlocked;
        private int pointerId = -1;
        private Drag drag;
        private int dragAnchor = -1;
        private Vector2 dragOffset;

        private float DpScale
        {
            get { return Screen.dpi > 0f ? Screen.dpi / 160f : 1f; }
        }

        private void Update()
        {
            MissionManager m = MissionManager.Instance;
            CameraRig rig = CameraRig.Instance;
            if (m == null || rig == null || m.Stage == null)
            {
                return;
            }
            if (Input.GetKeyDown(KeyCode.P) || (m.Paused && Input.GetKeyDown(KeyCode.Escape)))
            {
                if (MissionHUD.Instance != null) MissionHUD.Instance.TogglePauseMenu();
                PointerUp();
                return;
            }
            if (m.Paused)
            {
                if (pointerActive) PointerUp();
                return;
            }
            HandleKeyboard(m);
            if (Input.touchCount > 0)
            {
                HandleTouches(m, rig);
            }
            else
            {
                HandleMouse(m, rig);
            }
        }

        // ------------------------------------------------------------------ keyboard

        private static void HandleKeyboard(MissionManager m)
        {
            bool fine = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ||
                (MissionHUD.Instance != null && MissionHUD.Instance.FineMode);
            float angleStep = fine ? 0.1f : 0.5f;
            float powerStep = fine ? 0.002f : 0.01f;

            if (Input.GetKeyDown(KeyCode.LeftArrow)) m.NudgeAngle(angleStep);
            if (Input.GetKeyDown(KeyCode.RightArrow)) m.NudgeAngle(-angleStep);
            if (Input.GetKeyDown(KeyCode.UpArrow)) m.NudgePower(powerStep);
            if (Input.GetKeyDown(KeyCode.DownArrow)) m.NudgePower(-powerStep);
            if (m.Stage.timingWindow)
            {
                if (Input.GetKeyDown(KeyCode.Comma)) m.SetLaunchTime((float)m.Plan.launchTime - (fine ? 0.02f : 0.1f));
                if (Input.GetKeyDown(KeyCode.Period)) m.SetLaunchTime((float)m.Plan.launchTime + (fine ? 0.02f : 0.1f));
            }

            if (Input.GetKeyDown(KeyCode.Alpha1)) m.SetMode(ToolMode.Aim);
            if (Input.GetKeyDown(KeyCode.Alpha2)) m.SetMode(m.Stage.isSandbox ? ToolMode.Anchor : (m.Stage.anchors > 0 ? ToolMode.Anchor : ToolMode.Burn));
            if (Input.GetKeyDown(KeyCode.Alpha3)) m.SetMode(m.Stage.isSandbox ? ToolMode.Push : ToolMode.Burn);

            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
            {
                switch (m.State)
                {
                    case MissionState.Briefing: m.BeginAiming(); break;
                    case MissionState.Aiming: m.Launch(); break;
                    case MissionState.Result: m.Retry(); break;
                }
            }
            if (Input.GetKeyDown(KeyCode.Escape) && m.State == MissionState.Flying) m.Abort();
            if (Input.GetKeyDown(KeyCode.F) && m.State == MissionState.Flying) m.FastForward = !m.FastForward;
            if (Input.GetKeyDown(KeyCode.Delete) || Input.GetKeyDown(KeyCode.Backspace)) m.RemoveSelected();
            if (Input.GetKeyDown(KeyCode.N) && m.LastDocked && m.State == MissionState.Result)
            {
                if (MissionHUD.Instance != null) MissionHUD.Instance.AdvanceFromResult();
                else m.LoadNext();
            }
        }

        // ------------------------------------------------------------------ pointer plumbing

        private void HandleMouse(MissionManager m, CameraRig rig)
        {
            Vector2 screen = Input.mousePosition;
            if (Input.GetMouseButtonDown(0))
            {
                PointerDown(m, rig, screen, -1);
            }
            else if (pointerActive && Input.GetMouseButton(0))
            {
                PointerMove(m, rig, screen);
            }
            else if (pointerActive && Input.GetMouseButtonUp(0))
            {
                PointerUp();
            }
        }

        private void HandleTouches(MissionManager m, CameraRig rig)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                if (!pointerActive && t.phase == TouchPhase.Began)
                {
                    PointerDown(m, rig, t.position, t.fingerId);
                }
                else if (pointerActive && t.fingerId == pointerId)
                {
                    if (t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary)
                    {
                        PointerMove(m, rig, t.position);
                    }
                    else if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                    {
                        PointerUp();
                    }
                }
            }
        }

        private static bool IsOverUI(int id)
        {
            EventSystem es = EventSystem.current;
            if (es == null)
            {
                return false;
            }
            return id < 0 ? es.IsPointerOverGameObject() : es.IsPointerOverGameObject(id);
        }

        // ------------------------------------------------------------------ gestures

        private void PointerDown(MissionManager m, CameraRig rig, Vector2 screen, int id)
        {
            pointerActive = true;
            pointerId = id;
            drag = Drag.None;
            dragAnchor = -1;
            pointerBlocked = IsOverUI(id) || !m.CanEditPlan;
            if (pointerBlocked)
            {
                return;
            }

            Vector2 world;
            if (!rig.ScreenToPlane(screen, out world))
            {
                pointerBlocked = true;
                return;
            }

            float pick = Mathf.Max(24f, pickRadiusDp * DpScale);
            TrajectoryPreview preview = TrajectoryPreview.Instance;

            // 1. Burn node.
            if (m.Plan.HasBurn && preview != null && preview.HasBurnNode &&
                ScreenDistance(rig, preview.BurnNodePosition, 0.08f, screen) < pick)
            {
                drag = Drag.Node;
                return;
            }

            // 2. Player-placed masses.
            int anchor = PickAnchor(m, rig, screen, pick);
            if (anchor >= 0)
            {
                m.SelectAnchor(anchor);
                drag = Drag.Anchor;
                dragAnchor = anchor;
                dragOffset = m.Anchors[anchor].motion.position - world;
                return;
            }

            // 3. Current tool.
            switch (m.Mode)
            {
                case ToolMode.Anchor:
                case ToolMode.Push:
                    int placed = m.PlaceAnchor(world, m.Mode == ToolMode.Push);
                    if (placed >= 0)
                    {
                        drag = Drag.Anchor;
                        dragAnchor = placed;
                        dragOffset = Vector2.zero;
                    }
                    break;
                case ToolMode.Burn:
                    if (TryPlaceNode(m, rig, screen))
                    {
                        drag = Drag.Node;
                    }
                    break;
                default:
                    m.SelectAnchor(-1);
                    m.AimAt(world);
                    drag = Drag.Aim;
                    break;
            }
        }

        private void PointerMove(MissionManager m, CameraRig rig, Vector2 screen)
        {
            if (pointerBlocked || drag == Drag.None)
            {
                return;
            }
            Vector2 world;
            switch (drag)
            {
                case Drag.Aim:
                    if (rig.ScreenToPlane(screen, out world))
                    {
                        m.AimAt(world);
                    }
                    break;
                case Drag.Anchor:
                    if (rig.ScreenToPlane(screen, out world))
                    {
                        m.MoveAnchor(dragAnchor, world + dragOffset);
                    }
                    break;
                case Drag.Node:
                    TryPlaceNode(m, rig, screen);
                    break;
            }
        }

        private void PointerUp()
        {
            pointerActive = false;
            pointerBlocked = false;
            pointerId = -1;
            drag = Drag.None;
            dragAnchor = -1;
        }

        private bool TryPlaceNode(MissionManager m, CameraRig rig, Vector2 screen)
        {
            TrajectoryPreview preview = TrajectoryPreview.Instance;
            if (preview == null || m.Stage.burns <= 0)
            {
                return false;
            }
            PathSample s;
            if (preview.NearestCoastSample(rig.Camera, screen, Mathf.Max(40f, pathPickDp * DpScale), out s))
            {
                m.SetBurnTime(s.flightTime);
                return true;
            }
            return false;
        }

        private static int PickAnchor(MissionManager m, CameraRig rig, Vector2 screen, float pick)
        {
            int best = -1;
            float bestD = pick;
            for (int i = 0; i < m.Anchors.Count; i++)
            {
                BodyDef a = m.Anchors[i];
                float d = ScreenDistance(rig, a.motion.position, a.radius * 1.2f, screen);
                if (d < bestD)
                {
                    bestD = d;
                    best = i;
                }
            }
            return best;
        }

        private static float ScreenDistance(CameraRig rig, Vector2 plane, float lift, Vector2 screen)
        {
            Vector3 sp = rig.Camera.WorldToScreenPoint(GravityFieldSurface.ToSurface(plane, lift));
            if (sp.z <= 0f)
            {
                return float.MaxValue;
            }
            float dx = sp.x - screen.x;
            float dy = sp.y - screen.y;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }
    }
}
