using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gravito
{
    /// <summary>
    /// Creates and tracks balls. Knows nothing about visuals: the visual layer listens
    /// to <see cref="BallSpawned"/> and decorates the ball on its own.
    /// </summary>
    public class BallSpawner : MonoBehaviour
    {
        private static readonly List<BallController> active = new List<BallController>(32);

        public static BallSpawner Instance { get; private set; }

        /// <summary>Live balls (read only).</summary>
        public static List<BallController> Active { get { return active; } }

        /// <summary>Raised after a ball is created (visual layer subscribes).</summary>
        public static event Action<BallController> BallSpawned;

        /// <summary>Raised when a ball is removed, with the reason.</summary>
        public static event Action<BallController, BallRemoveReason> BallRemoved;

        [SerializeField] private float ballRadius = 0.22f;
        [SerializeField] private float ballMass = 1f;
        [SerializeField] private Vector2 initialVelocity = new Vector2(0f, -0.5f);
        [SerializeField] private float maxSpeed = 14f;
        [SerializeField] private float maxLifetime = 30f;
        [Tooltip("Hard cap on simultaneous balls (performance guard).")]
        [SerializeField] private int maxActiveBalls = 40;

        private int spawnSerial;

        public float BallRadius { get { return ballRadius; } }
        public Vector2 InitialVelocity { get { return initialVelocity; } }
        public float MaxSpeed { get { return maxSpeed; } }
        public int SpawnedCount { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            active.Clear();
            Instance = null;
            BallSpawned = null;
            BallRemoved = null;
        }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public bool CanSpawn()
        {
            return active.Count < maxActiveBalls;
        }

        public BallController Spawn(Vector2 position)
        {
            if (!CanSpawn())
            {
                return null;
            }

            spawnSerial++;
            GameObject go = new GameObject("Ball_" + spawnSerial);
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(position.x, position.y, 0f);

            go.AddComponent<Rigidbody2D>();
            go.AddComponent<CircleCollider2D>();
            BallController ball = go.AddComponent<BallController>();
            ball.Configure(ballRadius, ballMass, initialVelocity, maxSpeed, maxLifetime);
            ball.Removed += HandleRemoved;

            active.Add(ball);
            SpawnedCount++;

            if (BallSpawned != null)
            {
                BallSpawned(ball);
            }
            return ball;
        }

        private void HandleRemoved(BallController ball)
        {
            ball.Removed -= HandleRemoved;
            active.Remove(ball);
            if (BallRemoved != null)
            {
                BallRemoved(ball, ball.LastRemoveReason);
            }
        }

        /// <summary>Removes every live ball and resets the spawn counter.</summary>
        public void ClearAll()
        {
            for (int i = active.Count - 1; i >= 0; i--)
            {
                if (active[i] != null)
                {
                    active[i].Remove(BallRemoveReason.Cleared);
                }
            }
            active.Clear();
            SpawnedCount = 0;
        }
    }
}
