using System.Collections.Generic;
using Gravito.Sim;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Gravito
{
    /// <summary>
    /// Mission HUD in FUI style, built in code from drawn primitives (FuiFrame, FuiGlyph, FuiBar,
    /// FuiRuler — no sprites except the star icon): top bar (menu, title, best stars, objectives),
    /// hint line, bottom panel (tools, fine aim with FINE toggle, launch window, launch / reset / remove),
    /// flight panel, briefing, flight report and mission select. Reports its screen coverage to CameraRig.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public partial class MissionHUD : MonoBehaviour
    {
        public static MissionHUD Instance { get; private set; }

        [SerializeField] private Vector2 referenceResolution = new Vector2(1080f, 1920f);

        private const float Margin = 20f;
        private const float ColumnWidth = 1080f - Margin * 2f;
        private const float TopBarHeight = 214f;
        private const float Pad = 22f;
        private const float RowHeight = 116f;
        private const float Gap = 14f;
        private const float HeaderHeight = 66f;

        private static readonly Color ChipFill = new Color(0.3f, 0.95f, 1f, 0.05f);
        private static readonly Color CellFill = new Color(0f, 0.02f, 0.04f, 0.45f);

        private Canvas canvas;
        private RectTransform safe;
        private RectTransform topBar;
        private RectTransform bottomPanel;
        private readonly Vector3[] corners = new Vector3[4];

        // top bar
        private Text titleText;
        private Text subtitleText;
        private Text attemptsText;
        private readonly Image[] bestStars = new Image[3];
        private readonly FuiFrame[] chipFrames = new FuiFrame[3];
        private readonly FuiGlyph[] chipMarks = new FuiGlyph[3];
        private readonly Text[] chipTexts = new Text[3];
        private Text hintText;
        private FuiFrame failureReportFrame;

        // aim panel
        private RectTransform aimGroup;
        private readonly List<Button> toolButtons = new List<Button>();
        private readonly List<ToolMode> toolModes = new List<ToolMode>();
        private readonly List<FuiFrame> toolFrames = new List<FuiFrame>();
        private readonly List<Text> toolTexts = new List<Text>();
        private Text angleText;
        private Text powerText;
        private FuiRuler angleRuler;
        private FuiBar powerBar;
        private FuiFrame fineFrame;
        private Text fineText;
        private bool fineMode;
        private Text windowText;
        private Slider windowSlider;
        private Text strengthText;
        private Slider strengthSlider;
        private Button launchButton;
        private Button removeButton;

        // flight panel
        private RectTransform flightGroup;
        private Text flightText;
        private Text speedButtonText;

        // overlays
        private GameObject briefing;
        private RectTransform briefingContent;
        private GameObject result;
        private RectTransform resultContent;
        private GameObject select;
        private RectTransform selectContent;
        private Text resultTitle;
        private Text resultRecord;
        private FuiFrame resultRecordFrame;
        private readonly Image[] resultStars = new Image[3];
        private readonly Text[] resultObjectiveTexts = new Text[3];
        private readonly FuiGlyph[] resultObjectiveMarks = new FuiGlyph[3];
        private readonly Text[] resultStatValues = new Text[3];
        private Text nextText;

        // change tracking
        private float shownAngle = -1f;
        private float shownPower = -1f;
        private double shownWindow = -1.0;
        private float shownStrength = -1f;
        private int shownAttempts = -1;
        private int shownFlightTenths = -1;
        private int shownBeacons = -1;
        private string shownHint;
        private float lastHintArrivalSpeed = -1f;
        private string speedWarning;
        private int shownVersion = -1;
        private bool shownFine = true;
        private float failHintUntil;
        private string failHint;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        /// <summary>FINE toggle: buttons nudge 0.1° / 0.2 % instead of 0.5° / 1 % (keyboard Shift does the same).</summary>
        public bool FineMode
        {
            get { return fineMode; }
            set { fineMode = value; }
        }

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            fineMode = Progress.FineDefault;
            EnsureEventSystem();
            BuildCanvas();
            MissionManager m = MissionManager.Instance;
            if (m != null)
            {
                m.StageLoaded += OnStageLoaded;
                m.StateChanged += OnStateChanged;
                m.FlightEnded += OnFlightEnded;
                if (m.Stage != null)
                {
                    OnStageLoaded();
                }
            }
        }

        private void OnDestroy()
        {
            MissionManager m = MissionManager.Instance;
            if (m != null)
            {
                m.StageLoaded -= OnStageLoaded;
                m.StateChanged -= OnStateChanged;
                m.FlightEnded -= OnFlightEnded;
            }
            CameraRig.ReservedTopPixels = -1f;
            CameraRig.ReservedBottomPixels = -1f;
            if (Instance == this)
            {
                Instance = null;
            }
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

        // ================================================================== layout helpers

        private static RectTransform TL(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        private static RectTransform TR(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-x, -y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        private static RectTransform BottomCenter(RectTransform rt, float x, float y, float w, float h, float pivotX)
        {
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(pivotX, 0f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        private static RectTransform RT(Component c)
        {
            return (RectTransform)c.transform;
        }

        /// <summary>FUI button: chamfered frame, bold label. Primary buttons are filled with the accent.</summary>
        private static Button MakeButton(Transform parent, string label, int size, bool primary, int cutCorners, out Text text, out FuiFrame frame)
        {
            Button b = UIFactory.Button("Btn_" + label, parent, label, size, out text, out frame);
            frame.cutCorners = cutCorners;
            if (primary)
            {
                frame.Set(UIFactory.AccentFill, UIFactory.Accent);
                frame.bracket = 14f;
                frame.bracketOffset = 6f;
                text.color = UIFactory.TextOnAccent;
            }
            return b;
        }

        private static Button GlyphButton(Transform parent, string name, FuiGlyphKind kind, int cutCorners, out FuiFrame frame)
        {
            Text unused;
            Button b = MakeButton(parent, name, 10, false, cutCorners, out unused, out frame);
            unused.text = "";
            FuiGlyph g = UIFactory.Glyph("Icon", frame.transform, kind, UIFactory.TextMain);
            UIFactory.Stretch(RT(g), 30f, 30f, 30f, 30f);
            return b;
        }

        /// <summary>Thin sweeping line over a panel: the FUI "live display" cue.</summary>
        private static void AddScanline(Transform parent, float period, float offset)
        {
            Image line = UIFactory.Image("Scan", parent, new Color(0.3f, 0.95f, 1f, 0.07f), null);
            line.raycastTarget = false;
            RectTransform r = RT(line);
            r.anchorMin = new Vector2(0f, 1f);
            r.anchorMax = new Vector2(1f, 1f);
            r.pivot = new Vector2(0.5f, 1f);
            r.sizeDelta = new Vector2(-24f, 3f);
            FuiScanline s = line.gameObject.AddComponent<FuiScanline>();
            s.period = period;
            s.offset = offset;
        }

        /// <summary>Data cell: small caption top-left, big value, optional instrument strip along the bottom.</summary>
        private static FuiFrame Cell(Transform parent, string caption, float x, float y, float w, float h, int valueSize, out Text value)
        {
            FuiFrame f = UIFactory.Frame("Cell_" + caption, parent, CellFill, UIFactory.LineDim, Fui.TR);
            f.cut = 10f;
            f.lineWidth = 1.5f;
            f.raycastTarget = false;
            TL(RT(f), x, y, w, h);
            Text c = UIFactory.Caption("Caption", f.transform, caption, 19, TextAnchor.UpperLeft);
            TL(RT(c), 12f, 7f, w - 24f, 24f);
            value = UIFactory.Text("Value", f.transform, "", valueSize, TextAnchor.MiddleRight, UIFactory.TextMain);
            value.fontStyle = FontStyle.Bold;
            TL(RT(value), 12f, 22f, w - 26f, h - 40f);
            return f;
        }

        // ================================================================== build

        private void BuildCanvas()
        {
            GameObject go = new GameObject("HUD Canvas");
            go.transform.SetParent(transform, false);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            CanvasScaler scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = referenceResolution;
            // Expand: the whole 1080x1920 layout always fits (portrait phones and landscape editor windows).
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            go.AddComponent<GraphicRaycaster>();

            safe = UIFactory.Rect("SafeArea", go.transform);
            UIFactory.Stretch(safe, 0f, 0f, 0f, 0f);
            safe.gameObject.AddComponent<SafeAreaFitter>();

            BuildTopBar();

            failureReportFrame = UIFactory.Frame("FailureReport", safe, UIFactory.Panel, UIFactory.Warn, Fui.TL | Fui.BR);
            failureReportFrame.raycastTarget = false;
            RectTransform report = RT(failureReportFrame);
            report.anchorMin = report.anchorMax = report.pivot = new Vector2(0.5f, 1f);
            report.anchoredPosition = new Vector2(0f, -(Margin + TopBarHeight + 8f));
            report.sizeDelta = new Vector2(ColumnWidth, 100f);
            failureReportFrame.gameObject.SetActive(false);
            hintText = UIFactory.WrapText("Hint", safe, "", 30, TextAnchor.UpperCenter, UIFactory.TextDim);
            RectTransform h = RT(hintText);
            h.anchorMin = new Vector2(0.5f, 1f);
            h.anchorMax = new Vector2(0.5f, 1f);
            h.pivot = new Vector2(0.5f, 1f);
            h.anchoredPosition = new Vector2(0f, -(Margin + TopBarHeight + 18f));
            h.sizeDelta = new Vector2(1000f, 90f);

            FuiFrame panel = UIFactory.Frame("BottomPanel", safe, UIFactory.Panel, UIFactory.Line, Fui.TL | Fui.BR);
            panel.cut = 26f;
            panel.bracket = 26f;
            panel.ticks = 40;
            bottomPanel = RT(panel);
            bottomPanel.anchorMin = new Vector2(0.5f, 0f);
            bottomPanel.anchorMax = new Vector2(0.5f, 0f);
            bottomPanel.pivot = new Vector2(0.5f, 0f);

            BuildBriefing();
            BuildResult();
            BuildReplayChoices();
            BuildSelect();
            BuildPauseMenu();
        }

        private void BuildTopBar()
        {
            FuiFrame bg = UIFactory.Frame("TopBar", safe, UIFactory.Panel, UIFactory.Line, Fui.TL | Fui.BR);
            bg.cut = 26f;
            bg.bracket = 26f;
            bg.notch = 70f;
            topBar = RT(bg);
            // Fixed-width centered column: identical on portrait phones, tidy on wide editor windows.
            topBar.anchorMin = new Vector2(0.5f, 1f);
            topBar.anchorMax = new Vector2(0.5f, 1f);
            topBar.pivot = new Vector2(0.5f, 1f);
            topBar.sizeDelta = new Vector2(ColumnWidth, TopBarHeight);
            topBar.anchoredPosition = new Vector2(0f, -Margin);
            AddScanline(topBar, 4.2f, 0f);

            FuiFrame menuFrame;
            Button menu = GlyphButton(topBar, "Menu", FuiGlyphKind.Menu, Fui.TL | Fui.BR, out menuFrame);
            TL(RT(menuFrame), 20f, 22f, 110f, 106f);
            menu.onClick.AddListener(() => ShowPauseMenu(true));

            titleText = UIFactory.Text("Title", topBar, "", 40, TextAnchor.MiddleLeft, UIFactory.TextMain);
            titleText.fontStyle = FontStyle.Bold;
            TL(RT(titleText), 152f, 20f, 520f, 58f);
            subtitleText = UIFactory.Text("Subtitle", topBar, "", 25, TextAnchor.MiddleLeft, UIFactory.TextDim);
            TL(RT(subtitleText), 152f, 80f, 520f, 40f);

            Text helpLabel;
            FuiFrame helpFrame;
            Button help = MakeButton(topBar, "?", 46, false, Fui.TR | Fui.BL, out helpLabel, out helpFrame);
            TR(RT(helpFrame), 20f, 22f, 110f, 106f);
            help.onClick.AddListener(() =>
            {
                if (MissionManager.Instance != null)
                {
                    MissionManager.Instance.ShowBriefing();
                }
            });

            for (int i = 0; i < 3; i++)
            {
                bestStars[i] = UIFactory.StarImage("Best" + i, topBar, 48f);
                TR(RT(bestStars[i]), 152f + (2 - i) * 54f, 26f, 48f, 48f);
            }
            attemptsText = UIFactory.Text("Attempts", topBar, "", 23, TextAnchor.MiddleRight, UIFactory.TextDim);
            TR(RT(attemptsText), 152f, 84f, 220f, 36f);

            float chipW = (ColumnWidth - 40f - 24f) / 3f;
            for (int i = 0; i < 3; i++)
            {
                chipFrames[i] = UIFactory.Frame("Objective" + i, topBar, ChipFill, UIFactory.LineDim, Fui.BL | Fui.TR);
                chipFrames[i].cut = 12f;
                chipFrames[i].lineWidth = 1.5f;
                chipFrames[i].raycastTarget = false;
                TL(RT(chipFrames[i]), 20f + i * (chipW + 12f), 146f, chipW, 50f);
                chipMarks[i] = UIFactory.Glyph("Mark", chipFrames[i].transform, FuiGlyphKind.SquareOutline, UIFactory.LineDim);
                chipMarks[i].stroke = 3f;
                TL(RT(chipMarks[i]), 14f, 13f, 24f, 24f);
                chipTexts[i] = UIFactory.Text("Text", chipFrames[i].transform, "", 21, TextAnchor.MiddleLeft, UIFactory.TextMain);
                UIFactory.Stretch(RT(chipTexts[i]), 48f, 8f, 0f, 0f);
            }
        }

        // ------------------------------------------------------------------ bottom panel (per stage)

        private void RebuildBottomPanel(StageDefinition st)
        {
            for (int i = bottomPanel.childCount - 1; i >= 0; i--)
            {
                Destroy(bottomPanel.GetChild(i).gameObject);
            }
            toolButtons.Clear();
            toolModes.Clear();
            toolFrames.Clear();
            toolTexts.Clear();
            windowSlider = null;
            windowText = null;
            strengthSlider = null;
            strengthText = null;

            aimGroup = UIFactory.Rect("AimGroup", bottomPanel);
            UIFactory.Stretch(aimGroup, 0f, 0f, 0f, 0f);
            float inner = ColumnWidth - Pad * 2f;
            float y = Pad + 6f;

            // Tools row: segmented tabs.
            List<ToolMode> modes = new List<ToolMode> { ToolMode.Aim };
            if (st.isSandbox)
            {
                modes.Add(ToolMode.Anchor);
                modes.Add(ToolMode.Push);
            }
            else
            {
                if (st.anchors > 0) modes.Add(ToolMode.Anchor);
                if (st.burns > 0) modes.Add(ToolMode.Burn);
            }
            if (modes.Count > 1)
            {
                float w = (inner - Gap * (modes.Count - 1)) / modes.Count;
                for (int i = 0; i < modes.Count; i++)
                {
                    ToolMode mode = modes[i];
                    Text t;
                    FuiFrame f;
                    Button b = MakeButton(aimGroup, ToolLabel(st, mode), 30, false, i % 2 == 0 ? Fui.TL | Fui.BR : Fui.TR | Fui.BL, out t, out f);
                    TL(RT(f), Pad + i * (w + Gap), y, w, RowHeight - 24f);
                    b.onClick.AddListener(() => MissionManager.Instance.SetMode(mode));
                    toolButtons.Add(b);
                    toolModes.Add(mode);
                    toolFrames.Add(f);
                    toolTexts.Add(t);
                }
                y += RowHeight - 24f + Gap;
            }

            // Fine aim row: [<] ANGLE [>]   [-] POWER [+]   [FINE]
            {
                float h = RowHeight - 6f;
                float fineW = 112f;
                float bw = 90f;
                float half = (inner - fineW - Gap * 2f) * 0.5f;
                float cw = half - bw * 2f - 8f;
                FuiFrame f;
                GlyphButton(aimGroup, "AngleUp", FuiGlyphKind.ChevronLeft, Fui.TL | Fui.BL, out f).onClick.AddListener(() => MissionManager.Instance.NudgeAngle(fineMode ? 0.1f : 0.5f));
                TL(RT(f), Pad, y, bw, h);
                Cell(aimGroup, "ANGLE", Pad + bw + 4f, y, cw, h, 36, out angleText);
                angleRuler = UIFactory.Ruler("AngleRuler", aimGroup, 24, 6);
                angleRuler.minor = 6f;
                angleRuler.major = 12f;
                angleRuler.baseline = 1.5f;
                angleRuler.lineColor = UIFactory.LineDim;
                TL(RT(angleRuler), Pad + bw + 16f, y + h - 22f, cw - 24f, 16f);
                GlyphButton(aimGroup, "AngleDown", FuiGlyphKind.ChevronRight, Fui.TR | Fui.BR, out f).onClick.AddListener(() => MissionManager.Instance.NudgeAngle(fineMode ? -0.1f : -0.5f));
                TL(RT(f), Pad + bw + cw + 8f, y, bw, h);

                float x2 = Pad + half + Gap;
                GlyphButton(aimGroup, "PowerDown", FuiGlyphKind.Minus, Fui.TL | Fui.BL, out f).onClick.AddListener(() => MissionManager.Instance.NudgePower(fineMode ? -0.002f : -0.01f));
                TL(RT(f), x2, y, bw, h);
                Cell(aimGroup, "POWER", x2 + bw + 4f, y, cw, h, 36, out powerText);
                powerBar = UIFactory.Bar("PowerBar", aimGroup, 16);
                powerBar.gap = 3f;
                powerBar.skew = 4f;
                TL(RT(powerBar), x2 + bw + 16f, y + h - 22f, cw - 24f, 12f);
                GlyphButton(aimGroup, "PowerUp", FuiGlyphKind.Plus, Fui.TR | Fui.BR, out f).onClick.AddListener(() => MissionManager.Instance.NudgePower(fineMode ? 0.002f : 0.01f));
                TL(RT(f), x2 + bw + cw + 8f, y, bw, h);

                Button fine = MakeButton(aimGroup, "FINE", 24, false, Fui.TL | Fui.BR, out fineText, out fineFrame);
                TL(RT(fineFrame), Pad + inner - fineW, y, fineW, h);
                fine.onClick.AddListener(() => FineMode = !FineMode);
                shownFine = !fineMode;
                y += h + Gap;
            }

            if (st.timingWindow)
            {
                // WINDOW: [cell] [<] slider [>] — the nudges step 0.1 s (FINE: 0.02 s), like , . (Shift) on a keyboard.
                float h = RowHeight - 16f;
                float cellW = 250f;
                float bw = 84f;
                FuiFrame cell = Cell(aimGroup, "WINDOW", Pad, y, cellW, h, 34, out windowText);
                cell.cutCorners = Fui.BL;
                FuiFrame f;
                GlyphButton(aimGroup, "WindowDown", FuiGlyphKind.ChevronLeft, Fui.TL | Fui.BL, out f).onClick.AddListener(() => NudgeWindow(-1f));
                TL(RT(f), Pad + cellW + 8f, y, bw, h);
                float sx = Pad + cellW + 8f + bw + 8f;
                windowSlider = UIFactory.Slider("WindowSlider", aimGroup, 0f, st.windowMax, 0f);
                TL(RT(windowSlider), sx, y, inner + Pad - sx - bw - 8f, h);
                windowSlider.onValueChanged.AddListener(v => MissionManager.Instance.SetLaunchTime(v));
                GlyphButton(aimGroup, "WindowUp", FuiGlyphKind.ChevronRight, Fui.TR | Fui.BR, out f).onClick.AddListener(() => NudgeWindow(1f));
                TL(RT(f), Pad + inner - bw, y, bw, h);
                y += h + Gap;
            }

            if (st.isSandbox)
            {
                FuiFrame cell = Cell(aimGroup, "MASS", Pad, y, 300f, RowHeight - 16f, 34, out strengthText);
                cell.cutCorners = Fui.BL;
                strengthSlider = UIFactory.Slider("StrengthSlider", aimGroup, 1f, 30f, st.anchorMu);
                TL(RT(strengthSlider), Pad + 312f, y, inner - 312f, RowHeight - 16f);
                strengthSlider.onValueChanged.AddListener(v => MissionManager.Instance.SetAnchorStrength(v));
                y += RowHeight - 16f + Gap;
            }

            // Actions.
            {
                float side = 230f;
                Text t;
                FuiFrame f;
                Button reset = MakeButton(aimGroup, "RESET", 30, false, Fui.TL | Fui.BL, out t, out f);
                TL(RT(f), Pad, y, side, RowHeight);
                reset.onClick.AddListener(() => MissionManager.Instance.ResetPlan());

                Text launchLabel;
                launchButton = MakeButton(aimGroup, "LAUNCH", 44, true, Fui.TL | Fui.BR, out launchLabel, out f);
                TL(RT(f), Pad + side + Gap, y, inner - side * 2f - Gap * 2f, RowHeight);
                for (int k = 0; k < 2; k++)
                {
                    FuiGlyph chevron = UIFactory.Glyph("Chevron" + k, f.transform, FuiGlyphKind.ChevronRight, UIFactory.TextOnAccent);
                    chevron.stroke = 5f;
                    RectTransform cr = RT(chevron);
                    cr.anchorMin = new Vector2(1f, 0.5f);
                    cr.anchorMax = new Vector2(1f, 0.5f);
                    cr.pivot = new Vector2(1f, 0.5f);
                    cr.anchoredPosition = new Vector2(-34f - k * 22f, 0f);
                    cr.sizeDelta = new Vector2(30f, 40f);
                }
                launchButton.onClick.AddListener(() => MissionManager.Instance.Launch());

                removeButton = MakeButton(aimGroup, "REMOVE", 30, false, Fui.TR | Fui.BR, out t, out f);
                TL(RT(f), Pad + inner - side, y, side, RowHeight);
                removeButton.onClick.AddListener(() => MissionManager.Instance.RemoveSelected());
                BuildHintAction(st, reset, y, inner);
                y += RowHeight + Pad + 6f;
            }

            float height = y;
            bottomPanel.sizeDelta = new Vector2(ColumnWidth, height);
            bottomPanel.anchoredPosition = new Vector2(0f, Margin);

            // Flight group occupies the same panel.
            flightGroup = UIFactory.Rect("FlightGroup", bottomPanel);
            UIFactory.Stretch(flightGroup, 0f, 0f, 0f, 0f);
            FuiGlyph live = UIFactory.Glyph("Live", flightGroup, FuiGlyphKind.Dot, UIFactory.Red);
            live.gameObject.AddComponent<FuiBlink>();
            RectTransform lr = RT(live);
            lr.anchorMin = new Vector2(0f, 0.5f);
            lr.anchorMax = new Vector2(0f, 0.5f);
            lr.pivot = new Vector2(0f, 0.5f);
            lr.anchoredPosition = new Vector2(Pad + 6f, 26f);
            lr.sizeDelta = new Vector2(30f, 30f);
            Text liveLabel = UIFactory.Caption("LiveLabel", flightGroup, "IN FLIGHT  //  TELEMETRY", 21, TextAnchor.MiddleLeft);
            RectTransform llr = RT(liveLabel);
            llr.anchorMin = new Vector2(0f, 0.5f);
            llr.anchorMax = new Vector2(0f, 0.5f);
            llr.pivot = new Vector2(0f, 0.5f);
            llr.anchoredPosition = new Vector2(Pad + 42f, 26f);
            llr.sizeDelta = new Vector2(520f, 30f);
            flightText = UIFactory.Text("FlightInfo", flightGroup, "", 34, TextAnchor.MiddleLeft, UIFactory.TextMain);
            flightText.fontStyle = FontStyle.Bold;
            RectTransform ft = RT(flightText);
            ft.anchorMin = new Vector2(0f, 0.5f);
            ft.anchorMax = new Vector2(0f, 0.5f);
            ft.pivot = new Vector2(0f, 0.5f);
            ft.anchoredPosition = new Vector2(Pad + 8f, -22f);
            ft.sizeDelta = new Vector2(600f, 60f);
            {
                Text t;
                FuiFrame f;
                Button speed = MakeButton(flightGroup, "x1", 34, false, Fui.TL | Fui.BL, out speedButtonText, out f);
                RectTransform r = RT(f);
                r.anchorMin = new Vector2(1f, 0.5f);
                r.anchorMax = new Vector2(1f, 0.5f);
                r.pivot = new Vector2(1f, 0.5f);
                r.anchoredPosition = new Vector2(-Pad - 230f - Gap, 0f);
                r.sizeDelta = new Vector2(150f, RowHeight);
                speed.onClick.AddListener(() => MissionManager.Instance.FastForward = !MissionManager.Instance.FastForward);

                Button abort = MakeButton(flightGroup, "ABORT", 34, false, Fui.TR | Fui.BR, out t, out f);
                f.Set(new Color(1f, 0.33f, 0.3f, 0.12f), UIFactory.Red);
                t.color = UIFactory.Red;
                r = RT(f);
                r.anchorMin = new Vector2(1f, 0.5f);
                r.anchorMax = new Vector2(1f, 0.5f);
                r.pivot = new Vector2(1f, 0.5f);
                r.anchoredPosition = new Vector2(-Pad, 0f);
                r.sizeDelta = new Vector2(230f, RowHeight);
                abort.onClick.AddListener(() => MissionManager.Instance.Abort());
            }
        }

        private void NudgeWindow(float sign)
        {
            MissionManager m = MissionManager.Instance;
            m.SetLaunchTime((float)m.Plan.launchTime + sign * (fineMode ? 0.02f : 0.1f));
        }

        private static string ToolLabel(StageDefinition st, ToolMode mode)
        {
            switch (mode)
            {
                case ToolMode.Anchor: return st.isSandbox ? "PULL" : "ANCHOR";
                case ToolMode.Burn: return st.burnDeltaV >= 0f ? "BURN +" + st.burnDeltaV.ToString("0.0#") : "BRAKE " + st.burnDeltaV.ToString("0.0#");
                case ToolMode.Push: return "PUSH";
                default: return "AIM";
            }
        }

        // ------------------------------------------------------------------ overlays

        /// <summary>Full-screen dim + FUI panel with a header strip. Returns the content rect (below the header).</summary>
        private GameObject Overlay(string name, string header, out RectTransform content, out RectTransform panel, float width, float height)
        {
            Image dim = UIFactory.Image(name, safe, new Color(0f, 0.01f, 0.03f, 0.78f), null);
            UIFactory.Stretch(RT(dim), 0f, 0f, 0f, 0f);
            FuiFrame p = UIFactory.Frame("Panel", dim.transform, new Color(0.01f, 0.045f, 0.075f, 0.96f), UIFactory.Line, Fui.TL | Fui.BR);
            p.cut = 34f;
            p.bracket = 34f;
            p.bracketOffset = 9f;
            p.ticks = 28;
            panel = RT(p);
            panel.anchorMin = new Vector2(0.5f, 0.5f);
            panel.anchorMax = new Vector2(0.5f, 0.5f);
            panel.pivot = new Vector2(0.5f, 0.5f);
            panel.anchoredPosition = Vector2.zero;
            panel.sizeDelta = new Vector2(width, height);

            FuiFrame strip = UIFactory.Frame("Header", panel, new Color(0.3f, 0.95f, 1f, 0.1f), new Color(0f, 0f, 0f, 0f), Fui.TL);
            strip.cut = 30f;
            strip.raycastTarget = false;
            TL(RT(strip), 4f, 4f, width - 8f, HeaderHeight - 8f);
            Text h = UIFactory.Text("Title", strip.transform, "//  " + header, 26, TextAnchor.MiddleLeft, UIFactory.Accent);
            h.fontStyle = FontStyle.Bold;
            UIFactory.Stretch(RT(h), 44f, 20f, 0f, 0f);
            Text tag = UIFactory.Caption("Tag", strip.transform, "GRAVITO NAV-SYS", 18, TextAnchor.MiddleRight);
            UIFactory.Stretch(RT(tag), 20f, 26f, 0f, 0f);
            FuiRuler rule = UIFactory.Ruler("Rule", panel, 60, 10);
            rule.minor = 4f;
            rule.major = 10f;
            rule.baseline = 1.5f;
            rule.lineColor = UIFactory.LineDim;
            TL(RT(rule), 20f, HeaderHeight, width - 40f, 12f);
            AddScanline(panel, 5.5f, 1.3f);

            content = UIFactory.Rect("Content", panel);
            UIFactory.Stretch(content, 0f, 0f, 0f, HeaderHeight + 8f);
            dim.gameObject.SetActive(false);
            return dim.gameObject;
        }

        private static void ClearChildren(RectTransform rt)
        {
            for (int i = rt.childCount - 1; i >= 0; i--)
            {
                Destroy(rt.GetChild(i).gameObject);
            }
        }

        private void BuildBriefing()
        {
            RectTransform panel;
            briefing = Overlay("Briefing", "MISSION BRIEFING", out briefingContent, out panel, 960f, 1230f);
            AddOverlayMenuButton(panel);
        }

        private void FillBriefing(StageDefinition st)
        {
            ClearChildren(briefingContent);
            float w = 960f - 96f;
            Text chapter = UIFactory.Caption("Chapter", briefingContent,
                st.isSandbox ? "SANDBOX" : "CHAPTER " + st.chapter + "  ·  " + StageLibrary.ChapterName(st.chapter), 26, TextAnchor.MiddleLeft);
            TL(RT(chapter), 48f, 22f, w, 40f);

            Text title = UIFactory.Text("Title", briefingContent, st.code + "  //  " + st.title, 56, TextAnchor.MiddleLeft, UIFactory.TextMain);
            title.fontStyle = FontStyle.Bold;
            TL(RT(title), 48f, 66f, w, 76f);
            if (st.isHard)
            {
                FuiFrame hardFrame = UIFactory.Frame("HardTag", briefingContent, new Color(1f, 0.55f, 0.28f, 0.12f), UIFactory.Warn, Fui.TL | Fui.BR);
                hardFrame.cut = 10f;
                hardFrame.raycastTarget = false;
                TR(RT(hardFrame), 48f, 22f, 150f, 46f);
                Text hard = UIFactory.Text("Hard", hardFrame.transform, "HARD", 28, TextAnchor.MiddleCenter, UIFactory.Warn);
                hard.fontStyle = FontStyle.Bold;
                UIFactory.Stretch(RT(hard), 0f, 0f, 0f, 0f);
            }

            FuiGlyph conceptMark = UIFactory.Glyph("ConceptMark", briefingContent, FuiGlyphKind.Diamond, UIFactory.Accent);
            TL(RT(conceptMark), 48f, 166f, 22f, 22f);
            Text concept = UIFactory.Text("Concept", briefingContent, st.concept, 34, TextAnchor.MiddleLeft, UIFactory.Accent);
            TL(RT(concept), 84f, 152f, w - 36f, 50f);

            Text lesson = UIFactory.WrapText("Lesson", briefingContent, st.lesson, 32, TextAnchor.UpperLeft, UIFactory.TextMain);
            TL(RT(lesson), 48f, 222f, w, 250f);

            Text objectivesLabel = UIFactory.Caption("ObjLabel", briefingContent, "OBJECTIVES", 24, TextAnchor.MiddleLeft);
            TL(RT(objectivesLabel), 48f, 492f, 300f, 36f);
            FuiRuler objRule = UIFactory.Ruler("ObjRule", briefingContent, 40, 8);
            objRule.minor = 4f;
            objRule.major = 10f;
            objRule.baseline = 1.5f;
            objRule.lineColor = UIFactory.LineDim;
            TL(RT(objRule), 220f, 504f, w - 172f, 12f);
            int best = st.isSandbox ? 0 : Progress.GetStars(st.id);
            for (int i = 0; i < st.objectives.Count && i < 3; i++)
            {
                Image star = UIFactory.StarImage("Star" + i, briefingContent, 44f);
                TL(RT(star), 48f, 544f + i * 64f, 44f, 44f);
                star.color = i < best ? UIFactory.Gold : UIFactory.StarOff;
                Text d = UIFactory.Text("Obj" + i, briefingContent, st.objectives[i].Description, 30, TextAnchor.MiddleLeft, UIFactory.TextMain);
                TL(RT(d), 110f, 544f + i * 64f, w - 62f, 44f);
            }

            FuiFrame toolsFrame = UIFactory.Frame("ToolsFrame", briefingContent, CellFill, UIFactory.LineDim, Fui.TR | Fui.BL);
            toolsFrame.cut = 14f;
            toolsFrame.lineWidth = 1.5f;
            toolsFrame.raycastTarget = false;
            TL(RT(toolsFrame), 48f, 752f, w, 120f);
            Text tools = UIFactory.WrapText("Tools", toolsFrame.transform, ToolsText(st), 27, TextAnchor.UpperLeft, UIFactory.Accent);
            UIFactory.Stretch(RT(tools), 22f, 22f, 12f, 14f);
            Text controls = UIFactory.WrapText("Controls", briefingContent,
                "드래그: 조준 (발사대에서 멀수록 세게)  ·  < > - + : 미세 조정 (FINE: 더 작게)  ·  Space: 발사", 23, TextAnchor.UpperLeft, UIFactory.TextDim);
            TL(RT(controls), 48f, 890f, w, 60f);

            Text startLabel;
            FuiFrame startFrame;
            Button start = MakeButton(briefingContent, "START", 46, true, Fui.TL | Fui.BR, out startLabel, out startFrame);
            BottomCenter(RT(startFrame), 0f, 54f, 440f, 124f, 0.5f);
            start.onClick.AddListener(() =>
            {
                MissionManager m = MissionManager.Instance;
                if (m.State == MissionState.Briefing)
                {
                    m.BeginAiming();
                }
            });
        }

        private static string ToolsText(StageDefinition st)
        {
            List<string> parts = new List<string> { "발사 (각도·세기)" };
            if (st.isSandbox)
            {
                parts.Add("PULL / PUSH 질량 " + st.anchors + "개");
            }
            else if (st.anchors > 0)
            {
                parts.Add("앵커 " + st.anchors + "개");
            }
            if (st.burns > 0)
            {
                parts.Add((st.burnDeltaV >= 0f ? "가속 분사 +" : "감속 분사 ") + st.burnDeltaV.ToString("0.0#") + " (1회)");
            }
            if (st.timingWindow)
            {
                parts.Add("발사 시점 WINDOW");
            }
            if (st.station.maxDockSpeed > 0f)
            {
                parts.Add("도킹 속도 ≤ " + st.station.maxDockSpeed.ToString("0.0#"));
            }
            string limits = "예상 경로: " + st.previewSeconds.ToString("0.#") + "초";
            if (st.maxFlightTime < 29f)
            {
                limits += "  ·  비행 제한 " + st.maxFlightTime.ToString("0.#") + "초";
            }
            return "도구: " + string.Join("  ·  ", parts.ToArray()) + "\n" + limits;
        }

        private void BuildResult()
        {
            RectTransform panel;
            result = Overlay("Result", "FLIGHT REPORT", out resultContent, out panel, 900f, 1040f);
            AddOverlayMenuButton(panel);
            resultTitle = UIFactory.Text("Title", resultContent, "DOCKED", 74, TextAnchor.MiddleCenter, UIFactory.Green);
            resultTitle.fontStyle = FontStyle.Bold;
            TL(RT(resultTitle), 0f, 18f, 900f, 96f);

            resultRecordFrame = UIFactory.Frame("RecordTag", resultContent, new Color(1f, 0.76f, 0.28f, 0.12f), UIFactory.Gold, Fui.TL | Fui.BR);
            resultRecordFrame.cut = 10f;
            resultRecordFrame.raycastTarget = false;
            TL(RT(resultRecordFrame), 450f - 130f, 118f, 260f, 44f);
            resultRecord = UIFactory.Text("Record", resultRecordFrame.transform, "NEW RECORD", 26, TextAnchor.MiddleCenter, UIFactory.Gold);
            resultRecord.fontStyle = FontStyle.Bold;
            UIFactory.Stretch(RT(resultRecord), 0f, 0f, 0f, 0f);

            for (int i = 0; i < 3; i++)
            {
                resultStars[i] = UIFactory.StarImage("Star" + i, resultContent, 118f);
                TL(RT(resultStars[i]), 450f - 200f + i * 140f - 59f, 180f, 118f, 118f);
            }
            for (int i = 0; i < 3; i++)
            {
                resultObjectiveMarks[i] = UIFactory.Glyph("Mark" + i, resultContent, FuiGlyphKind.Check, UIFactory.Green);
                TL(RT(resultObjectiveMarks[i]), 110f, 340f + i * 64f, 36f, 36f);
                resultObjectiveTexts[i] = UIFactory.Text("Obj" + i, resultContent, "", 30, TextAnchor.MiddleLeft, UIFactory.TextMain);
                TL(RT(resultObjectiveTexts[i]), 166f, 335f + i * 64f, 660f, 46f);
            }

            string[] captions = { "FLIGHT TIME", "DOCK SPEED", "TRY" };
            float cw = (900f - 96f - 2f * Gap) / 3f;
            for (int i = 0; i < 3; i++)
            {
                Text value;
                Cell(resultContent, captions[i], 48f + i * (cw + Gap), 548f, cw, 104f, 38, out value);
                resultStatValues[i] = value;
            }

            Text t;
            FuiFrame f;
            Button retry = MakeButton(resultContent, "RETRY", 40, false, Fui.TL | Fui.BL, out t, out f);
            BottomCenter(RT(f), -14f, 54f, 340f, 124f, 1f);
            retry.onClick.AddListener(() => MissionManager.Instance.Retry());

            Button next = MakeButton(resultContent, "NEXT", 40, true, Fui.TR | Fui.BR, out nextText, out f);
            BottomCenter(RT(f), 14f, 54f, 340f, 124f, 0f);
            next.onClick.AddListener(AdvanceFromResult);
        }

        private void BuildSelect()
        {
            RectTransform panel;
            select = Overlay("MissionSelect", "MISSION SELECT", out selectContent, out panel, 960f, 1560f);
        }

        private void FillSelect()
        {
            ClearChildren(selectContent);
            Text header = UIFactory.Text("Header", selectContent, "MISSIONS", 48, TextAnchor.MiddleLeft, UIFactory.TextMain);
            header.fontStyle = FontStyle.Bold;
            TL(RT(header), 48f, 16f, 500f, 66f);
            Image total = UIFactory.StarImage("TotalStar", selectContent, 42f);
            total.color = UIFactory.Gold;
            TR(RT(total), 210f, 28f, 42f, 42f);
            Text totalText = UIFactory.Text("Total", selectContent, Progress.TotalStars() + " / " + (StageLibrary.Count * 3), 32, TextAnchor.MiddleLeft, UIFactory.Gold);
            TR(RT(totalText), 48f, 20f, 156f, 58f);

            MissionManager m = MissionManager.Instance;
            int rows = StageLibrary.Count + 1;
            float rowH = 128f;
            float y = 104f;
            for (int i = 0; i < rows; i++)
            {
                bool sandbox = i == StageLibrary.Count;
                StageDefinition st = sandbox ? StageLibrary.Sandbox() : StageLibrary.Get(i);
                bool unlocked = sandbox || Progress.IsUnlocked(i);
                int index = i;
                bool current = m != null && (sandbox ? m.StageIndex < 0 : m.StageIndex == i);
                Text label;
                FuiFrame bg;
                Button b = MakeButton(selectContent, "", 10, false, i % 2 == 0 ? Fui.TL | Fui.BR : Fui.TR | Fui.BL, out label, out bg);
                b.interactable = unlocked;
                bg.Set(current ? new Color(0.3f, 0.95f, 1f, 0.16f) : ChipFill, st.isHard ? UIFactory.Warn : current ? UIFactory.Accent : UIFactory.LineDim);
                if (current)
                {
                    bg.bracket = 18f;
                }
                TL(RT(bg), 48f, y, 960f - 96f, rowH - 16f);
                b.onClick.AddListener(() =>
                {
                    ShowSelect(false);
                    if (index == StageLibrary.Count)
                    {
                        MissionManager.Instance.LoadSandbox();
                    }
                    else
                    {
                        MissionManager.Instance.LoadStage(index);
                    }
                });
                Text code = UIFactory.Text("Code", bg.transform, st.code, 30, TextAnchor.MiddleLeft, st.isHard ? UIFactory.Warn : UIFactory.Accent);
                code.fontStyle = FontStyle.Bold;
                TL(RT(code), 26f, 10f, 140f, 54f);
                Text name = UIFactory.Text("Name", bg.transform, st.title, 32, TextAnchor.MiddleLeft, UIFactory.TextMain);
                name.fontStyle = FontStyle.Bold;
                TL(RT(name), 150f, 10f, 520f, 54f);
                string detail = unlocked ? st.concept : (st.isHard
                    ? "LOCKED · 일반 임무 도킹 + 별 " + CampaignSave.DefaultHardUnlockStars + "개"
                    : "LOCKED · 이전 챕터 일반 임무를 클리어하세요");
                Text concept = UIFactory.Text("Concept", bg.transform, detail, 23, TextAnchor.MiddleLeft, UIFactory.TextDim);
                TL(RT(concept), 150f, 62f, 520f, 36f);
                if (!sandbox)
                {
                    int stars = Progress.GetStars(st.id);
                    for (int s = 0; s < 3; s++)
                    {
                        Image star = UIFactory.StarImage("S" + s, bg.transform, 42f);
                        star.color = s < stars ? UIFactory.Gold : UIFactory.StarOff;
                        TR(RT(star), 24f + (2 - s) * 48f, 34f, 42f, 42f);
                    }
                }
                y += rowH;
            }

            Text closeLabel;
            FuiFrame closeFrame;
            Button close = MakeButton(selectContent, "CLOSE", 36, false, Fui.TL | Fui.BR, out closeLabel, out closeFrame);
            BottomCenter(RT(closeFrame), 0f, 44f, 360f, 112f, 0.5f);
            close.onClick.AddListener(() => ShowSelect(false));
        }

        public void ShowSelect(bool show)
        {
            if (show)
            {
                pauseMenu.SetActive(false);
                FillSelect();
            }
            select.SetActive(show);
            MissionManager.Instance.SetPaused(show);
        }

        // ================================================================== events

        private void OnStageLoaded()
        {
            MissionManager m = MissionManager.Instance;
            StageDefinition st = m.Stage;
            pauseMenu.SetActive(false);
            select.SetActive(false);
            titleText.text = st.code + "  //  " + st.title;
            subtitleText.text = (st.isSandbox ? "LAB" : "CH." + st.chapter) + "  ·  " + st.concept;
            int best = st.isSandbox ? 0 : Progress.GetStars(st.id);
            for (int i = 0; i < 3; i++)
            {
                bestStars[i].color = i < best ? UIFactory.Gold : UIFactory.StarOff;
                bool has = i < st.objectives.Count;
                chipFrames[i].gameObject.SetActive(has);
                if (has)
                {
                    chipTexts[i].text = st.objectives[i].Label;
                    SetChip(i, false);
                }
            }
            RebuildBottomPanel(st);
            FillBriefing(st);
            failHint = null;
            shownAngle = -1f;
            shownPower = -1f;
            shownWindow = -1.0;
            shownStrength = -1f;
            shownAttempts = -1;
            shownHint = null;
            shownVersion = -1;
            OnStateChanged();
        }

        private void SetChip(int i, bool met)
        {
            chipFrames[i].Set(met ? new Color(0.35f, 1f, 0.62f, 0.12f) : ChipFill, met ? UIFactory.Green : UIFactory.LineDim);
            chipMarks[i].Kind = met ? FuiGlyphKind.Square : FuiGlyphKind.SquareOutline;
            chipMarks[i].color = met ? UIFactory.Green : UIFactory.LineDim;
        }

        private void OnStateChanged()
        {
            MissionManager m = MissionManager.Instance;
            if (m == null || m.Stage == null)
            {
                return;
            }
            briefing.SetActive(m.State == MissionState.Briefing);
            bool success = m.State == MissionState.Result && m.LastDocked;
            result.SetActive(success);
            bool flying = m.State == MissionState.Flying;
            if (aimGroup != null)
            {
                aimGroup.gameObject.SetActive(!flying);
                flightGroup.gameObject.SetActive(flying);
            }
            if (success)
            {
                FillResult(m);
            }
            if (m.State == MissionState.Briefing)
            {
                FillBriefing(m.Stage);
            }
            shownVersion = -1;
        }

        private void OnFlightEnded(FlightState f)
        {
            MissionManager m = MissionManager.Instance;
            if (f.status != FlightStatus.Docked)
            {
                failHint = MissionRules.FailureText(f, m.Stage);
                failHintUntil = Time.unscaledTime + 3.5f;
            }
            else
            {
                failHint = null;
            }
            // Objective chips show what the last flight achieved.
            for (int i = 0; i < 3 && i < m.Stage.objectives.Count; i++)
            {
                bool met = m.LastObjectives != null && i < m.LastObjectives.Length && m.LastObjectives[i];
                SetChip(i, met);
            }
            int best = m.Stage.isSandbox ? 0 : Progress.GetStars(m.Stage.id);
            for (int i = 0; i < 3; i++)
            {
                bestStars[i].color = i < best ? UIFactory.Gold : UIFactory.StarOff;
            }
        }

        private void FillResult(MissionManager m)
        {
            StageDefinition st = m.Stage;
            FlightState f = m.LastResult;
            resultTitle.text = m.HintTier >= 3 ? "DOCKED  ·  HINT 3  /  ★★ MAX" : "DOCKED";
            resultRecordFrame.gameObject.SetActive(m.LastNewRecord);
            for (int i = 0; i < 3; i++)
            {
                resultStars[i].color = i < m.LastStars ? UIFactory.Gold : UIFactory.StarOff;
                bool has = i < st.objectives.Count;
                resultObjectiveTexts[i].gameObject.SetActive(has);
                resultObjectiveMarks[i].gameObject.SetActive(has);
                if (has)
                {
                    bool met = m.LastObjectives[i];
                    resultObjectiveTexts[i].text = st.objectives[i].Description;
                    resultObjectiveTexts[i].color = met ? UIFactory.TextMain : UIFactory.TextDim;
                    resultObjectiveMarks[i].Kind = met ? FuiGlyphKind.Check : FuiGlyphKind.Cross;
                    resultObjectiveMarks[i].color = met ? UIFactory.Green : UIFactory.StarOff;
                }
            }
            resultStatValues[0].text = f.FlightTime.ToString("0.0") + "s";
            resultStatValues[1].text = f.arrivalSpeed.ToString("0.00");
            resultStatValues[2].text = m.Attempts.ToString("00");
            RefreshReplayChoices(m);
            nextText.text = m.HasNextStage ? "NEXT" : (m.StageIndex == StageLibrary.Count - 1 ? "SANDBOX" : "MISSIONS");
        }

        // ================================================================== per frame

        private void Update()
        {
            MissionManager m = MissionManager.Instance;
            if (m == null || m.Stage == null || canvas == null)
            {
                return;
            }
            if (m.State == MissionState.Flying)
            {
                RefreshFlight(m);
            }
            else
            {
                RefreshAim(m);
            }
            RefreshHint(m);
            RefreshHintAction(m);
            if (m.Attempts != shownAttempts)
            {
                shownAttempts = m.Attempts;
                attemptsText.text = "TRY " + m.Attempts.ToString("00");
            }
            ReportReservedArea();
        }

        private void RefreshAim(MissionManager m)
        {
            if (angleText == null)
            {
                return;
            }
            FlightPlan p = m.Plan;
            if (!Mathf.Approximately(p.angleDeg, shownAngle))
            {
                shownAngle = p.angleDeg;
                angleText.text = p.angleDeg.ToString("0.0") + "°";
                angleRuler.Marker = Mathf.Repeat(p.angleDeg, 360f) / 360f;
            }
            if (!Mathf.Approximately(m.Power, shownPower))
            {
                shownPower = m.Power;
                powerText.text = (m.Power * 100f).ToString("0.0") + "%";
                powerBar.Value = m.Power;
            }
            if (fineMode != shownFine)
            {
                shownFine = fineMode;
                fineFrame.Set(fineMode ? UIFactory.AccentFill : UIFactory.AccentDim, fineMode ? UIFactory.Accent : UIFactory.Line);
                fineText.color = fineMode ? UIFactory.TextOnAccent : UIFactory.TextMain;
                fineText.text = fineMode ? "FINE\nON" : "FINE";
            }
            if (windowSlider != null && p.launchTime != shownWindow)
            {
                shownWindow = p.launchTime;
                windowSlider.SetValueWithoutNotify((float)p.launchTime);
                windowText.text = "T+" + p.launchTime.ToString("0.00") + "s";
            }
            if (strengthSlider != null && !Mathf.Approximately(m.AnchorStrength, shownStrength))
            {
                shownStrength = m.AnchorStrength;
                strengthSlider.SetValueWithoutNotify(m.AnchorStrength);
                strengthText.text = m.AnchorStrength.ToString("0.0");
            }
            if (shownVersion != m.PlanVersion)
            {
                shownVersion = m.PlanVersion;
                for (int i = 0; i < toolButtons.Count; i++)
                {
                    bool active = toolModes[i] == m.Mode;
                    Color accent = toolModes[i] == ToolMode.Push ? UIFactory.Violet :
                        toolModes[i] == ToolMode.Burn ? UIFactory.Warn : UIFactory.Accent;
                    toolFrames[i].Set(active ? new Color(accent.r, accent.g, accent.b, 0.82f) : UIFactory.AccentDim,
                                      active ? accent : UIFactory.Line);
                    toolFrames[i].bracket = active ? 12f : 0f;
                    toolTexts[i].color = active ? UIFactory.TextOnAccent : UIFactory.TextMain;
                    if (toolModes[i] == ToolMode.Anchor && !m.Stage.isSandbox)
                    {
                        toolTexts[i].text = "ANCHOR " + m.AnchorsRemaining;
                    }
                    else if (toolModes[i] == ToolMode.Anchor || toolModes[i] == ToolMode.Push)
                    {
                        toolTexts[i].text = (toolModes[i] == ToolMode.Push ? "PUSH " : "PULL ") + m.AnchorsRemaining;
                    }
                }
                removeButton.interactable = m.CanRemove;
                launchButton.interactable = m.CanEditPlan;
            }
        }

        private void RefreshFlight(MissionManager m)
        {
            FlightState f = m.Flight;
            int tenths = Mathf.FloorToInt(f.FlightTime * 10f);
            int beacons = CountBits(f.beacons);
            if (tenths != shownFlightTenths || beacons != shownBeacons)
            {
                shownFlightTenths = tenths;
                shownBeacons = beacons;
                string text = "T " + (tenths / 10f).ToString("0.0") + "s     V " + f.velocity.magnitude.ToString("0.00");
                if (m.Stage.beacons.Count > 0)
                {
                    text += "     BCN " + beacons + "/" + m.Stage.beacons.Count;
                }
                flightText.text = text;
            }
            speedButtonText.text = m.FastForward ? "x2.5" : "x1";
        }

        private void RefreshHint(MissionManager m)
        {
            string text;
            Color color = UIFactory.TextDim;
            bool showFailure = failHint != null && (m.State == MissionState.Result ||
                (m.State == MissionState.Aiming && Time.unscaledTime < failHintUntil));
            if (failureReportFrame.gameObject.activeSelf != showFailure)
                failureReportFrame.gameObject.SetActive(showFailure);
            if (showFailure)
            {
                text = failHint;
                color = UIFactory.Warn;
            }
            else if (m.State == MissionState.Aiming)
            {
                text = AimHint(m);
            }
            else
            {
                text = "";
            }
            if (text != shownHint)
            {
                shownHint = text;
                hintText.text = text.Length > 0 ? ">  " + text : "";
                hintText.color = color;
            }
        }

        private string AimHint(MissionManager m)
        {
            if (m.HintTier > 0)
            {
                return m.HintMessage;
            }
            switch (m.Mode)
            {
                case ToolMode.Anchor:
                    return m.AnchorsRemaining > 0 ? "빈 곳을 눌러 질량을 놓고, 끌어서 옮기세요" : "놓은 질량을 끌어서 옮기세요 (REMOVE로 제거)";
                case ToolMode.Push:
                    return "빈 곳을 눌러 밀어내는 질량을 놓으세요";
                case ToolMode.Burn:
                    return m.Plan.HasBurn ? "주황 노드를 경로 위에서 끌어 분사 지점을 바꾸세요" : "예상 경로를 눌러 분사 지점을 정하세요";
                default:
                    TrajectoryPreview preview = TrajectoryPreview.Instance;
                    if (preview != null && preview.PlanEnd.status == FlightStatus.TooFast)
                    {
                        float arrivalSpeed = preview.PlanEnd.arrivalSpeed;
                        if (speedWarning == null || arrivalSpeed != lastHintArrivalSpeed)
                        {
                            lastHintArrivalSpeed = arrivalSpeed;
                            speedWarning = "이대로면 너무 빨라 도킹에 실패합니다 (" + arrivalSpeed.ToString("0.00") + ")";
                        }
                        return speedWarning;
                    }
                    return m.Stage.hint;
            }
        }

        private static int CountBits(uint v)
        {
            int c = 0;
            while (v != 0)
            {
                c += (int)(v & 1u);
                v >>= 1;
            }
            return c;
        }

        private void ReportReservedArea()
        {
            topBar.GetWorldCorners(corners);
            float top = Mathf.Max(0f, Screen.height - corners[0].y);
            bottomPanel.GetWorldCorners(corners);
            float bottom = Mathf.Max(0f, corners[1].y);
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
