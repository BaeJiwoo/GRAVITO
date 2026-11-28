using System;
using UnityEngine;

namespace Gravito
{
    public enum StageResult
    {
        None,
        Cleared,
        Failed
    }

    /// <summary>
    /// Owns stage rules: play bounds, drop zone, score, ball budget, clear / fail.
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public class StageManager : MonoBehaviour
    {
        public static StageManager Instance { get; private set; }

        [SerializeField] private StageDefinition definition = new StageDefinition();

        [Tooltip("Extra margin around play bounds before a ball is destroyed.")]
        [SerializeField] private float killMargin = 3f;

        public StageDefinition Definition { get { return definition; } }
        public int Score { get; private set; }
        public int BallsUsed { get; private set; }
        public StageResult Result { get; private set; }

        public event Action Changed;
        public event Action<StageResult> Finished;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        public void SetDefinition(StageDefinition def)
        {
            definition = def;
        }

        private void Awake()
        {
            Instance = this;
        }

        private void OnEnable()
        {
            GoalController.BallScored += HandleScored;
            BallSpawner.BallRemoved += HandleBallRemoved;
        }

        private void OnDisable()
        {
            GoalController.BallScored -= HandleScored;
            BallSpawner.BallRemoved -= HandleBallRemoved;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public bool HasBallBudget
        {
            get { return definition.ballLimit <= 0 || BallsUsed < definition.ballLimit; }
        }

        public int BallsRemaining
        {
            get { return definition.ballLimit <= 0 ? -1 : Mathf.Max(0, definition.ballLimit - BallsUsed); }
        }

        public bool IsInsideKillBounds(Vector2 p)
        {
            Rect r = definition.playBounds;
            return p.x > r.xMin - killMargin && p.x < r.xMax + killMargin &&
                   p.y > r.yMin - killMargin && p.y < r.yMax + killMargin;
        }

        public Vector2 ClampToPlay(Vector2 p)
        {
            Rect r = definition.playBounds;
            return new Vector2(Mathf.Clamp(p.x, r.xMin, r.xMax), Mathf.Clamp(p.y, r.yMin, r.yMax));
        }

        /// <summary>Where a drop at <paramref name="p"/> actually spawns.</summary>
        public Vector2 ResolveDropPoint(Vector2 p)
        {
            if (!definition.restrictDropToZone)
            {
                return ClampToPlay(p);
            }
            Rect z = definition.dropZone;
            return new Vector2(Mathf.Clamp(p.x, z.xMin + 0.25f, z.xMax - 0.25f),
                Mathf.Clamp(p.y, z.yMin + 0.25f, z.yMax - 0.25f));
        }

        public Vector2 DefaultDropPoint
        {
            get { return definition.dropZone.center; }
        }

        /// <summary>Called by GameManager right after a ball was dropped by the player.</summary>
        public void NotifyBallDropped()
        {
            BallsUsed++;
            RaiseChanged();
        }

        public void ResetProgress()
        {
            Score = 0;
            BallsUsed = 0;
            Result = StageResult.None;
            RaiseChanged();
        }

        private void HandleScored(GoalController goal, BallController ball)
        {
            if (Result != StageResult.None)
            {
                return;
            }
            Score++;
            RaiseChanged();

            if (definition.goalsRequired > 0 && Score >= definition.goalsRequired)
            {
                Finish(StageResult.Cleared);
            }
        }

        private void HandleBallRemoved(BallController ball, BallRemoveReason reason)
        {
            if (Result != StageResult.None || reason == BallRemoveReason.Cleared)
            {
                return;
            }
            // Fail when the budget is spent, nothing is in flight, and the goal is not met.
            // Goal removals are handled after the score update (HandleScored runs first).
            if (definition.goalsRequired > 0 && definition.ballLimit > 0 && !HasBallBudget &&
                BallSpawner.Active.Count == 0 && Score < definition.goalsRequired)
            {
                Finish(StageResult.Failed);
            }
            RaiseChanged();
        }

        private void Finish(StageResult result)
        {
            Result = result;
            RaiseChanged();
            if (Finished != null)
            {
                Finished(result);
            }
        }

        private void RaiseChanged()
        {
            if (Changed != null)
            {
                Changed();
            }
        }

        private void OnDrawGizmos()
        {
            Rect r = definition.playBounds;
            Gizmos.color = new Color(1f, 1f, 1f, 0.3f);
            Gizmos.DrawWireCube(new Vector3(r.center.x, r.center.y, 0f), new Vector3(r.width, r.height, 0f));
            Rect z = definition.dropZone;
            Gizmos.color = new Color(0.3f, 1f, 1f, 0.4f);
            Gizmos.DrawWireCube(new Vector3(z.center.x, z.center.y, 0f), new Vector3(z.width, z.height, 0f));
        }
    }
}
