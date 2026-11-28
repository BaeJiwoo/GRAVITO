using System.Collections.Generic;
using Gravito.Sim;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Gravito
{
    /// <summary>
    /// Mission HUD built in code: top bar (menu, title, best stars, objectives), hint line,
    /// bottom panel (tools, fine aim, launch window, launch / reset / remove), flight panel,
    /// briefing card, result card and mission select. Reports its screen coverage to CameraRig.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class MissionHUD : MonoBehaviour
    {
        public static MissionHUD Instance { get; private set; }

        [SerializeField] private Vector2 referenceResolution = new Vector2(1080f, 1920f);

        private const float Margin = 20f;
        private const float ColumnWidth = 1080f - Margin * 2f;
        private const float TopBarHeight = 214f;
        private const float Pad = 22f;
        private const float RowHeight = 116f;
        private const float Gap = 14f;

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
        private readonly Image[] chipImages = new Image[3];
        private readonly Text[] chipTexts = new Text[3];
        private Text hintText;

        // aim panel
        private RectTransform aimGroup;
        private readonly List<Button> toolButtons = new List<Button>();
        private readonly List<ToolMode> toolModes = new List<ToolMode>();
        private readonly List<Image> toolImages = new List<Image>();
        private readonly List<Text> toolTexts = new List<Text>();
        private Text angleText;
        private Text powerText;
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
        private RectTransform briefingPanel;
        private GameObject result;
        private RectTransform resultPanel;
        private GameObject select;
        private RectTransform selectPanel;
        private Text resultTitle;
        private Text resultRecord;
        private readonly Image[] resultStars = new Image[3];
        private readonly Text[] resultObjectiveTexts = new Text[3];
        private readonly Image[] resultObjectiveMarks = new Image[3];
        private Text resultStats;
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
        private int shownVersion = -1;
        private float failHintUntil;
        private string failHint;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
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

        private static RectTransform RT(Component c)
        {
            return (RectTransform)c.transform;
        }

        private static Button MakeButton(Transform parent, string label, int size, Color bg, out Text text, out Image image)
        {
            Button b = UIFactory.Button("Btn_" + label, parent, label, size, out text, out image);
            image.color = bg;
            return b;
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

            hintText = UIFactory.WrapText("Hint", safe, "", 30, TextAnchor.UpperCenter, UIFactory.TextDim);
            RectTransform h = RT(hintText);
            h.anchorMin = new Vector2(0.5f, 1f);
            h.anchorMax = new Vector2(0.5f, 1f);
            h.pivot = new Vector2(0.5f, 1f);
            h.anchoredPosition = new Vector2(0f, -(Margin + TopBarHeight + 14f));
            h.sizeDelta = new Vector2(1000f, 90f);

            Image panel = UIFactory.Image("BottomPanel", safe, UIFactory.Panel, UIFactory.Rounded);
            bottomPanel = RT(panel);
            bottomPanel.anchorMin = new Vector2(0.5f, 0f);
            bottomPanel.anchorMax = new Vector2(0.5f, 0f);
            bottomPanel.pivot = new Vector2(0.5f, 0f);

            BuildBriefing();
            BuildResult();
            BuildSelect();
        }

        private void BuildTopBar()
        {
            Image bg = UIFactory.Image("TopBar", safe, UIFactory.Panel, UIFactory.Rounded);
            topBar = RT(bg);
            // Fixed-width centered column: identical on portrait phones, tidy on wide editor windows.
            topBar.anchorMin = new Vector2(0.5f, 1f);
            topBar.anchorMax = new Vector2(0.5f, 1f);
            topBar.pivot = new Vector2(0.5f, 1f);
            topBar.sizeDelta = new Vector2(ColumnWidth, TopBarHeight);
            topBar.anchoredPosition = new Vector2(0f, -Margin);

            // Menu button with a drawn "hamburger" icon (no font glyph needed).
            Text menuLabel;
            Image menuImage;
            Button menu = MakeButton(topBar, "", 10, UIFactory.AccentDim, out menuLabel, out menuImage);
            TL(RT(menuImage), 20f, 20f, 110f, 110f);
            for (int i = 0; i < 3; i++)
            {
                Image bar = UIFactory.Image("Bar" + i, menuImage.transform, UIFactory.TextMain, null);
                bar.raycastTarget = false;
                RectTransform br = RT(bar);
                br.anchorMin = new Vector2(0.5f, 0.5f);
                br.anchorMax = new Vector2(0.5f, 0.5f);
                br.sizeDelta = new Vector2(52f, 7f);
                br.anchoredPosition = new Vector2(0f, 16f - i * 16f);
            }
            menu.onClick.AddListener(() => ShowSelect(true));

            titleText = UIFactory.Text("Title", topBar, "", 40, TextAnchor.MiddleLeft, UIFactory.TextMain);
            titleText.fontStyle = FontStyle.Bold;
            TL(RT(titleText), 150f, 22f, 520f, 58f);
            subtitleText = UIFactory.Text("Subtitle", topBar, "", 26, TextAnchor.MiddleLeft, UIFactory.TextDim);
            TL(RT(subtitleText), 150f, 82f, 520f, 40f);

            Text helpLabel;
            Image helpImage;
            Button help = MakeButton(topBar, "?", 48, UIFactory.AccentDim, out helpLabel, out helpImage);
            TR(RT(helpImage), 20f, 20f, 110f, 110f);
            help.onClick.AddListener(() =>
            {
                if (MissionManager.Instance != null)
                {
                    MissionManager.Instance.ShowBriefing();
                }
            });

            for (int i = 0; i < 3; i++)
            {
                bestStars[i] = UIFactory.StarImage("Best" + i, topBar, 52f);
                TR(RT(bestStars[i]), 150f + (2 - i) * 58f, 26f, 52f, 52f);
            }
            attemptsText = UIFactory.Text("Attempts", topBar, "", 24, TextAnchor.MiddleRight, UIFactory.TextDim);
            TR(RT(attemptsText), 150f, 86f, 220f, 36f);

            float chipW = (1080f - Margin * 2f - 40f - 24f) / 3f;
            for (int i = 0; i < 3; i++)
            {
                chipImages[i] = UIFactory.Image("Objective" + i, topBar, new Color(0.1f, 0.3f, 0.4f, 0.45f), UIFactory.Rounded);
                chipImages[i].raycastTarget = false;
                TL(RT(chipImages[i]), 20f + i * (chipW + 12f), 146f, chipW, 50f);
                chipTexts[i] = UIFactory.Text("Text", chipImages[i].transform, "", 22, TextAnchor.MiddleCenter, UIFactory.TextMain);
                UIFactory.Stretch(RT(chipTexts[i]), 8f, 8f, 0f, 0f);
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
            toolImages.Clear();
            toolTexts.Clear();
            windowSlider = null;
            windowText = null;
            strengthSlider = null;
            strengthText = null;

            aimGroup = UIFactory.Rect("AimGroup", bottomPanel);
            UIFactory.Stretch(aimGroup, 0f, 0f, 0f, 0f);
            float inner = 1080f - Margin * 2f - Pad * 2f;
            float y = Pad;

            // Tools row.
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
                    Image img;
                    Button b = MakeButton(aimGroup, ToolLabel(st, mode), 32, UIFactory.AccentDim, out t, out img);
                    TL(RT(img), Pad + i * (w + Gap), y, w, RowHeight - 10f);
                    b.onClick.AddListener(() => MissionManager.Instance.SetMode(mode));
                    toolButtons.Add(b);
                    toolModes.Add(mode);
                    toolImages.Add(img);
                    toolTexts.Add(t);
                }
                y += RowHeight - 10f + Gap;
            }

            // Fine aim row: [<] ANGLE [>]   [-] POWER [+]
            {
                float bw = 104f;
                float half = (inner - Gap) * 0.5f;
                float rw = half - bw * 2f;
                AddNudge(aimGroup, "<", Pad, y, bw, () => MissionManager.Instance.NudgeAngle(0.5f));
                angleText = UIFactory.Text("Angle", aimGroup, "", 30, TextAnchor.MiddleCenter, UIFactory.TextMain);
                TL(RT(angleText), Pad + bw, y, rw, RowHeight - 10f);
                AddNudge(aimGroup, ">", Pad + bw + rw, y, bw, () => MissionManager.Instance.NudgeAngle(-0.5f));
                float x2 = Pad + half + Gap;
                AddNudge(aimGroup, "-", x2, y, bw, () => MissionManager.Instance.NudgePower(-0.01f));
                powerText = UIFactory.Text("Power", aimGroup, "", 30, TextAnchor.MiddleCenter, UIFactory.TextMain);
                TL(RT(powerText), x2 + bw, y, rw, RowHeight - 10f);
                AddNudge(aimGroup, "+", x2 + bw + rw, y, bw, () => MissionManager.Instance.NudgePower(0.01f));
                y += RowHeight - 10f + Gap;
            }

            if (st.timingWindow)
            {
                windowText = UIFactory.Text("Window", aimGroup, "", 28, TextAnchor.MiddleLeft, UIFactory.TextMain);
                TL(RT(windowText), Pad + 8f, y, 300f, RowHeight - 16f);
                windowSlider = UIFactory.Slider("WindowSlider", aimGroup, 0f, st.windowMax, 0f);
                TL(RT(windowSlider), Pad + 300f, y, inner - 300f, RowHeight - 16f);
                windowSlider.onValueChanged.AddListener(v => MissionManager.Instance.SetLaunchTime(v));
                y += RowHeight - 16f + Gap;
            }

            if (st.isSandbox)
            {
                strengthText = UIFactory.Text("Strength", aimGroup, "", 28, TextAnchor.MiddleLeft, UIFactory.TextMain);
                TL(RT(strengthText), Pad + 8f, y, 300f, RowHeight - 16f);
                strengthSlider = UIFactory.Slider("StrengthSlider", aimGroup, 1f, 30f, st.anchorMu);
                TL(RT(strengthSlider), Pad + 300f, y, inner - 300f, RowHeight - 16f);
                strengthSlider.onValueChanged.AddListener(v => MissionManager.Instance.SetAnchorStrength(v));
                y += RowHeight - 16f + Gap;
            }

            // Actions.
            {
                float side = 240f;
                Text t;
                Image img;
                Button reset = MakeButton(aimGroup, "RESET", 32, UIFactory.AccentDim, out t, out img);
                TL(RT(img), Pad, y, side, RowHeight);
                reset.onClick.AddListener(() => MissionManager.Instance.ResetPlan());

                Text launchLabel;
                launchButton = MakeButton(aimGroup, "LAUNCH", 44, new Color(0.2f, 0.95f, 1f, 0.42f), out launchLabel, out img);
                TL(RT(img), Pad + side + Gap, y, inner - side * 2f - Gap * 2f, RowHeight);
                launchButton.onClick.AddListener(() => MissionManager.Instance.Launch());

                removeButton = MakeButton(aimGroup, "REMOVE", 32, UIFactory.AccentDim, out t, out img);
                TL(RT(img), Pad + inner - side, y, side, RowHeight);
                removeButton.onClick.AddListener(() => MissionManager.Instance.RemoveSelected());
                y += RowHeight + Pad;
            }

            float height = y;
            bottomPanel.sizeDelta = new Vector2(ColumnWidth, height);
            bottomPanel.anchoredPosition = new Vector2(0f, Margin);

            // Flight group occupies the same panel.
            flightGroup = UIFactory.Rect("FlightGroup", bottomPanel);
            UIFactory.Stretch(flightGroup, 0f, 0f, 0f, 0f);
            flightText = UIFactory.Text("FlightInfo", flightGroup, "", 34, TextAnchor.MiddleLeft, UIFactory.TextMain);
            RectTransform ft = RT(flightText);
            ft.anchorMin = new Vector2(0f, 0.5f);
            ft.anchorMax = new Vector2(0f, 0.5f);
            ft.pivot = new Vector2(0f, 0.5f);
            ft.anchoredPosition = new Vector2(Pad + 10f, 0f);
            ft.sizeDelta = new Vector2(560f, RowHeight);
            {
                Text t;
                Image img;
                Button speed = MakeButton(flightGroup, "x1", 34, UIFactory.AccentDim, out speedButtonText, out img);
                RectTransform r = RT(img);
                r.anchorMin = new Vector2(1f, 0.5f);
                r.anchorMax = new Vector2(1f, 0.5f);
                r.pivot = new Vector2(1f, 0.5f);
                r.anchoredPosition = new Vector2(-Pad - 230f - Gap, 0f);
                r.sizeDelta = new Vector2(150f, RowHeight);
                speed.onClick.AddListener(() => MissionManager.Instance.FastForward = !MissionManager.Instance.FastForward);

                Button abort = MakeButton(flightGroup, "ABORT", 34, new Color(1f, 0.45f, 0.3f, 0.3f), out t, out img);
                r = RT(img);
                r.anchorMin = new Vector2(1f, 0.5f);
                r.anchorMax = new Vector2(1f, 0.5f);
                r.pivot = new Vector2(1f, 0.5f);
                r.anchoredPosition = new Vector2(-Pad, 0f);
                r.sizeDelta = new Vector2(230f, RowHeight);
                abort.onClick.AddListener(() => MissionManager.Instance.Abort());
            }
        }

        private static void AddNudge(Transform parent, string label, float x, float y, float w, UnityEngine.Events.UnityAction action)
        {
            Text t;
            Image img;
            Button b = MakeButton(parent, label, 44, UIFactory.AccentDim, out t, out img);
            TL(RT(img), x, y, w, RowHeight - 10f);
            b.onClick.AddListener(action);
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

        private GameObject Overlay(string name, out RectTransform panel, float width, float height)
        {
            Image dim = UIFactory.Image(name, safe, new Color(0f, 0.01f, 0.03f, 0.72f), null);
            UIFactory.Stretch(RT(dim), 0f, 0f, 0f, 0f);
            Image p = UIFactory.Image("Panel", dim.transform, new Color(0.02f, 0.07f, 0.12f, 0.96f), UIFactory.Rounded);
            panel = RT(p);
            panel.anchorMin = new Vector2(0.5f, 0.5f);
            panel.anchorMax = new Vector2(0.5f, 0.5f);
            panel.pivot = new Vector2(0.5f, 0.5f);
            panel.anchoredPosition = Vector2.zero;
            panel.sizeDelta = new Vector2(width, height);
            dim.gameObject.SetActive(false);
            return dim.gameObject;
        }

        private void BuildBriefing()
        {
            briefing = Overlay("Briefing", out briefingPanel, 960f, 1150f);
        }

        private void FillBriefing(StageDefinition st)
        {
            for (int i = briefingPanel.childCount - 1; i >= 0; i--)
            {
                Destroy(briefingPanel.GetChild(i).gameObject);
            }
            float w = 960f - 96f;
            Text chapter = UIFactory.Text("Chapter", briefingPanel,
                st.isSandbox ? "SANDBOX" : "CHAPTER " + st.chapter + "  ·  " + StageLibrary.ChapterName(st.chapter), 28, TextAnchor.MiddleLeft, UIFactory.TextDim);
            TL(RT(chapter), 48f, 40f, w, 40f);

            Text title = UIFactory.Text("Title", briefingPanel, st.code + "   " + st.title, 58, TextAnchor.MiddleLeft, UIFactory.TextMain);
            title.fontStyle = FontStyle.Bold;
            TL(RT(title), 48f, 90f, w, 76f);
            if (st.isHard)
            {
                Text hard = UIFactory.Text("Hard", briefingPanel, "HARD", 30, TextAnchor.MiddleCenter, UIFactory.Warn);
                hard.fontStyle = FontStyle.Bold;
                TR(RT(hard), 48f, 44f, 140f, 44f);
            }

            Text concept = UIFactory.Text("Concept", briefingPanel, st.concept, 36, TextAnchor.MiddleLeft, UIFactory.Accent);
            TL(RT(concept), 48f, 180f, w, 52f);

            Text lesson = UIFactory.WrapText("Lesson", briefingPanel, st.lesson, 34, TextAnchor.UpperLeft, UIFactory.TextMain);
            TL(RT(lesson), 48f, 250f, w, 250f);

            Text objectivesLabel = UIFactory.Text("ObjLabel", briefingPanel, "OBJECTIVES", 26, TextAnchor.MiddleLeft, UIFactory.TextDim);
            TL(RT(objectivesLabel), 48f, 515f, w, 40f);
            int best = st.isSandbox ? 0 : Progress.GetStars(st.id);
            for (int i = 0; i < st.objectives.Count && i < 3; i++)
            {
                Image star = UIFactory.StarImage("Star" + i, briefingPanel, 46f);
                TL(RT(star), 48f, 565f + i * 66f, 46f, 46f);
                star.color = i < best ? UIFactory.Gold : UIFactory.StarOff;
                Text d = UIFactory.Text("Obj" + i, briefingPanel, st.objectives[i].Description, 32, TextAnchor.MiddleLeft, UIFactory.TextMain);
                TL(RT(d), 112f, 565f + i * 66f, w - 64f, 46f);
            }

            Text tools = UIFactory.WrapText("Tools", briefingPanel, ToolsText(st), 28, TextAnchor.UpperLeft, UIFactory.Accent);
            TL(RT(tools), 48f, 780f, w, 80f);
            Text controls = UIFactory.WrapText("Controls", briefingPanel,
                "드래그: 조준 (발사대에서 멀수록 세게)  ·  < > - + : 미세 조정  ·  Space: 발사", 24, TextAnchor.UpperLeft, UIFactory.TextDim);
            TL(RT(controls), 48f, 870f, w, 60f);

            Text startLabel;
            Image startImage;
            Button start = MakeButton(briefingPanel, "START", 46, new Color(0.2f, 0.95f, 1f, 0.42f), out startLabel, out startImage);
            RectTransform sr = RT(startImage);
            sr.anchorMin = new Vector2(0.5f, 0f);
            sr.anchorMax = new Vector2(0.5f, 0f);
            sr.pivot = new Vector2(0.5f, 0f);
            sr.anchoredPosition = new Vector2(0f, 48f);
            sr.sizeDelta = new Vector2(440f, 130f);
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
            return "도구: " + string.Join("  ·  ", parts.ToArray()) + "\n예상 경로: " + st.previewSeconds.ToString("0.#") + "초";
        }

        private void BuildResult()
        {
            result = Overlay("Result", out resultPanel, 900f, 980f);
            resultTitle = UIFactory.Text("Title", resultPanel, "DOCKED", 76, TextAnchor.MiddleCenter, UIFactory.Green);
            resultTitle.fontStyle = FontStyle.Bold;
            TL(RT(resultTitle), 0f, 40f, 900f, 100f);
            resultRecord = UIFactory.Text("Record", resultPanel, "", 30, TextAnchor.MiddleCenter, UIFactory.Gold);
            TL(RT(resultRecord), 0f, 140f, 900f, 44f);
            for (int i = 0; i < 3; i++)
            {
                resultStars[i] = UIFactory.StarImage("Star" + i, resultPanel, 124f);
                TL(RT(resultStars[i]), 450f - 200f + i * 140f - 62f + 0f, 200f, 124f, 124f);
            }
            for (int i = 0; i < 3; i++)
            {
                resultObjectiveMarks[i] = UIFactory.Image("Mark" + i, resultPanel, UIFactory.StarOff, UIFactory.Circle);
                resultObjectiveMarks[i].raycastTarget = false;
                TL(RT(resultObjectiveMarks[i]), 120f, 372f + i * 64f, 30f, 30f);
                resultObjectiveTexts[i] = UIFactory.Text("Obj" + i, resultPanel, "", 32, TextAnchor.MiddleLeft, UIFactory.TextMain);
                TL(RT(resultObjectiveTexts[i]), 170f, 364f + i * 64f, 640f, 46f);
            }
            resultStats = UIFactory.Text("Stats", resultPanel, "", 28, TextAnchor.MiddleCenter, UIFactory.TextDim);
            TL(RT(resultStats), 0f, 580f, 900f, 44f);

            Text t;
            Image img;
            Button retry = MakeButton(resultPanel, "RETRY", 40, UIFactory.AccentDim, out t, out img);
            RectTransform r = RT(img);
            r.anchorMin = new Vector2(0.5f, 0f);
            r.anchorMax = new Vector2(0.5f, 0f);
            r.pivot = new Vector2(1f, 0f);
            r.anchoredPosition = new Vector2(-14f, 50f);
            r.sizeDelta = new Vector2(340f, 130f);
            retry.onClick.AddListener(() => MissionManager.Instance.Retry());

            Button next = MakeButton(resultPanel, "NEXT", 40, new Color(0.2f, 0.95f, 1f, 0.42f), out nextText, out img);
            r = RT(img);
            r.anchorMin = new Vector2(0.5f, 0f);
            r.anchorMax = new Vector2(0.5f, 0f);
            r.pivot = new Vector2(0f, 0f);
            r.anchoredPosition = new Vector2(14f, 50f);
            r.sizeDelta = new Vector2(340f, 130f);
            next.onClick.AddListener(() => MissionManager.Instance.LoadNext());
        }

        private void BuildSelect()
        {
            select = Overlay("MissionSelect", out selectPanel, 960f, 1500f);
        }

        private void FillSelect()
        {
            for (int i = selectPanel.childCount - 1; i >= 0; i--)
            {
                Destroy(selectPanel.GetChild(i).gameObject);
            }
            Text header = UIFactory.Text("Header", selectPanel, "MISSIONS", 52, TextAnchor.MiddleLeft, UIFactory.TextMain);
            header.fontStyle = FontStyle.Bold;
            TL(RT(header), 48f, 36f, 500f, 70f);
            Image total = UIFactory.StarImage("TotalStar", selectPanel, 44f);
            total.color = UIFactory.Gold;
            TR(RT(total), 210f, 48f, 44f, 44f);
            Text totalText = UIFactory.Text("Total", selectPanel, Progress.TotalStars() + " / " + (StageLibrary.Count * 3), 34, TextAnchor.MiddleLeft, UIFactory.Gold);
            TR(RT(totalText), 48f, 40f, 156f, 60f);

            MissionManager m = MissionManager.Instance;
            int rows = StageLibrary.Count + 1;
            float rowH = 128f;
            float y = 140f;
            for (int i = 0; i < rows; i++)
            {
                bool sandbox = i == StageLibrary.Count;
                StageDefinition st = sandbox ? StageLibrary.Sandbox() : StageLibrary.Get(i);
                int index = i;
                bool current = m != null && (sandbox ? m.StageIndex < 0 : m.StageIndex == i);
                Text label;
                Image bg;
                Button b = MakeButton(selectPanel, "", 10, current ? new Color(0.2f, 0.95f, 1f, 0.3f) : UIFactory.AccentDim, out label, out bg);
                TL(RT(bg), 48f, y, 960f - 96f, rowH - 14f);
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
                Text name = UIFactory.Text("Name", bg.transform, st.code + "   " + st.title, 34, TextAnchor.MiddleLeft, st.isHard ? UIFactory.Warn : UIFactory.TextMain);
                name.fontStyle = FontStyle.Bold;
                TL(RT(name), 28f, 10f, 620f, 56f);
                Text concept = UIFactory.Text("Concept", bg.transform, st.concept, 24, TextAnchor.MiddleLeft, UIFactory.TextDim);
                TL(RT(concept), 28f, 64f, 620f, 36f);
                if (!sandbox)
                {
                    int stars = Progress.GetStars(st.id);
                    for (int s = 0; s < 3; s++)
                    {
                        Image star = UIFactory.StarImage("S" + s, bg.transform, 44f);
                        star.color = s < stars ? UIFactory.Gold : UIFactory.StarOff;
                        TR(RT(star), 24f + (2 - s) * 50f, 34f, 44f, 44f);
                    }
                }
                y += rowH;
            }

            Text closeLabel;
            Image closeImage;
            Button close = MakeButton(selectPanel, "CLOSE", 36, UIFactory.AccentDim, out closeLabel, out closeImage);
            RectTransform cr = RT(closeImage);
            cr.anchorMin = new Vector2(0.5f, 0f);
            cr.anchorMax = new Vector2(0.5f, 0f);
            cr.pivot = new Vector2(0.5f, 0f);
            cr.anchoredPosition = new Vector2(0f, 40f);
            cr.sizeDelta = new Vector2(360f, 116f);
            close.onClick.AddListener(() => ShowSelect(false));
        }

        public void ShowSelect(bool show)
        {
            if (show)
            {
                FillSelect();
            }
            select.SetActive(show);
        }

        // ================================================================== events

        private void OnStageLoaded()
        {
            MissionManager m = MissionManager.Instance;
            StageDefinition st = m.Stage;
            titleText.text = st.code + "   " + st.title;
            subtitleText.text = (st.isSandbox ? "LAB" : "CH." + st.chapter) + "  ·  " + st.concept;
            int best = st.isSandbox ? 0 : Progress.GetStars(st.id);
            for (int i = 0; i < 3; i++)
            {
                bestStars[i].color = i < best ? UIFactory.Gold : UIFactory.StarOff;
                bool has = i < st.objectives.Count;
                chipImages[i].gameObject.SetActive(has);
                if (has)
                {
                    chipTexts[i].text = st.objectives[i].Label;
                    chipImages[i].color = new Color(0.1f, 0.3f, 0.4f, 0.45f);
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
                chipImages[i].color = met ? new Color(0.2f, 0.8f, 0.45f, 0.55f) : new Color(0.1f, 0.3f, 0.4f, 0.45f);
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
            resultTitle.text = "DOCKED";
            resultRecord.text = m.LastNewRecord ? "NEW RECORD" : "";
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
                    resultObjectiveMarks[i].color = met ? UIFactory.Green : UIFactory.StarOff;
                }
            }
            resultStats.text = "TIME " + f.FlightTime.ToString("0.0") + "s   ·   DOCK SPEED " + f.arrivalSpeed.ToString("0.00") + "   ·   TRY " + m.Attempts;
            nextText.text = m.HasNextStage ? "NEXT" : (m.StageIndex < 0 ? "MISSIONS" : "SANDBOX");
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
            if (m.Attempts != shownAttempts)
            {
                shownAttempts = m.Attempts;
                attemptsText.text = "TRY " + m.Attempts;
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
                angleText.text = "ANGLE " + p.angleDeg.ToString("0.0") + "°";
            }
            if (!Mathf.Approximately(m.Power, shownPower))
            {
                shownPower = m.Power;
                powerText.text = "POWER " + Mathf.RoundToInt(m.Power * 100f) + "%";
            }
            if (windowSlider != null && p.launchTime != shownWindow)
            {
                shownWindow = p.launchTime;
                windowSlider.SetValueWithoutNotify((float)p.launchTime);
                windowText.text = "WINDOW  T+" + p.launchTime.ToString("0.00") + "s";
            }
            if (strengthSlider != null && !Mathf.Approximately(m.AnchorStrength, shownStrength))
            {
                shownStrength = m.AnchorStrength;
                strengthSlider.SetValueWithoutNotify(m.AnchorStrength);
                strengthText.text = "MASS  " + m.AnchorStrength.ToString("0.0");
            }
            if (shownVersion != m.PlanVersion)
            {
                shownVersion = m.PlanVersion;
                for (int i = 0; i < toolButtons.Count; i++)
                {
                    bool active = toolModes[i] == m.Mode;
                    Color accent = toolModes[i] == ToolMode.Push ? UIFactory.Violet :
                        toolModes[i] == ToolMode.Burn ? UIFactory.Warn : UIFactory.Accent;
                    toolImages[i].color = active ? new Color(accent.r, accent.g, accent.b, 0.85f) : UIFactory.AccentDim;
                    toolTexts[i].color = active ? new Color(0.02f, 0.06f, 0.1f, 1f) : UIFactory.TextMain;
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
                string text = "T " + (tenths / 10f).ToString("0.0") + "s    V " + f.velocity.magnitude.ToString("0.00");
                if (m.Stage.beacons.Count > 0)
                {
                    text += "    BEACON " + beacons + "/" + m.Stage.beacons.Count;
                }
                flightText.text = text;
            }
            speedButtonText.text = m.FastForward ? "x2.5" : "x1";
        }

        private void RefreshHint(MissionManager m)
        {
            string text;
            Color color = UIFactory.TextDim;
            if (failHint != null && (m.State == MissionState.Result || Time.unscaledTime < failHintUntil))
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
                hintText.text = text;
                hintText.color = color;
            }
        }

        private static string AimHint(MissionManager m)
        {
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
                        return "이대로면 너무 빨라 도킹에 실패합니다 (" + preview.PlanEnd.arrivalSpeed.ToString("0.00") + ")";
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
