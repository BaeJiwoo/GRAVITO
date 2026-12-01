using System;
using System.Collections.Generic;
using Gravito.Sim;
using UnityEngine;

namespace Gravito
{
    public enum MissionState
    {
        /// <summary>Lesson card is shown.</summary>
        Briefing,

        /// <summary>Player sets aim, window, anchors, burn node.</summary>
        Aiming,

        Flying,

        /// <summary>Flight ended (docked overlay, or a short failure pause before aiming again).</summary>
        Result
    }

    public enum ToolMode
    {
        Aim,
        Anchor,
        Burn,

        /// <summary>Sandbox only: place a repelling mass.</summary>
        Push
    }

    /// <summary>
    /// Mission state machine and the only owner of the simulation. The real flight runs
    /// <see cref="FlightSim.Step"/> four times per 50 Hz FixedUpdate — the same calls the preview makes,
    /// so the preview is exact. Gameplay never reads visual state.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public partial class MissionManager : MonoBehaviour
    {
        public static MissionManager Instance { get; private set; }

        [Tooltip("Stage id to start with (\"sandbox\" for the lab). Empty = last played campaign stage.")]
        [SerializeField] private string startStageId = "";

        [SerializeField] private bool showBriefing = true;

        [Tooltip("Seconds a failed flight stays on screen before aiming resumes (any input skips).")]
        [SerializeField] private float failurePause = 1.6f;

        [Tooltip("Record a ghost-path point every N simulation steps.")]
        [SerializeField] private int ghostSampleEvery = 6;

        private FlightPlan plan;
        private FlightState flight;
        private FlightState prevTick;
        private float failureTimer;
        private bool fastForward;

        public StageDefinition Stage { get; private set; }

        /// <summary>Campaign index, or -1 for the sandbox.</summary>
        public int StageIndex { get; private set; }

        public SimWorld World { get; private set; }
        public MissionState State { get; private set; }
        public ToolMode Mode { get; private set; }
        public bool Paused { get; private set; }

        public FlightPlan Plan { get { return plan; } }
        public float Power { get; private set; }
        public FlightState Flight { get { return flight; } }
        public FlightState PreviousTick { get { return prevTick; } }

        public int Attempts { get; private set; }
        public bool HasResult { get; private set; }
        public FlightState LastResult { get; private set; }
        public int LastStars { get; private set; }
        public bool LastNewRecord { get; private set; }
        public bool[] LastObjectives { get; private set; }

        public bool LastDocked
        {
            get { return HasResult && LastResult.status == FlightStatus.Docked; }
        }

        /// <summary>Player-placed masses (anchors / sandbox pulls and pushes). Appended after the stage bodies.</summary>
        public readonly List<BodyDef> Anchors = new List<BodyDef>();

        public int SelectedAnchor { get; private set; }

        /// <summary>Path of the last (or current) real flight, for the ghost line.</summary>
        public readonly List<PathSample> FlightPath = new List<PathSample>(4096);

        /// <summary>Increments whenever anything that changes the predicted path changes.</summary>
        public int PlanVersion { get; private set; }

        /// <summary>Sandbox strength for new / selected masses.</summary>
        public float AnchorStrength { get; private set; }

        public bool FastForward
        {
            get { return fastForward; }
            set
            {
                fastForward = value;
                ApplyTimeScale();
            }
        }

        public event Action StageLoaded;
        public event Action StateChanged;
        public event Action PlanChanged;
        public event Action<FlightState> FlightEnded;
        public event Action<int> BeaconCollected;
        public event Action<Vector2, Vector2> WormholeJumped;
        public event Action<Vector2> BurnFired;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private void Awake()
        {
            Instance = this;
            Time.fixedDeltaTime = FlightSim.TickSeconds;
            Application.targetFrameRate = 60;
            Application.runInBackground = true;
            SelectedAnchor = -1;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
                Time.timeScale = 1f;
            }
        }

        private void Start()
        {
            if (startStageId == StageLibrary.SandboxId)
            {
                LoadSandbox();
            }
            else
            {
                int index = string.IsNullOrEmpty(startStageId) ? Progress.LastStageIndex : StageLibrary.IndexOf(startStageId);
                LoadStage(Progress.IsUnlocked(index) ? index : 0);
            }
        }

        /// <summary>Stage the scene starts with (also used by edit-mode tools such as CameraRig).</summary>
        public StageDefinition EditorPreviewStage
        {
            get
            {
                if (startStageId == StageLibrary.SandboxId)
                {
                    return StageLibrary.Sandbox();
                }
                StageDefinition d = string.IsNullOrEmpty(startStageId) ? null : StageLibrary.Get(startStageId);
                return d ?? StageLibrary.Get(0);
            }
        }

        // ------------------------------------------------------------------ loading

        public void LoadStage(int index)
        {
            if (!Progress.IsUnlocked(index)) return;
            Progress.LastStageIndex = index;
            Load(StageLibrary.Get(index), index);
        }

#if UNITY_EDITOR
        internal void LoadEditorStage(int index)
        {
            if (index >= 0 && index < StageLibrary.Count) Load(StageLibrary.Get(index), index);
        }
#endif

        public void RestartStage()
        {
            if (Stage != null) Load(Stage, StageIndex);
        }

        public void LoadSandbox()
        {
            Load(StageLibrary.Sandbox(), -1);
        }

        public bool HasNextStage
        {
            get { return StageIndex >= 0 && Progress.IsUnlocked(StageIndex + 1); }
        }

        public void LoadNext()
        {
            if (HasNextStage)
            {
                LoadStage(StageIndex + 1);
            }
            else
            {
                LoadSandbox();
            }
        }

        private void Load(StageDefinition stage, int index)
        {
            Paused = false;
            Stage = stage;
            StageIndex = index;
            Anchors.Clear();
            SelectedAnchor = -1;
            AnchorStrength = stage.anchorMu;
            FlightPath.Clear();
            Attempts = 0;
            ResetHints();
            HasResult = false;
            LastStars = 0;
            LastObjectives = new bool[stage.objectives.Count];
            fastForward = false;
            RebuildWorld();
            LoadPersonalReplays();

            plan = new FlightPlan
            {
                launchTime = 0.0,
                angleDeg = stage.launch.defaultAngleDeg,
                speed = stage.launch.SpeedFor(stage.launch.defaultPower),
                burnTime = -1f,
                burnDeltaV = stage.burnDeltaV
            };
            Power = stage.launch.defaultPower;
            Mode = ToolMode.Aim;
            SetState(showBriefing ? MissionState.Briefing : MissionState.Aiming);
            Raise(StageLoaded);
            PlanDirty();
        }

        private void RebuildWorld()
        {
            World = Stage.BuildWorld(Anchors);
        }

        // ------------------------------------------------------------------ state

        private void SetState(MissionState next)
        {
            State = next;
            ApplyTimeScale();
            Raise(StateChanged);
        }

        private void ApplyTimeScale()
        {
            Time.timeScale = Paused ? 0f : (State == MissionState.Flying && fastForward ? 2.5f : 1f);
        }

        public void SetPaused(bool paused)
        {
            Paused = paused;
            ApplyTimeScale();
        }

        public void BeginAiming()
        {
            if (State == MissionState.Briefing)
            {
                SetState(MissionState.Aiming);
            }
        }

        public void ShowBriefing()
        {
            if (State == MissionState.Aiming || State == MissionState.Result)
            {
                SetState(MissionState.Briefing);
            }
        }

        /// <summary>Back to aiming with the same plan.</summary>
        public void Retry()
        {
            if (State == MissionState.Result || State == MissionState.Briefing)
            {
                SetState(MissionState.Aiming);
            }
        }

        public void SetMode(ToolMode mode)
        {
            if (!IsModeAvailable(mode))
            {
                return;
            }
            Mode = mode;
            PlanDirty();
        }

        public bool IsModeAvailable(ToolMode mode)
        {
            if (Stage == null)
            {
                return false;
            }
            switch (mode)
            {
                case ToolMode.Aim: return true;
                case ToolMode.Anchor: return Stage.anchors > 0;
                case ToolMode.Burn: return Stage.burns > 0;
                case ToolMode.Push: return Stage.isSandbox;
                default: return false;
            }
        }

        // ------------------------------------------------------------------ aim

        public bool CanEditPlan
        {
            get { return !Paused && (State == MissionState.Aiming || (State == MissionState.Result && !LastDocked)); }
        }

        /// <summary>Editing the plan while a failure is shown jumps straight back to aiming.</summary>
        private bool BeginEdit()
        {
            if (Paused) return false;
            if (State == MissionState.Result && !LastDocked)
            {
                SetState(MissionState.Aiming);
            }
            return State == MissionState.Aiming;
        }

        public void SetAim(float angleDeg, float power)
        {
            if (!BeginEdit())
            {
                return;
            }
            angleDeg %= 360f;
            if (angleDeg < 0f)
            {
                angleDeg += 360f;
            }
            Power = Mathf.Clamp01(power);
            plan.angleDeg = angleDeg;
            plan.speed = Stage.launch.SpeedFor(Power);
            PlanDirty();
        }

        /// <summary>Aims from the pad toward a plane point; distance sets the power.</summary>
        public void AimAt(Vector2 point)
        {
            Vector2 d = point - Stage.launch.position;
            if (d.sqrMagnitude < 0.04f)
            {
                return;
            }
            float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            SetAim(angle, d.magnitude / Mathf.Max(0.1f, Stage.launch.aimRadius));
        }

        public void NudgeAngle(float degrees)
        {
            SetAim(plan.angleDeg + degrees, Power);
        }

        public void NudgePower(float delta)
        {
            SetAim(plan.angleDeg, Power + delta);
        }

        public void SetLaunchTime(float t)
        {
            if (!Stage.timingWindow || !BeginEdit())
            {
                return;
            }
            plan.launchTime = Mathf.Clamp(t, 0f, Stage.windowMax);
            PlanDirty();
        }

        // ------------------------------------------------------------------ burn

        public void SetBurnTime(float flightTime)
        {
            if (Stage.burns <= 0 || !BeginEdit())
            {
                return;
            }
            plan.burnTime = Mathf.Clamp(flightTime, 0f, Stage.previewSeconds);
            plan.burnDeltaV = Stage.burnDeltaV;
            PlanDirty();
        }

        public void ClearBurn()
        {
            if (!BeginEdit())
            {
                return;
            }
            plan.burnTime = -1f;
            PlanDirty();
        }

        // ------------------------------------------------------------------ anchors

        public int AnchorsRemaining
        {
            get { return Mathf.Max(0, Stage.anchors - Anchors.Count); }
        }

        public int PlaceAnchor(Vector2 position, bool push)
        {
            if (AnchorsRemaining <= 0 || !BeginEdit())
            {
                return -1;
            }
            BodyDef a = Stage.MakeAnchor(ClampToView(position));
            if (Stage.isSandbox)
            {
                a.mu = push ? -AnchorStrength : AnchorStrength;
                a.kind = push ? BodyKind.WhiteHole : BodyKind.Anchor;
            }
            Anchors.Add(a);
            RebuildWorld();
            SelectedAnchor = Anchors.Count - 1;
            PlanDirty();
            return SelectedAnchor;
        }

        public void MoveAnchor(int index, Vector2 position)
        {
            if (index < 0 || index >= Anchors.Count || !BeginEdit())
            {
                return;
            }
            Anchors[index].motion.position = ClampToView(position);
            World.Invalidate();
            PlanDirty();
        }

        public void SelectAnchor(int index)
        {
            SelectedAnchor = index >= 0 && index < Anchors.Count ? index : -1;
            if (SelectedAnchor >= 0 && Stage.isSandbox)
            {
                AnchorStrength = Mathf.Abs(Anchors[SelectedAnchor].mu);
            }
            PlanDirty();
        }

        public void RemoveAnchor(int index)
        {
            if (index < 0 || index >= Anchors.Count || !BeginEdit())
            {
                return;
            }
            Anchors.RemoveAt(index);
            SelectedAnchor = -1;
            RebuildWorld();
            PlanDirty();
        }

        /// <summary>Sandbox: strength of new masses and of the selected one.</summary>
        public void SetAnchorStrength(float mu)
        {
            AnchorStrength = Mathf.Clamp(mu, 1f, 30f);
            if (Stage.isSandbox && SelectedAnchor >= 0 && SelectedAnchor < Anchors.Count && BeginEdit())
            {
                BodyDef a = Anchors[SelectedAnchor];
                a.mu = a.mu < 0f ? -AnchorStrength : AnchorStrength;
                World.Invalidate();
            }
            PlanDirty();
        }

        /// <summary>Removes the selected anchor, otherwise the burn node.</summary>
        public void RemoveSelected()
        {
            if (SelectedAnchor >= 0)
            {
                RemoveAnchor(SelectedAnchor);
            }
            else if (plan.burnTime >= 0f)
            {
                ClearBurn();
            }
        }

        public bool CanRemove
        {
            get { return SelectedAnchor >= 0 || plan.burnTime >= 0f; }
        }

        /// <summary>Default aim, no anchors, no burn, window 0.</summary>
        public void ResetPlan()
        {
            if (!BeginEdit())
            {
                return;
            }
            if (HintTier >= 3)
            {
                ResetHints();
                FlightPath.Clear();
            }
            Anchors.Clear();
            SelectedAnchor = -1;
            RebuildWorld();
            plan.launchTime = 0.0;
            plan.burnTime = -1f;
            plan.angleDeg = Stage.launch.defaultAngleDeg;
            Power = Stage.launch.defaultPower;
            plan.speed = Stage.launch.SpeedFor(Power);
            PlanDirty();
        }

        private Vector2 ClampToView(Vector2 p)
        {
            return new Vector2(Mathf.Clamp(p.x, Stage.viewMin.x, Stage.viewMax.x), Mathf.Clamp(p.y, Stage.viewMin.y, Stage.viewMax.y));
        }

        private void PlanDirty()
        {
            PlanVersion++;
            Raise(PlanChanged);
        }

        // ------------------------------------------------------------------ flight

        public void Launch()
        {
            if (!BeginEdit())
            {
                return;
            }
            Attempts++;
            FlightPath.Clear();
            flight = FlightSim.Launch(World, Stage.launch.position, plan);
            prevTick = flight;
            FlightPath.Add(FlightSim.Sample(flight));
            SetState(MissionState.Flying);
            if (flight.Done)
            {
                Finish();
            }
        }

        public void Abort()
        {
            if (State != MissionState.Flying)
            {
                return;
            }
            HasResult = false;
            SetState(MissionState.Aiming);
        }

        private void FixedUpdate()
        {
            if (Paused || State != MissionState.Flying)
            {
                return;
            }
            prevTick = flight;
            for (int i = 0; i < FlightSim.StepsPerTick && !flight.Done; i++)
            {
                FlightState before = flight;
                FlightSim.Step(World, ref flight, plan);

                uint gained = flight.beacons & ~before.beacons;
                for (int b = 0; gained != 0; b++, gained >>= 1)
                {
                    if ((gained & 1u) != 0 && BeaconCollected != null)
                    {
                        BeaconCollected(b);
                    }
                }
                if (flight.burned && !before.burned && BurnFired != null)
                {
                    BurnFired(before.position);
                }
                if (flight.wormholeJumps != before.wormholeJumps)
                {
                    FlightPath.Add(FlightSim.Sample(before));
                    FlightPath.Add(FlightSim.Sample(flight));
                    if (WormholeJumped != null)
                    {
                        WormholeJumped(before.position, flight.position);
                    }
                }
                else if (flight.step % ghostSampleEvery == 0 || flight.Done)
                {
                    FlightPath.Add(FlightSim.Sample(flight));
                }
            }
            if (flight.Done)
            {
                Finish();
            }
        }

        private void Finish()
        {
            HasResult = true;
            LastResult = flight;
            LastNewRecord = false;
            if (flight.status == FlightStatus.Docked)
            {
                LastStars = MissionRules.CountStars(Stage, flight, Attempts, Anchors.Count, LastObjectives);
                LastStars = HintGuide.AwardStars(LastStars, HintTier);
                if (!Stage.isSandbox)
                {
                    LastNewRecord = Progress.RecordDock(Stage.id, LastStars, RecordPersonalReplay());
                }
            }
            else
            {
                LastStars = 0;
                for (int i = 0; i < LastObjectives.Length; i++)
                {
                    LastObjectives[i] = false;
                }
                HintFailures++;
                failureTimer = failurePause;
            }
            SetState(MissionState.Result);
            if (FlightEnded != null)
            {
                FlightEnded(flight);
            }
        }

        private void Update()
        {
            if (!Paused && State == MissionState.Result && !LastDocked)
            {
                failureTimer -= Time.unscaledDeltaTime;
                if (failureTimer <= 0f)
                {
                    SetState(MissionState.Aiming);
                }
            }
        }

        /// <summary>World time shown right now (launch time while aiming, flight time while flying).</summary>
        public double CurrentWorldTime
        {
            get
            {
                switch (State)
                {
                    case MissionState.Flying: return flight.time;
                    case MissionState.Result: return HasResult ? LastResult.time : plan.launchTime;
                    default: return plan.launchTime;
                }
            }
        }

        private static void Raise(Action a)
        {
            if (a != null)
            {
                a();
            }
        }
    }
}
