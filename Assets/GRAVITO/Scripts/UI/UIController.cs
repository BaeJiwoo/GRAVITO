using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Gravito
{
    /// <summary>
    /// Builds and drives the minimal SF HUD entirely in code:
    /// top bar (stage name, goal count, pause, info chip), bottom panel (mode segments,
    /// strength slider, START / RESET / REMOVE), selection label, result overlay.
    /// Reports the screen space it covers to CameraRig so the play area is never hidden.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class UIController : MonoBehaviour
    {
        [SerializeField] private Vector2 referenceResolution = new Vector2(1080f, 1920f);
        [SerializeField] private float topBarHeight = 200f;
        [SerializeField] private float bottomPanelHeight = 452f;
        [SerializeField] private float margin = 24f;

        private Canvas canvas;
        private RectTransform canvasRect;
        private RectTransform topBar;
        private RectTransform bottomPanel;

        private Text stageNameText;
        private Text goalCaption;
        private Text goalText;
        private Text ballsLeftText;
        private Text chipText;
        private Text pauseText;
        private Text hintText;
        private Text strengthText;
        private Slider strengthSlider;

        private Button[] modeButtons;
        private Image[] modeImages;
        private Text[] modeTexts;
        private Button startButton;
        private Text startText;
        private Button removeButton;

        private RectTransform selectionLabel;
        private Text selectionText;

        private GameObject overlay;
        private Text overlayTitle;
        private Text overlaySubtitle;
        private Button overlayPrimary;
        private Text overlayPrimaryText;
        private Button overlaySecondary;
        private Text overlaySecondaryText;

        // change tracking (avoid per-frame string allocations)
        private int lastScore = -1, lastRequired = -1, lastBallsLeft = -2;
        private int lastG = -1, lastA = -1, lastB = -1, lastSeconds = -1;
        private GameState lastState = (GameState)(-1);
        private InteractionMode lastMode = (InteractionMode)(-1);
        private GravitySource lastSelected;
        private float lastStrength = -1f;
        private bool lastSelectedLocked;

        private readonly Vector3[] corners = new Vector3[4];

        private void Start()
        {
            EnsureEventSystem();
            Build();

            GameManager game = GameManager.Instance;
            if (game != null)
            {
                game.StateChanged += ForceRefresh;
                game.SelectionChanged += ForceRefresh;
                game.ModeChanged += ForceRefresh;
                game.SourcesChanged += ForceRefresh;
            }
            ForceRefresh();
        }

        private void OnDestroy()
        {
            GameManager game = GameManager.Instance;
            if (game != null)
            {
                game.StateChanged -= ForceRefresh;
                game.SelectionChanged -= ForceRefresh;
                game.ModeChanged -= ForceRefresh;
                game.SourcesChanged -= ForceRefresh;
            }
            CameraRig.ReservedTopPixels = -1f;
            CameraRig.ReservedBottomPixels = -1f;
        }

        private static void EnsureEventSystem()
        {
#if UNITY_2023_1_OR_NEWER
            EventSystem existing = Object.FindFirstObjectByType<EventSystem>();
#else
            EventSystem existing = Object.FindObjectOfType<EventSystem>();
#endif
            if (existing == null)
            {
                GameObject es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }
        }

        // ------------------------------------------------------------------ build

        private void Build()
        {
            GameObject canvasGo = new GameObject("HUD Canvas");
            canvasGo.transform.SetParent(transform, false);
            canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = referenceResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0f; // portrait: keep width, let height grow on tall phones
            canvasGo.AddComponent<GraphicRaycaster>();
            canvasRect = (RectTransform)canvasGo.transform;

            RectTransform safe = UIFactory.Rect("SafeArea", canvasGo.transform);
            UIFactory.Stretch(safe, 0f, 0f, 0f, 0f);
            safe.gameObject.AddComponent<SafeAreaFitter>();

            BuildTopBar(safe);
            BuildBottomPanel(safe);

            hintText = UIFactory.Text("Hint", safe, "", 30, TextAnchor.MiddleCenter, UIFactory.TextDim);
            UIFactory.Place((RectTransform)hintText.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f), new Vector2(0f, bottomPanelHeight + margin + 14f), new Vector2(1000f, 44f));

            BuildSelectionLabel(canvasGo.transform);
            BuildOverlay(safe);
        }

        private void BuildTopBar(RectTransform safe)
        {
            Image bg = UIFactory.Image("TopBar", safe, UIFactory.Panel, UIFactory.Rounded);
            topBar = (RectTransform)bg.transform;
            topBar.anchorMin = new Vector2(0f, 1f);
            topBar.anchorMax = new Vector2(1f, 1f);
            topBar.pivot = new Vector2(0.5f, 1f);
            topBar.offsetMin = new Vector2(margin, -margin - topBarHeight);
            topBar.offsetMax = new Vector2(-margin, -margin);

            // Stage name (tap to cycle scenes in Build Settings: handy for PoC testing).
            Text nameLabel;
            Image nameBg;
            Button nameButton = UIFactory.Button("StageName", topBar, "", 44, out nameLabel, out nameBg);
            nameBg.color = new Color(0f, 0f, 0f, 0f);
            nameLabel.alignment = TextAnchor.MiddleLeft;
            stageNameText = nameLabel;
            UIFactory.Place((RectTransform)nameBg.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(28f, -14f), new Vector2(520f, 88f));
            nameButton.onClick.AddListener(CycleScene);

            Image chip = UIFactory.Image("Chip", topBar, new Color(0.1f, 0.3f, 0.4f, 0.45f), UIFactory.Rounded);
            UIFactory.Place((RectTransform)chip.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(28f, 20f), new Vector2(560f, 64f));
            chip.raycastTarget = false;
            chipText = UIFactory.Text("ChipText", chip.transform, "", 30, TextAnchor.MiddleCenter, UIFactory.TextMain);
            UIFactory.Stretch((RectTransform)chipText.transform, 12f, 12f, 0f, 0f);

            goalCaption = UIFactory.Text("GoalCaption", topBar, "GOAL", 26, TextAnchor.UpperRight, UIFactory.TextDim);
            UIFactory.Place((RectTransform)goalCaption.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-176f, -22f), new Vector2(260f, 34f));
            goalText = UIFactory.Text("Goal", topBar, "0 / 0", 60, TextAnchor.UpperRight, UIFactory.Accent);
            goalText.fontStyle = FontStyle.Bold;
            UIFactory.Place((RectTransform)goalText.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-176f, -56f), new Vector2(300f, 72f));
            ballsLeftText = UIFactory.Text("BallsLeft", topBar, "", 26, TextAnchor.UpperRight, UIFactory.TextDim);
            UIFactory.Place((RectTransform)ballsLeftText.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-176f, -134f), new Vector2(300f, 34f));

            Image pauseBg;
            Button pause = UIFactory.Button("Pause", topBar, "II", 44, out pauseText, out pauseBg);
            UIFactory.Place((RectTransform)pauseBg.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-24f, 0f), new Vector2(124f, 124f));
            pause.onClick.AddListener(OnPausePressed);
        }

        private void BuildBottomPanel(RectTransform safe)
        {
            Image bg = UIFactory.Image("BottomPanel", safe, UIFactory.Panel, UIFactory.Rounded);
            bottomPanel = (RectTransform)bg.transform;
            bottomPanel.anchorMin = new Vector2(0f, 0f);
            bottomPanel.anchorMax = new Vector2(1f, 0f);
            bottomPanel.pivot = new Vector2(0.5f, 0f);
            bottomPanel.offsetMin = new Vector2(margin, margin);
            bottomPanel.offsetMax = new Vector2(-margin, margin + bottomPanelHeight);

            const float pad = 24f;
            const float rowH = 120f;
            const float gap = 20f;

            // Row 1: mode segments
            string[] labels = { "DROP", "GRAVITY", "ANTI" };
            modeButtons = new Button[3];
            modeImages = new Image[3];
            modeTexts = new Text[3];
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                Text t;
                Image img;
                modeButtons[i] = UIFactory.Button("Mode_" + labels[i], bottomPanel, labels[i], 36, out t, out img);
                modeImages[i] = img;
                modeTexts[i] = t;
                RectTransform rt = (RectTransform)img.transform;
                rt.anchorMin = new Vector2(i / 3f, 1f);
                rt.anchorMax = new Vector2((i + 1) / 3f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.offsetMin = new Vector2(i == 0 ? pad : gap * 0.5f, -pad - rowH);
                rt.offsetMax = new Vector2(i == 2 ? -pad : -gap * 0.5f, -pad);
                modeButtons[i].onClick.AddListener(() => OnModePressed(index));
            }

            // Row 2: strength
            float row2Top = pad + rowH + gap;
            strengthText = UIFactory.Text("StrengthLabel", bottomPanel, "STRENGTH", 30, TextAnchor.MiddleLeft, UIFactory.TextMain);
            UIFactory.Place((RectTransform)strengthText.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(pad + 8f, -row2Top), new Vector2(300f, 104f));
            GravityManager gm = GravityManager.Instance;
            float min = gm != null ? gm.MinStrength : 2f;
            float max = gm != null ? gm.MaxStrength : 30f;
            float value = gm != null ? gm.DefaultStrength : 10f;
            strengthSlider = UIFactory.Slider("Strength", bottomPanel, min, max, value);
            RectTransform srt = (RectTransform)strengthSlider.transform;
            srt.anchorMin = new Vector2(0f, 1f);
            srt.anchorMax = new Vector2(1f, 1f);
            srt.pivot = new Vector2(0.5f, 1f);
            srt.offsetMin = new Vector2(pad + 300f, -row2Top - 104f);
            srt.offsetMax = new Vector2(-pad, -row2Top);
            strengthSlider.onValueChanged.AddListener(OnStrengthChanged);

            // Row 3: actions
            float row3Top = row2Top + 104f + gap;
            string[] actions = { "START", "RESET", "REMOVE" };
            for (int i = 0; i < 3; i++)
            {
                Text t;
                Image img;
                Button b = UIFactory.Button("Action_" + actions[i], bottomPanel, actions[i], 36, out t, out img);
                RectTransform rt = (RectTransform)img.transform;
                rt.anchorMin = new Vector2(i / 3f, 1f);
                rt.anchorMax = new Vector2((i + 1) / 3f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.offsetMin = new Vector2(i == 0 ? pad : gap * 0.5f, -row3Top - rowH);
                rt.offsetMax = new Vector2(i == 2 ? -pad : -gap * 0.5f, -row3Top);
                if (i == 0)
                {
                    startButton = b;
                    startText = t;
                    img.color = new Color(0.2f, 0.95f, 1f, 0.32f);
                    b.onClick.AddListener(OnStartPressed);
                }
                else if (i == 1)
                {
                    b.onClick.AddListener(OnResetPressed);
                }
                else
                {
                    removeButton = b;
                    b.onClick.AddListener(OnRemovePressed);
                }
            }
        }

        private void BuildSelectionLabel(Transform parent)
        {
            Image bg = UIFactory.Image("SelectionLabel", parent, new Color(0.02f, 0.08f, 0.14f, 0.82f), UIFactory.Rounded);
            bg.raycastTarget = false;
            selectionLabel = (RectTransform)bg.transform;
            selectionLabel.anchorMin = new Vector2(0.5f, 0.5f);
            selectionLabel.anchorMax = new Vector2(0.5f, 0.5f);
            selectionLabel.pivot = new Vector2(0.5f, 0f);
            selectionLabel.sizeDelta = new Vector2(460f, 62f);
            selectionText = UIFactory.Text("Text", selectionLabel, "", 28, TextAnchor.MiddleCenter, UIFactory.TextMain);
            UIFactory.Stretch((RectTransform)selectionText.transform, 10f, 10f, 0f, 0f);
            selectionLabel.gameObject.SetActive(false);
        }

        private void BuildOverlay(RectTransform safe)
        {
            Image dim = UIFactory.Image("Overlay", safe, new Color(0f, 0.01f, 0.03f, 0.55f), null);
            UIFactory.Stretch((RectTransform)dim.transform, 0f, 0f, 0f, 0f);
            overlay = dim.gameObject;

            Image panel = UIFactory.Image("Panel", dim.transform, UIFactory.Panel, UIFactory.Rounded);
            UIFactory.Place((RectTransform)panel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 80f), new Vector2(820f, 470f));

            overlayTitle = UIFactory.Text("Title", panel.transform, "", 72, TextAnchor.MiddleCenter, UIFactory.Accent);
            overlayTitle.fontStyle = FontStyle.Bold;
            UIFactory.Place((RectTransform)overlayTitle.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -50f), new Vector2(780f, 100f));
            overlaySubtitle = UIFactory.Text("Subtitle", panel.transform, "", 32, TextAnchor.MiddleCenter, UIFactory.TextDim);
            UIFactory.Place((RectTransform)overlaySubtitle.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -160f), new Vector2(780f, 60f));

            Image img;
            overlayPrimary = UIFactory.Button("Primary", panel.transform, "", 38, out overlayPrimaryText, out img);
            img.color = new Color(0.2f, 0.95f, 1f, 0.35f);
            UIFactory.Place((RectTransform)img.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(1f, 0f),
                new Vector2(-12f, 44f), new Vector2(340f, 124f));
            overlaySecondary = UIFactory.Button("Secondary", panel.transform, "", 38, out overlaySecondaryText, out img);
            UIFactory.Place((RectTransform)img.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 0f),
                new Vector2(12f, 44f), new Vector2(340f, 124f));

            overlay.SetActive(false);
        }

        // ------------------------------------------------------------------ actions

        private void OnModePressed(int index)
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SetMode((InteractionMode)index);
            }
        }

        private void OnStrengthChanged(float v)
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SetStrength(v);
            }
        }

        private void OnStartPressed()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.StartSimulation();
            }
        }

        private void OnPausePressed()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.TogglePause();
            }
        }

        private void OnResetPressed()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.ResetStage();
            }
        }

        private void OnRemovePressed()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.RemoveSelected();
            }
        }

        private static void CycleScene()
        {
            int count = SceneManager.sceneCountInBuildSettings;
            if (count <= 1)
            {
                return;
            }
            int next = (SceneManager.GetActiveScene().buildIndex + 1) % count;
            SceneManager.LoadScene(next);
        }

        private static void LoadNextStage()
        {
            StageManager stage = StageManager.Instance;
            if (stage != null && !string.IsNullOrEmpty(stage.Definition.nextScene))
            {
                SceneManager.LoadScene(stage.Definition.nextScene);
            }
            else
            {
                CycleScene();
            }
        }

        // ------------------------------------------------------------------ refresh

        private void ForceRefresh()
        {
            lastScore = -1;
            lastG = -1;
            lastSeconds = -1;
            lastState = (GameState)(-1);
            lastMode = (InteractionMode)(-1);
            lastSelected = null;
            lastStrength = -1f;
            lastBallsLeft = -2;
        }

        private void Update()
        {
            GameManager game = GameManager.Instance;
            StageManager stage = StageManager.Instance;
            if (game == null || canvas == null)
            {
                return;
            }

            RefreshTopBar(game, stage);
            RefreshControls(game);
            RefreshOverlay(game, stage);
            ReportReservedArea();
        }

        private void LateUpdate()
        {
            GameManager game = GameManager.Instance;
            if (game != null && canvas != null)
            {
                RefreshSelectionLabel(game);
            }
        }

        private void RefreshTopBar(GameManager game, StageManager stage)
        {
            StageDefinition def = stage != null ? stage.Definition : null;
            int score = stage != null ? stage.Score : 0;
            int required = def != null ? def.goalsRequired : 0;
            if (score != lastScore || required != lastRequired)
            {
                lastScore = score;
                lastRequired = required;
                stageNameText.text = def != null ? def.stageName : "GRAVITO";
                if (required > 0)
                {
                    goalCaption.text = "GOAL";
                    goalText.text = score + " / " + required;
                }
                else
                {
                    goalCaption.text = "SCORE";
                    goalText.text = score.ToString();
                }
            }

            int ballsLeft = stage != null ? stage.BallsRemaining : -1;
            if (ballsLeft != lastBallsLeft)
            {
                lastBallsLeft = ballsLeft;
                ballsLeftText.text = ballsLeft >= 0 ? "BALLS LEFT " + ballsLeft : "";
            }

            int g = GravityManager.Count(Polarity.Gravity, true);
            int a = GravityManager.Count(Polarity.AntiGravity, true);
            int b = BallSpawner.Active.Count;
            int seconds = Mathf.FloorToInt(game.ElapsedTime);
            if (g != lastG || a != lastA || b != lastB || seconds != lastSeconds)
            {
                lastG = g;
                lastA = a;
                lastB = b;
                lastSeconds = seconds;
                chipText.text = "G " + g + "   A " + a + "   BALL " + b + "   " +
                                (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00");
            }
        }

        private void RefreshControls(GameManager game)
        {
            if (game.State != lastState)
            {
                lastState = game.State;
                pauseText.text = game.State == GameState.Running ? "II" : ">";
                switch (game.State)
                {
                    case GameState.Ready: startText.text = "START"; break;
                    case GameState.Running: startText.text = "RUNNING"; break;
                    case GameState.Paused: startText.text = "RESUME"; break;
                    default: startText.text = "START"; break;
                }
                startButton.interactable = game.State == GameState.Ready || game.State == GameState.Paused;

                StageManager stage = StageManager.Instance;
                if (game.State == GameState.Ready && stage != null && !stage.Definition.isSandbox)
                {
                    hintText.text = "Place sources, then START or drop a ball";
                }
                else
                {
                    hintText.text = "";
                }
            }

            if (game.Mode != lastMode)
            {
                lastMode = game.Mode;
                for (int i = 0; i < 3; i++)
                {
                    bool active = (int)game.Mode == i;
                    Color accent = i == 2 ? UIFactory.Violet : UIFactory.Accent;
                    modeImages[i].color = active ? new Color(accent.r, accent.g, accent.b, 0.85f) : UIFactory.AccentDim;
                    modeTexts[i].color = active ? new Color(0.02f, 0.06f, 0.1f, 1f) : UIFactory.TextMain;
                    modeButtons[i].interactable = game.IsModeAllowed((InteractionMode)i);
                }
            }

            GravitySource sel = game.Selected;
            bool locked = sel != null && sel.Locked;
            float strength = game.CurrentStrength;
            if (sel != lastSelected || !Mathf.Approximately(strength, lastStrength) || locked != lastSelectedLocked)
            {
                lastSelected = sel;
                lastStrength = strength;
                lastSelectedLocked = locked;
                strengthSlider.SetValueWithoutNotify(strength);
                strengthSlider.interactable = game.CanEditStrength;
                strengthText.text = (sel != null ? sel.DisplayName + "  " : "NEW  ") + strength.ToString("0.0");
                removeButton.interactable = sel != null && !locked;
            }
        }

        private void RefreshSelectionLabel(GameManager game)
        {
            GravitySource sel = game.Selected;
            CameraRig rig = CameraRig.Instance;
            bool show = sel != null && rig != null && VisualSettings.Enabled;
            if (selectionLabel.gameObject.activeSelf != show)
            {
                selectionLabel.gameObject.SetActive(show);
            }
            if (!show)
            {
                return;
            }

            GravitySourceVisual visual = sel.GetComponent<GravitySourceVisual>();
            Vector3 world = visual != null ? visual.OrbPosition : GravityFieldSurface.ToSurface(sel.Position, 0.3f);
            Vector3 sp = rig.Camera.WorldToScreenPoint(world);
            if (sp.z <= 0f)
            {
                selectionLabel.gameObject.SetActive(false);
                return;
            }
            Vector2 local;
            float lift = 60f * (canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, new Vector2(sp.x, sp.y + lift), null, out local);
            selectionLabel.anchoredPosition = local;

            // Text only changes with selection or strength (tracked in RefreshControls).
            if (selectionText.text.Length == 0 || lastSelected != sel || !ReferenceEquals(selectionCacheSource, sel) ||
                !Mathf.Approximately(selectionCacheStrength, sel.Strength))
            {
                selectionCacheSource = sel;
                selectionCacheStrength = sel.Strength;
                selectionText.text = sel.DisplayName + "  ·  STR " + sel.Strength.ToString("0.0") + "  ·  R " +
                                     sel.Range.ToString("0.0") + (sel.Locked ? "  ·  LOCKED" : "");
                selectionText.color = sel.Polarity == Polarity.Gravity ? UIFactory.Accent : UIFactory.Violet;
            }
        }

        private GravitySource selectionCacheSource;
        private float selectionCacheStrength = -1f;

        private void RefreshOverlay(GameManager game, StageManager stage)
        {
            bool show = game.State == GameState.Cleared || game.State == GameState.Failed || game.State == GameState.Paused;
            if (overlay.activeSelf != show)
            {
                overlay.SetActive(show);
                if (show)
                {
                    ConfigureOverlay(game, stage);
                }
            }
        }

        private void ConfigureOverlay(GameManager game, StageManager stage)
        {
            overlayPrimary.onClick.RemoveAllListeners();
            overlaySecondary.onClick.RemoveAllListeners();
            overlaySecondary.gameObject.SetActive(true);

            switch (game.State)
            {
                case GameState.Cleared:
                    overlayTitle.text = "STAGE CLEAR";
                    overlayTitle.color = UIFactory.Accent;
                    overlaySubtitle.text = "TIME " + Mathf.FloorToInt(game.ElapsedTime) + "s   BALLS " + (stage != null ? stage.BallsUsed : 0);
                    overlayPrimaryText.text = "NEXT";
                    overlayPrimary.onClick.AddListener(LoadNextStage);
                    overlaySecondaryText.text = "RETRY";
                    overlaySecondary.onClick.AddListener(OnResetPressed);
                    break;
                case GameState.Failed:
                    overlayTitle.text = "OUT OF BALLS";
                    overlayTitle.color = UIFactory.Violet;
                    overlaySubtitle.text = "Bend the path with gravity and try again";
                    overlayPrimaryText.text = "RETRY";
                    overlayPrimary.onClick.AddListener(OnResetPressed);
                    overlaySecondaryText.text = "SKIP";
                    overlaySecondary.onClick.AddListener(LoadNextStage);
                    break;
                default:
                    overlayTitle.text = "PAUSED";
                    overlayTitle.color = UIFactory.TextMain;
                    overlaySubtitle.text = stage != null ? stage.Definition.stageName : "";
                    overlayPrimaryText.text = "RESUME";
                    overlayPrimary.onClick.AddListener(OnStartPressed);
                    overlaySecondaryText.text = "RESET";
                    overlaySecondary.onClick.AddListener(OnResetPressed);
                    break;
            }
        }

        private void ReportReservedArea()
        {
            // Screen Space Overlay: world corners are screen pixels.
            topBar.GetWorldCorners(corners);
            float top = Mathf.Max(0f, Screen.height - corners[0].y);
            bottomPanel.GetWorldCorners(corners);
            float bottom = Mathf.Max(0f, corners[1].y);
            // Leave room for the hint line above the bottom panel.
            bottom += 50f * canvas.scaleFactor;
            if (!Mathf.Approximately(top, CameraRig.ReservedTopPixels))
            {
                CameraRig.ReservedTopPixels = top;
            }
            if (!Mathf.Approximately(bottom, CameraRig.ReservedBottomPixels))
            {
                CameraRig.ReservedBottomPixels = bottom;
            }
        }
    }
}
