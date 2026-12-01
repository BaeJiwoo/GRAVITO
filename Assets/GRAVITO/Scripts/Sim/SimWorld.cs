using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gravito.Sim
{
    /// <summary>
    /// Snapshot of a level for simulation: bodies (with orbits), beacons, wormholes, station, bounds.
    /// Evaluate(t) computes every moving thing at world time t; queries then use those positions.
    /// No allocations after construction.
    /// </summary>
    public sealed class SimWorld
    {
        public const int MaxBeacons = 32;

        public readonly BodyDef[] bodies;
        public readonly BeaconDef[] beacons;
        public readonly WormholeDef[] wormholes;
        public readonly StationDef station;
        public readonly Vector2 boundsMin;
        public readonly Vector2 boundsMax;

        /// <summary>Extra room outside the view before the probe counts as lost.</summary>
        public float boundsMargin = 2.5f;

        /// <summary>Maximum impulses and the sum of their absolute velocity changes.</summary>
        public int maxBurns = 1;
        public float deltaVBudget = float.MaxValue;

        /// <summary>Softening (world units) so the force stays finite at the center.</summary>
        public float softening = 0.05f;

        public float probeRadius = 0.15f;
        public float maxFlightTime = 30f;

        private readonly Vector2[] bodyPos;
        private readonly Vector2[] bodyVel;
        private Vector2 stationPos;
        private Vector2 stationVel;
        private double evaluatedTime = double.NaN;

        public SimWorld(IList<BodyDef> bodyList, IList<BeaconDef> beaconList, IList<WormholeDef> wormholeList,
            StationDef station, Vector2 boundsMin, Vector2 boundsMax)
        {
            bodies = new BodyDef[bodyList != null ? bodyList.Count : 0];
            for (int i = 0; i < bodies.Length; i++)
            {
                bodies[i] = bodyList[i];
                if (bodies[i].motion.IsOrbit && bodies[i].motion.aroundBody && bodies[i].motion.body >= i)
                {
                    throw new ArgumentException("Body " + i + " orbits body " + bodies[i].motion.body +
                                                ": a body may only orbit an earlier body.");
                }
            }
            int nb = beaconList != null ? Math.Min(beaconList.Count, MaxBeacons) : 0;
            beacons = new BeaconDef[nb];
            for (int i = 0; i < nb; i++)
            {
                beacons[i] = beaconList[i];
            }
            wormholes = new WormholeDef[wormholeList != null ? wormholeList.Count : 0];
            for (int i = 0; i < wormholes.Length; i++)
            {
                wormholes[i] = wormholeList[i];
            }
            this.station = station;
            this.boundsMin = boundsMin;
            this.boundsMax = boundsMax;
            bodyPos = new Vector2[bodies.Length];
            bodyVel = new Vector2[bodies.Length];
        }

        public int BodyCount
        {
            get { return bodies.Length; }
        }

        public uint AllBeaconsMask
        {
            get { return beacons.Length >= 32 ? 0xFFFFFFFFu : (1u << beacons.Length) - 1u; }
        }

        /// <summary>Forces re-evaluation (call after editing body definitions, e.g. moving an anchor).</summary>
        public void Invalidate()
        {
            evaluatedTime = double.NaN;
        }

        /// <summary>Computes positions and velocities of all bodies and the station at world time t.</summary>
        public void Evaluate(double t)
        {
            if (t == evaluatedTime)
            {
                return;
            }
            evaluatedTime = t;
            for (int i = 0; i < bodies.Length; i++)
            {
                MotionState(bodies[i].motion, t, out bodyPos[i], out bodyVel[i]);
            }
            if (station != null)
            {
                MotionState(station.motion, t, out stationPos, out stationVel);
            }
        }

        private void MotionState(BodyMotion m, double t, out Vector2 pos, out Vector2 vel)
        {
            if (!m.IsOrbit)
            {
                pos = m.position;
                vel = new Vector2(0f, 0f);
                return;
            }
            Vector2 c;
            Vector2 cv;
            if (m.aroundBody && m.body >= 0 && m.body < bodies.Length)
            {
                // Bodies are evaluated in order, so the parent is already up to date.
                c = bodyPos[m.body];
                cv = bodyVel[m.body];
            }
            else
            {
                c = m.position;
                cv = new Vector2(0f, 0f);
            }
            double omega = 2.0 * Math.PI / m.period;
            double theta = m.phaseDeg * (Math.PI / 180.0) + omega * t;
            float cos = (float)Math.Cos(theta);
            float sin = (float)Math.Sin(theta);
            pos = new Vector2(c.x + m.orbitRadius * cos, c.y + m.orbitRadius * sin);
            float w = (float)omega * m.orbitRadius;
            vel = new Vector2(cv.x - w * sin, cv.y + w * cos);
        }

        public Vector2 BodyPosition(int i)
        {
            return bodyPos[i];
        }

        public Vector2 BodyVelocity(int i)
        {
            return bodyVel[i];
        }

        public Vector2 StationPosition
        {
            get { return stationPos; }
        }

        public Vector2 StationVelocity
        {
            get { return stationVel; }
        }

        /// <summary>Gravitational acceleration at p from all bodies (at the last evaluated time).</summary>
        public Vector2 Acceleration(Vector2 p)
        {
            float ax = 0f;
            float ay = 0f;
            float eps2 = softening * softening;
            for (int i = 0; i < bodies.Length; i++)
            {
                float mu = bodies[i].mu;
                if (mu == 0f)
                {
                    continue;
                }
                float dx = bodyPos[i].x - p.x;
                float dy = bodyPos[i].y - p.y;
                float r2 = dx * dx + dy * dy + eps2;
                float inv = mu / (r2 * (float)Math.Sqrt(r2));
                ax += dx * inv;
                ay += dy * inv;
            }
            return new Vector2(ax, ay);
        }

        /// <summary>Index of the body whose surface the probe touches, or -1.</summary>
        public int HitBody(Vector2 p)
        {
            for (int i = 0; i < bodies.Length; i++)
            {
                float r = bodies[i].radius;
                if (r <= 0f)
                {
                    continue;
                }
                float dx = bodyPos[i].x - p.x;
                float dy = bodyPos[i].y - p.y;
                float rr = r + probeRadius;
                if (dx * dx + dy * dy < rr * rr)
                {
                    return i;
                }
            }
            return -1;
        }

        public bool InsideBounds(Vector2 p)
        {
            return p.x > boundsMin.x - boundsMargin && p.x < boundsMax.x + boundsMargin &&
                   p.y > boundsMin.y - boundsMargin && p.y < boundsMax.y + boundsMargin;
        }
    }
}
