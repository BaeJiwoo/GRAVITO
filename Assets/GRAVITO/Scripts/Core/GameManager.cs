using System;
using UnityEngine;

namespace Gravito
{
    public enum InteractionMode
    {
        Drop,
        Gravity,
        Anti
    }

    public enum GameState
    {
        Ready,
        Running,
        Paused,
        Cleared,
        Failed
    }

    /// <summary>
    /// Game state machine (Ready / Running / Paused / Cleared / Failed) and the
    /// gameplay actions the input and UI layers call.
    /// </summary>
    [DefaultExecutionOrder(-70)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Tooltip("Parent for player-placed sources (optional).")]
        [SerializeField] private Transform sourceRoot;

        public Transform SourceRoot { get { return sourceRoot; } set { sourceRoot = value; } }

        public GameState State { get; private set; }
        public float ElapsedTime { get; private set; }
        public InteractionMode Mode { get; private set; }
        public GravitySource Selected { get; private set; }

        /// <summary>Where the next ball would drop (TrajectoryPredictor shows the path from here).</summary>
        public Vector2 AimPoint { get; set; }

        public event Action StateChanged;
        public event Action ModeChanged;
        public event Action SelectionChanged;

        /// <summary>Raised when a selected source's strength changes or sources are added/removed.</summary>
        public event Action SourcesChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private void Awake()
        {
            Instance = this;
            Application.targetFrameRate = 60;
        }

        private void Start()
        {
            StageManager stage = StageManager.Instance;
            if (stage != null)
            {
                stage.Finished += HandleStageFinished;
            }
            SetState(stage != null && !stage.Definition.startRunning ? GameState.Ready : GameState.Running);
            AimPoint = stage != null ? stage.DefaultDropPoint : new Vector2(0f, 7f);
            Mode = InteractionMode.Drop;
            GravitoFactory.SyncNaming();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
                Time.timeScale = 1f;
            }
            StageManager stage = StageManager.Instance;
            if (stage != null)
            {
                stage.Finished -= HandleStageFinished;
            }
        }

        private void Update()
        {
            if (State == GameState.Running)
            {
                ElapsedTime += Time.deltaTime;
            }
        }

        private void SetState(GameState next)
        {
            State = next;
            Time.timeScale = next == GameState.Running ? 1f : 0f;
            if (StateChanged != null)
            {
                StateChanged();
            }
        }

        public bool IsFinished
        {
            get { return State == GameState.Cleared || State == GameState.Failed; }
        }

        public void StartSimulation()
        {
            if (!IsFinished)
            {
                SetState(GameState.Running);
            }
        }

        public void Pause()
        {
            if (State == GameState.Running)
            {
                SetState(GameState.Paused);
            }
        }

        public void TogglePause()
        {
            if (State == GameState.Running)
            {
                Pause();
            }
            else
            {
                StartSimulation();
            }
        }

        /// <summary>Clears balls and score. Player-placed sources are kept.</summary>
        public void ResetStage()
        {
            if (BallSpawner.Instance != null)
            {
                BallSpawner.Instance.ClearAll();
            }
            if (StageManager.Instance != null)
            {
                StageManager.Instance.ResetProgress();
            }
            ElapsedTime = 0f;
            StageManager stage = StageManager.Instance;
            SetState(stage != null && !stage.Definition.startRunning ? GameState.Ready : GameState.Running);
        }

        /// <summary>Drops a ball at the given plane point (resolved by stage rules).</summary>
        public BallController DropBall(Vector2 planePoint)
        {
            if (IsFinished || BallSpawner.Instance == null)
            {
                return null;
            }
            StageManager stage = StageManager.Instance;
            if (stage != null && !stage.HasBallBudget)
            {
                return null;
            }

            Vector2 p = stage != null ? stage.ResolveDropPoint(planePoint) : planePoint;
            BallController ball = BallSpawner.Instance.Spawn(p);
            if (ball == null)
            {
                return null;
            }
            if (stage != null)
            {
                stage.NotifyBallDropped();
            }
            // Dropping while waiting starts the simulation.
            if (State == GameState.Ready)
            {
                SetState(GameState.Running);
            }
            return ball;
        }

        // ------------------------------------------------------------------ modes & sources

        public void SetMode(InteractionMode mode)
        {
            if (!IsModeAllowed(mode))
            {
                return;
            }
            Mode = mode;
            if (ModeChanged != null)
            {
                ModeChanged();
            }
        }

        public bool IsModeAllowed(InteractionMode mode)
        {
            StageManager stage = StageManager.Instance;
            if (stage == null)
            {
                return true;
            }
            switch (mode)
            {
                case InteractionMode.Gravity: return stage.Definition.allowGravity;
                case InteractionMode.Anti: return stage.Definition.allowAnti;
                default: return true;
            }
        }

        public void Select(GravitySource source)
        {
            if (Selected == source)
            {
                return;
            }
            Selected = source;
            if (SelectionChanged != null)
            {
                SelectionChanged();
            }
        }

        public int PlayerSourceCount
        {
            get
            {
                return GravityManager.Count(Polarity.Gravity, false) + GravityManager.Count(Polarity.AntiGravity, false);
            }
        }

        public int PlayerSourceLimit
        {
            get { return StageManager.Instance != null ? StageManager.Instance.Definition.maxPlayerSources : 0; }
        }

        public bool CanCreateSource(Polarity polarity)
        {
            if (IsFinished)
            {
                return false;
            }
            if (!IsModeAllowed(polarity == Polarity.Gravity ? InteractionMode.Gravity : InteractionMode.Anti))
            {
                return false;
            }
            int limit = PlayerSourceLimit;
            return limit <= 0 || PlayerSourceCount < limit;
        }

        public GravitySource CreateSource(Polarity polarity, Vector2 planePoint)
        {
            if (!CanCreateSource(polarity))
            {
                return null;
            }
            GravityManager gm = GravityManager.Instance;
            float strength = gm != null ? gm.DefaultStrength : 10f;
            float range = gm != null ? gm.DefaultRange : 5f;
            Vector2 p = StageManager.Instance != null ? StageManager.Instance.ClampToPlay(planePoint) : planePoint;
            GravitySource s = GravitoFactory.CreateSource(sourceRoot, polarity, p, strength, range, false);
            Select(s);
            RaiseSourcesChanged();
            return s;
        }

        public void MoveSource(GravitySource source, Vector2 planePoint)
        {
            if (source == null || source.Locked)
            {
                return;
            }
            source.Position = StageManager.Instance != null ? StageManager.Instance.ClampToPlay(planePoint) : planePoint;
        }

        public void RemoveSelected()
        {
            GravitySource s = Selected;
            if (s == null || s.Locked)
            {
                return;
            }
            Select(null);
            s.gameObject.SetActive(false); // unregisters immediately
            Destroy(s.gameObject);
            RaiseSourcesChanged();
        }

        /// <summary>Strength shown on the slider: the selection's, or the default for new sources.</summary>
        public float CurrentStrength
        {
            get
            {
                if (Selected != null)
                {
                    return Selected.Strength;
                }
                return GravityManager.Instance != null ? GravityManager.Instance.DefaultStrength : 10f;
            }
        }

        public bool CanEditStrength
        {
            get { return Selected == null || !Selected.Locked; }
        }

        public void SetStrength(float value)
        {
            GravityManager gm = GravityManager.Instance;
            if (gm != null)
            {
                value = Mathf.Clamp(value, gm.MinStrength, gm.MaxStrength);
            }
            if (Selected != null)
            {
                if (!Selected.Locked)
                {
                    Selected.Strength = value;
                }
            }
            else if (gm != null)
            {
                gm.DefaultStrength = value;
            }
            RaiseSourcesChanged();
        }

        private void RaiseSourcesChanged()
        {
            if (SourcesChanged != null)
            {
                SourcesChanged();
            }
        }

        private void HandleStageFinished(StageResult result)
        {
            SetState(result == StageResult.Cleared ? GameState.Cleared : GameState.Failed);
        }
    }
}
