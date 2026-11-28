using Gravito.Sim;
using UnityEngine;

namespace Gravito
{
    /// <summary>
    /// Visual state for this frame: the interpolated world time, body positions and probe position.
    /// Every visual reads from here (never from the physics tick directly), so bodies and probe move
    /// smoothly and consistently between 50 Hz physics ticks.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class SpaceView : MonoBehaviour
    {
        public static SpaceView Instance { get; private set; }

        private Vector2[] bodyPositions = new Vector2[0];

        public double VisualTime { get; private set; }
        public int BodyCount { get; private set; }
        public Vector2 StationPosition { get; private set; }
        public Vector2 ProbePosition { get; private set; }
        public Vector2 ProbeVelocity { get; private set; }

        /// <summary>The probe is drawn (sitting on the pad while aiming, flying, or at its final position).</summary>
        public bool ProbeVisible { get; private set; }

        public bool ProbeFlying { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private void OnEnable()
        {
            Instance = this;
        }

        private void OnDisable()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public Vector2 BodyPosition(int i)
        {
            return i >= 0 && i < BodyCount ? bodyPositions[i] : Vector2.zero;
        }

        private void LateUpdate()
        {
            Refresh();
        }

        /// <summary>Recomputes the visual state (called automatically each frame before other visuals).</summary>
        public void Refresh()
        {
            MissionManager m = MissionManager.Instance;
            if (m == null || m.World == null)
            {
                BodyCount = 0;
                return;
            }

            SimWorld w = m.World;
            if (m.State == MissionState.Flying)
            {
                FlightState prev = m.PreviousTick;
                FlightState cur = m.Flight;
                float alpha = Time.fixedDeltaTime > 0f ? Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime) : 1f;
                VisualTime = prev.time + (cur.time - prev.time) * alpha;
                bool jumped = prev.wormholeJumps != cur.wormholeJumps;
                ProbePosition = jumped ? cur.position : Vector2.Lerp(prev.position, cur.position, alpha);
                ProbeVelocity = cur.velocity;
                ProbeVisible = true;
                ProbeFlying = true;
            }
            else if (m.State == MissionState.Result && m.HasResult)
            {
                FlightState r = m.LastResult;
                VisualTime = r.time;
                ProbePosition = r.position;
                ProbeVelocity = r.velocity;
                ProbeVisible = r.status == FlightStatus.Lost || r.status == FlightStatus.Timeout;
                ProbeFlying = false;
            }
            else
            {
                VisualTime = m.Plan.launchTime;
                ProbePosition = m.Stage.launch.position;
                ProbeVelocity = Vector2.zero;
                ProbeVisible = true;
                ProbeFlying = false;
            }

            w.Evaluate(VisualTime);
            if (bodyPositions.Length < w.BodyCount)
            {
                bodyPositions = new Vector2[w.BodyCount + 8];
            }
            BodyCount = w.BodyCount;
            for (int i = 0; i < BodyCount; i++)
            {
                bodyPositions[i] = w.BodyPosition(i);
            }
            StationPosition = w.StationPosition;
        }
    }
}
