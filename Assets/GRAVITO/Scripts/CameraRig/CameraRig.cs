using UnityEngine;

namespace Gravito
{
    /// <summary>
    /// Fixed perspective camera looking down at the XY game plane at an oblique angle.
    /// Automatically fits the play area (Drop Zone to Goal) between the top HUD and the
    /// bottom control panel for any aspect ratio, and converts screen points to plane points.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Camera))]
    [DefaultExecutionOrder(-80)]
    public class CameraRig : MonoBehaviour
    {
        public static CameraRig Instance { get; private set; }

        /// <summary>Screen pixels covered by the top HUD (set by UIController).</summary>
        public static float ReservedTopPixels = -1f;

        /// <summary>Screen pixels covered by the bottom control panel (set by UIController).</summary>
        public static float ReservedBottomPixels = -1f;

        [Header("View")]
        [Tooltip("Angle between the view direction and the plane (degrees).")]
        [Range(25f, 80f)]
        [SerializeField] private float tiltAngle = 48f;

        [Range(20f, 90f)]
        [SerializeField] private float fieldOfView = 50f;

        [Tooltip("Offset of the look-at point from the play-area center (world XY).")]
        [SerializeField] private Vector2 lookAtOffset = Vector2.zero;

        [Header("Auto fit")]
        [SerializeField] private bool autoFit = true;

        [Tooltip("Distance used when auto fit is off.")]
        [SerializeField] private float manualDistance = 22f;

        [Tooltip("World margin added around the framed area before fitting.")]
        [SerializeField] private float fitMargin = 0.2f;

        [Tooltip("Margin around the stage content (pad, station, bodies, orbits, beacons) that the camera frames.")]
        [SerializeField] private float contentMargin = 0.9f;

        [Tooltip("Viewport padding (fraction of screen) inside the usable area.")]
        [Range(0f, 0.2f)]
        [SerializeField] private float viewportPadding = 0.02f;

        [Tooltip("Fallback HUD reservation when no UI reports its size (fraction of screen height).")]
        [Range(0f, 0.4f)]
        [SerializeField] private float fallbackTopFraction = 0.11f;

        [Range(0f, 0.5f)]
        [SerializeField] private float fallbackBottomFraction = 0.22f;

        [Tooltip("Used when no MissionManager exists (e.g. empty test scene).")]
        [SerializeField] private Rect fallbackBounds = new Rect(-4.5f, -8f, 9f, 16f);

        [Header("Look")]
        [SerializeField] private Color backgroundColor = new Color(0.01f, 0.015f, 0.04f, 1f);

        private Camera cam;
        private int lastWidth;
        private int lastHeight;
        private float lastTop;
        private float lastBottom;
        private bool dirty = true;

        public Camera Camera
        {
            get
            {
                if (cam == null)
                {
                    cam = GetComponent<Camera>();
                }
                return cam;
            }
        }

        public float CurrentDistance { get; private set; }
        public Vector3 LookTarget { get; private set; }

        private void OnEnable()
        {
            Instance = this;
            dirty = true;
            ConfigureCamera();
            Refit();
        }

        private void OnDisable()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void OnValidate()
        {
            dirty = true;
        }

        private void ConfigureCamera()
        {
            Camera c = Camera;
            c.orthographic = false;
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = backgroundColor;
            c.nearClipPlane = 0.1f;
            c.farClipPlane = 400f;
            c.allowHDR = true;
            c.allowMSAA = true;
        }

        private void LateUpdate()
        {
            float top = ReservedTopPixels;
            float bottom = ReservedBottomPixels;
            if (dirty || Screen.width != lastWidth || Screen.height != lastHeight ||
                !Mathf.Approximately(top, lastTop) || !Mathf.Approximately(bottom, lastBottom))
            {
                lastWidth = Screen.width;
                lastHeight = Screen.height;
                lastTop = top;
                lastBottom = bottom;
                dirty = false;
                ConfigureCamera();
                Refit();
            }
        }

        public void MarkDirty()
        {
            dirty = true;
        }

        private Rect GetBounds()
        {
            StageDefinition stage = null;
            MissionManager mission = MissionManager.Instance;
            if (mission != null && mission.Stage != null)
            {
                stage = mission.Stage;
            }
            else
            {
                MissionManager editorMission = FindMissionInEditor();
                if (editorMission != null)
                {
                    stage = editorMission.EditorPreviewStage;
                }
            }
            Rect r = fallbackBounds;
            if (stage != null)
            {
                Vector2 min;
                Vector2 max;
                stage.ContentBounds(contentMargin, out min, out max);
                r = new Rect(min.x, min.y, max.x - min.x, max.y - min.y);
            }
            return new Rect(r.xMin - fitMargin, r.yMin - fitMargin, r.width + fitMargin * 2f, r.height + fitMargin * 2f);
        }

        private static MissionManager FindMissionInEditor()
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
#if UNITY_2023_1_OR_NEWER
                return Object.FindFirstObjectByType<MissionManager>();
#else
                return Object.FindObjectOfType<MissionManager>();
#endif
            }
#endif
            return null;
        }

        private Vector3 ViewDirection()
        {
            float rad = tiltAngle * Mathf.Deg2Rad;
            // Looking toward +Y (far) and +Z (into the plane).
            return new Vector3(0f, Mathf.Cos(rad), Mathf.Sin(rad));
        }

        private void Place(Vector3 target, float distance)
        {
            Vector3 dir = ViewDirection();
            transform.position = target - dir * distance;
            transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
        }

        /// <summary>Recomputes camera placement for the current screen and HUD.</summary>
        public void Refit()
        {
            Camera c = Camera;
            c.fieldOfView = fieldOfView;

            Rect b = GetBounds();
            Vector3 target = new Vector3(b.center.x + lookAtOffset.x, b.center.y + lookAtOffset.y, 0f);

            if (!autoFit)
            {
                Place(target, manualDistance);
                CurrentDistance = manualDistance;
                LookTarget = target;
                return;
            }

            float h = Mathf.Max(1f, (float)c.pixelHeight);
            float topFrac = ReservedTopPixels >= 0f ? ReservedTopPixels / h : fallbackTopFraction;
            float bottomFrac = ReservedBottomPixels >= 0f ? ReservedBottomPixels / h : fallbackBottomFraction;

            float usableBottom = Mathf.Clamp01(bottomFrac + viewportPadding);
            float usableTop = Mathf.Clamp01(1f - topFrac - viewportPadding);
            if (usableTop - usableBottom < 0.2f)
            {
                usableBottom = 0.3f;
                usableTop = 0.7f;
            }
            float usableLeft = viewportPadding;
            float usableRight = 1f - viewportPadding;
            float availW = usableRight - usableLeft;
            float availH = usableTop - usableBottom;
            float desiredCenterY = (usableTop + usableBottom) * 0.5f;

            float distance = manualDistance;
            for (int iteration = 0; iteration < 8; iteration++)
            {
                // Binary search the smallest distance where the projected spans fit.
                float lo = 1f;
                float hi = 400f;
                for (int i = 0; i < 32; i++)
                {
                    float mid = (lo + hi) * 0.5f;
                    Place(target, mid);
                    float xMin, xMax, yMin, yMax;
                    Measure(c, b, out xMin, out xMax, out yMin, out yMax);
                    bool behind = float.IsNaN(xMin);
                    if (!behind && xMax - xMin <= availW && yMax - yMin <= availH)
                    {
                        hi = mid;
                    }
                    else
                    {
                        lo = mid;
                    }
                }
                distance = hi;
                Place(target, distance);

                float x0, x1, y0, y1;
                Measure(c, b, out x0, out x1, out y0, out y1);
                if (float.IsNaN(x0))
                {
                    break;
                }
                float currentCenterY = (y0 + y1) * 0.5f;
                float error = currentCenterY - desiredCenterY;
                if (Mathf.Abs(error) < 0.002f)
                {
                    break;
                }
                // Moving the target +Y moves the content down on screen.
                float worldPerViewport = b.height / Mathf.Max(0.05f, y1 - y0);
                target.y += error * worldPerViewport;
            }

            CurrentDistance = distance;
            LookTarget = target;
        }

        private static void Measure(Camera c, Rect b, out float xMin, out float xMax, out float yMin, out float yMax)
        {
            xMin = float.MaxValue;
            xMax = float.MinValue;
            yMin = float.MaxValue;
            yMax = float.MinValue;
            for (int i = 0; i < 4; i++)
            {
                Vector3 corner = new Vector3((i & 1) == 0 ? b.xMin : b.xMax, (i & 2) == 0 ? b.yMin : b.yMax, 0f);
                Vector3 v = c.WorldToViewportPoint(corner);
                if (v.z <= 0f)
                {
                    xMin = float.NaN;
                    return;
                }
                xMin = Mathf.Min(xMin, v.x);
                xMax = Mathf.Max(xMax, v.x);
                yMin = Mathf.Min(yMin, v.y);
                yMax = Mathf.Max(yMax, v.y);
            }
        }

        /// <summary>
        /// Screen point → world point on the Z = 0 game plane (camera ray / plane intersection).
        /// Never uses ScreenToWorldPoint because of the perspective projection.
        /// </summary>
        public bool ScreenToPlane(Vector2 screenPoint, out Vector2 world)
        {
            Ray ray = Camera.ScreenPointToRay(new Vector3(screenPoint.x, screenPoint.y, 0f));
            if (Mathf.Abs(ray.direction.z) < 1e-5f)
            {
                world = Vector2.zero;
                return false;
            }
            float t = -ray.origin.z / ray.direction.z;
            if (t < 0f)
            {
                world = Vector2.zero;
                return false;
            }
            Vector3 hit = ray.origin + ray.direction * t;
            world = new Vector2(hit.x, hit.y);
            return true;
        }

        public Vector2 WorldToScreen(Vector3 world)
        {
            Vector3 s = Camera.WorldToScreenPoint(world);
            return new Vector2(s.x, s.y);
        }
    }
}
