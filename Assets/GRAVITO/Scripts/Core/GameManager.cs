using System;
using UnityEngine;

namespace Gravito
{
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

        public GameState State { get; private set; }
        public float ElapsedTime { get; private set; }

        public event Action StateChanged;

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
            StageManager stage = StageManager.Instance;
            if (stage != null)
            {
                stage.Finished += HandleStageFinished;
            }
            SetState(stage != null && !stage.Definition.startRunning ? GameState.Ready : GameState.Running);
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

        private void HandleStageFinished(StageResult result)
        {
            SetState(result == StageResult.Cleared ? GameState.Cleared : GameState.Failed);
        }
    }
}
