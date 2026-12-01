using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gravito.Sim
{
    /// <summary>
    /// Deterministic probe flight. The preview and the real flight call exactly these functions with
    /// the same fixed step, so the predicted path IS the flight (within the preview length).
    ///
    /// Integration: leapfrog (kick-drift-kick), h = 0.005 s, 4 steps per 50 Hz FixedUpdate.
    /// Symplectic, so orbits stay closed instead of slowly spiralling like Euler integration.
    /// </summary>
    public static class FlightSim
    {
        public const float StepSeconds = 0.005f;

        /// <summary>Steps per physics tick at Time.fixedDeltaTime = 0.02.</summary>
        public const int StepsPerTick = 4;

        public const float TickSeconds = StepSeconds * StepsPerTick;

        public static Vector2 Direction(float angleDeg)
        {
            double a = angleDeg * (Math.PI / 180.0);
            return new Vector2((float)Math.Cos(a), (float)Math.Sin(a));
        }

        public static FlightState Launch(SimWorld world, Vector2 padPosition, FlightPlan plan)
        {
            Vector2 dir = Direction(plan.angleDeg);
            FlightState s = new FlightState
            {
                position = padPosition,
                velocity = new Vector2(dir.x * plan.speed, dir.y * plan.speed),
                step = 0,
                time = plan.launchTime,
                status = FlightStatus.Flying,
                hitIndex = -1
            };
            world.Evaluate(s.time);
            s.acceleration = world.Acceleration(s.position);
            CheckEvents(world, ref s);
            return s;
        }

        /// <summary>Advances one fixed step (no-op once the flight has ended).</summary>
        public static void Step(SimWorld world, ref FlightState s, FlightPlan plan)
        {
            if (s.status != FlightStatus.Flying)
            {
                return;
            }
            const float h = StepSeconds;

            if (s.burnCount < world.maxBurns && s.deltaVUsed < world.deltaVBudget)
                ApplyDueBurns(world, ref s, plan);

            // Kick (half) - drift - kick (half), with the acceleration at the end cached for the next step.
            float vx = s.velocity.x + s.acceleration.x * (0.5f * h);
            float vy = s.velocity.y + s.acceleration.y * (0.5f * h);
            s.position = new Vector2(s.position.x + vx * h, s.position.y + vy * h);
            s.step++;
            s.time = plan.launchTime + s.step * (double)h;
            world.Evaluate(s.time);
            s.acceleration = world.Acceleration(s.position);
            s.velocity = new Vector2(vx + s.acceleration.x * (0.5f * h), vy + s.acceleration.y * (0.5f * h));
            if (s.wormholeCooldown > 0f)
            {
                s.wormholeCooldown -= h;
            }

            CheckEvents(world, ref s);
        }

        private static void ApplyDueBurns(SimWorld world, ref FlightState s, FlightPlan plan)
        {
            if (plan.burnSequence == null)
            {
                if (!s.burned && plan.HasBurn && s.FlightTime >= plan.burnTime)
                    ApplyBurn(ref s, plan.burnDeltaV, world.deltaVBudget);
                return;
            }

            int count = Math.Min(world.maxBurns, plan.burnSequence.Count);
            while (s.burnCount < count && s.deltaVUsed < world.deltaVBudget)
            {
                BurnNode node = plan.burnSequence[s.burnCount];
                if (node.flightTime > s.FlightTime) break;
                ApplyBurn(ref s, node.deltaV, world.deltaVBudget);
            }
        }

        private static void ApplyBurn(ref FlightState s, float deltaV, float budget)
        {
            s.burned = true;
            s.burnCount++;
            float vx = s.velocity.x;
            float vy = s.velocity.y;
            float speed = (float)Math.Sqrt(vx * vx + vy * vy);
            if (speed < 1e-5f)
            {
                return;
            }
            float remaining = budget - s.deltaVUsed;
            // Charge only delivered delta-v. Braking stops at zero speed, boosting stops at the budget.
            deltaV = Math.Max(-Math.Min(speed, remaining), Math.Min(deltaV, remaining));
            s.deltaVUsed = Math.Min(budget, s.deltaVUsed + Math.Abs(deltaV));
            float k = (speed + deltaV) / speed;
            s.velocity = new Vector2(vx * k, vy * k);
        }

        private static void CheckEvents(SimWorld w, ref FlightState s)
        {
            CheckFlightStatus(w, ref s);
            // Sample the committed position, including the exit (never the gap) of a wormhole jump.
            if (w.station != null)
            {
                float distanceSquared = (s.position - w.StationPosition).sqrMagnitude;
                if (!s.hasClosestApproach || distanceSquared < s.closestStationDistanceSquared)
                {
                    s.hasClosestApproach = true;
                    s.closestStationDistanceSquared = distanceSquared;
                    s.closestFlightTime = s.FlightTime;
                    s.closestProbePosition = s.position;
                }
            }
            if (s.status == FlightStatus.Crashed)
            {
                s.hitBodyName = w.bodies[s.hitIndex].name;
            }
            else if (s.status == FlightStatus.Docked || s.status == FlightStatus.TooFast)
            {
                s.dockSpeedLimit = w.station.maxDockSpeed;
            }
            else if (s.status == FlightStatus.Lost)
            {
                if (s.position.x <= w.boundsMin.x - w.boundsMargin) s.exitSide |= ExitSide.West;
                if (s.position.x >= w.boundsMax.x + w.boundsMargin) s.exitSide |= ExitSide.East;
                if (s.position.y <= w.boundsMin.y - w.boundsMargin) s.exitSide |= ExitSide.South;
                if (s.position.y >= w.boundsMax.y + w.boundsMargin) s.exitSide |= ExitSide.North;
            }
        }

        private static void CheckFlightStatus(SimWorld w, ref FlightState s)
        {
            Vector2 p = s.position;

            int hit = w.HitBody(p);
            if (hit >= 0)
            {
                s.status = FlightStatus.Crashed;
                s.hitIndex = hit;
                return;
            }

            if (s.wormholeCooldown <= 0f)
            {
                for (int i = 0; i < w.wormholes.Length; i++)
                {
                    WormholeDef wh = w.wormholes[i];
                    Vector2 from;
                    Vector2 to;
                    if (Inside(p, wh.a, wh.radius))
                    {
                        from = wh.a;
                        to = wh.b;
                    }
                    else if (Inside(p, wh.b, wh.radius))
                    {
                        from = wh.b;
                        to = wh.a;
                    }
                    else
                    {
                        continue;
                    }
                    // Keep the velocity and the sideways offset, and come out on the far rim of the twin
                    // mouth, already moving away from it. (Keeping the full offset put the probe back
                    // inside the twin mouth: a slow probe was still in it when the cooldown ran out and
                    // bounced back and forth between the two mouths.)
                    float ox = p.x - from.x;
                    float oy = p.y - from.y;
                    float speed = (float)Math.Sqrt(s.velocity.x * s.velocity.x + s.velocity.y * s.velocity.y);
                    float dx = speed > 1e-5f ? s.velocity.x / speed : 0f;
                    float dy = speed > 1e-5f ? s.velocity.y / speed : 0f;
                    float along = ox * dx + oy * dy;
                    float lx = ox - dx * along;
                    float ly = oy - dy * along;
                    float rim = (float)Math.Sqrt(Math.Max(0f, wh.radius * wh.radius - (lx * lx + ly * ly))) + 0.01f;
                    s.position = new Vector2(to.x + lx + dx * rim, to.y + ly + dy * rim);
                    s.wormholeCooldown = 0.5f;
                    s.wormholeJumps++;
                    s.acceleration = w.Acceleration(s.position);
                    p = s.position;
                    hit = w.HitBody(p);
                    if (hit >= 0)
                    {
                        s.status = FlightStatus.Crashed;
                        s.hitIndex = hit;
                        return;
                    }
                    break;
                }
            }

            for (int i = 0; i < w.beacons.Length; i++)
            {
                if ((s.beacons & (1u << i)) == 0 && Inside(p, w.beacons[i].position, w.beacons[i].radius + w.probeRadius))
                {
                    s.beacons |= 1u << i;
                }
            }

            if (w.station != null && Inside(p, w.StationPosition, w.station.radius))
            {
                Vector2 sv = w.StationVelocity;
                float rvx = s.velocity.x - sv.x;
                float rvy = s.velocity.y - sv.y;
                s.arrivalSpeed = (float)Math.Sqrt(rvx * rvx + rvy * rvy);
                s.status = w.station.maxDockSpeed > 0f && s.arrivalSpeed > w.station.maxDockSpeed
                    ? FlightStatus.TooFast
                    : FlightStatus.Docked;
                return;
            }

            if (!w.InsideBounds(p))
            {
                s.status = FlightStatus.Lost;
                return;
            }

            if (s.FlightTime >= w.maxFlightTime)
            {
                s.status = FlightStatus.Timeout;
            }
        }

        private static bool Inside(Vector2 p, Vector2 c, float r)
        {
            float dx = p.x - c.x;
            float dy = p.y - c.y;
            return dx * dx + dy * dy < r * r;
        }

        /// <summary>
        /// Simulates a whole flight (or up to <paramref name="maxSeconds"/>) and records every
        /// <paramref name="sampleEvery"/>-th step. Returns the state where the simulation stopped.
        /// </summary>
        public static FlightState Simulate(SimWorld world, Vector2 padPosition, FlightPlan plan, float maxSeconds,
            List<PathSample> samples, int sampleEvery)
        {
            FlightState s = Launch(world, padPosition, plan);
            if (samples != null)
            {
                samples.Clear();
                samples.Add(Sample(s));
            }
            int maxSteps = (int)Math.Ceiling(maxSeconds / StepSeconds);
            if (sampleEvery < 1)
            {
                sampleEvery = 1;
            }
            while (s.status == FlightStatus.Flying && s.step < maxSteps)
            {
                FlightState before = s;
                Step(world, ref s, plan);
                if (samples == null)
                {
                    continue;
                }
                if (before.wormholeJumps != s.wormholeJumps)
                {
                    samples.Add(Sample(before)); // end of the segment entering the wormhole
                    samples.Add(Sample(s));
                }
                else if (s.step % sampleEvery == 0 || s.status != FlightStatus.Flying)
                {
                    samples.Add(Sample(s));
                }
            }
            return s;
        }

        public static PathSample Sample(FlightState s)
        {
            return new PathSample
            {
                position = s.position,
                velocity = s.velocity,
                flightTime = s.FlightTime,
                afterBurn = s.burned,
                segment = s.wormholeJumps
            };
        }
    }
}
