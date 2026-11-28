using UnityEngine;
using UnityEngine.EventSystems;

namespace Gravito
{
    /// <summary>
    /// Mouse / touch input for PC and mobile.
    /// - Every screen position becomes a plane point via CameraRig.ScreenToPlane (ray ∩ Z = 0).
    /// - Gestures that start on UI never reach the game world.
    /// - Pressing an existing source selects it and drags it (any mode).
    /// - Otherwise: Drop mode spawns a ball, Gravity / Anti mode creates a source and drags it.
    /// </summary>
    [DefaultExecutionOrder(-60)]
    public class InputController : MonoBehaviour
    {
        [Tooltip("Pick radius around a source orb, in dp (1 dp = 1 px at 160 dpi).")]
        [SerializeField] private float pickRadiusDp = 40f;

        [Tooltip("Lift used to locate source orbs on screen for picking.")]
        [SerializeField] private float orbLift = 0.3f;

        private bool pointerActive;
        private bool pointerBlocked;
        private int pointerId = -1;
        private GravitySource dragging;
        private Vector2 dragOffset;

        public bool IsDragging { get { return dragging != null; } }

        private void Update()
        {
            CameraRig rig = CameraRig.Instance;
            GameManager game = GameManager.Instance;
            if (rig == null || game == null)
            {
                return;
            }

            HandleKeyboard(game);

            if (Input.touchCount > 0)
            {
                HandleTouches(rig, game);
            }
            else
            {
                HandleMouse(rig, game);
            }
        }

        private void HandleKeyboard(GameManager game)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1)) game.SetMode(InteractionMode.Drop);
            if (Input.GetKeyDown(KeyCode.Alpha2)) game.SetMode(InteractionMode.Gravity);
            if (Input.GetKeyDown(KeyCode.Alpha3)) game.SetMode(InteractionMode.Anti);
            if (Input.GetKeyDown(KeyCode.Space)) game.TogglePause();
            if (Input.GetKeyDown(KeyCode.R)) game.ResetStage();
            if (Input.GetKeyDown(KeyCode.Delete) || Input.GetKeyDown(KeyCode.Backspace)) game.RemoveSelected();
        }

        private void HandleMouse(CameraRig rig, GameManager game)
        {
            Vector2 screen = Input.mousePosition;
            if (Input.GetMouseButtonDown(0))
            {
                PointerDown(rig, game, screen, -1);
            }
            else if (pointerActive && Input.GetMouseButton(0))
            {
                PointerDrag(rig, game, screen);
            }
            else if (pointerActive && Input.GetMouseButtonUp(0))
            {
                PointerUp();
            }
            else if (!pointerActive && Input.mousePresent)
            {
                Hover(rig, game, screen);
            }
        }

        private void HandleTouches(CameraRig rig, GameManager game)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                if (!pointerActive && t.phase == TouchPhase.Began)
                {
                    PointerDown(rig, game, t.position, t.fingerId);
                }
                else if (pointerActive && t.fingerId == pointerId)
                {
                    if (t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary)
                    {
                        PointerDrag(rig, game, t.position);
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

        private void PointerDown(CameraRig rig, GameManager game, Vector2 screen, int id)
        {
            pointerActive = true;
            pointerId = id;
            dragging = null;
            pointerBlocked = IsOverUI(id);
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

            GravitySource picked = PickSource(rig, screen);
            if (picked != null)
            {
                game.Select(picked);
                if (!picked.Locked)
                {
                    dragging = picked;
                    dragOffset = picked.Position - world;
                }
                return;
            }

            switch (game.Mode)
            {
                case InteractionMode.Drop:
                    game.Select(null);
                    game.DropBall(world);
                    UpdateAim(game, world);
                    break;
                case InteractionMode.Gravity:
                case InteractionMode.Anti:
                    Polarity polarity = game.Mode == InteractionMode.Gravity ? Polarity.Gravity : Polarity.AntiGravity;
                    GravitySource created = game.CreateSource(polarity, world);
                    if (created != null)
                    {
                        dragging = created;
                        dragOffset = Vector2.zero;
                    }
                    else
                    {
                        game.Select(null);
                    }
                    break;
            }
        }

        private void PointerDrag(CameraRig rig, GameManager game, Vector2 screen)
        {
            if (pointerBlocked || dragging == null)
            {
                return;
            }
            Vector2 world;
            if (rig.ScreenToPlane(screen, out world))
            {
                game.MoveSource(dragging, world + dragOffset);
            }
        }

        private void PointerUp()
        {
            pointerActive = false;
            pointerBlocked = false;
            pointerId = -1;
            dragging = null;
        }

        private void Hover(CameraRig rig, GameManager game, Vector2 screen)
        {
            if (game.Mode != InteractionMode.Drop || IsOverUI(-1))
            {
                return;
            }
            if (screen.x < 0f || screen.y < 0f || screen.x > Screen.width || screen.y > Screen.height)
            {
                return;
            }
            Vector2 world;
            if (rig.ScreenToPlane(screen, out world))
            {
                UpdateAim(game, world);
            }
        }

        private static void UpdateAim(GameManager game, Vector2 world)
        {
            StageManager stage = StageManager.Instance;
            game.AimPoint = stage != null ? stage.ResolveDropPoint(world) : world;
        }

        /// <summary>Nearest source whose on-screen orb is within the pick radius.</summary>
        private GravitySource PickSource(CameraRig rig, Vector2 screen)
        {
            float dpScale = Screen.dpi > 0f ? Screen.dpi / 160f : 1f;
            float radiusPx = Mathf.Max(pickRadiusDp * dpScale, 24f);
            float best = radiusPx * radiusPx;
            GravitySource result = null;

            var sources = GravityManager.Sources;
            for (int i = 0; i < sources.Count; i++)
            {
                Vector3 orb = GravityFieldSurface.ToSurface(sources[i].Position, orbLift);
                Vector3 sp = rig.Camera.WorldToScreenPoint(orb);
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
                    result = sources[i];
                }
            }
            return result;
        }
    }
}
