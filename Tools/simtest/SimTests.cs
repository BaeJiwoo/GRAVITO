// Headless tests for Gravito.Sim (run: Tools/simtest/run.sh tests)
using System;
using System.Collections.Generic;
using Gravito;
using Gravito.Sim;
using UnityEngine;

public static class SimTests
{
    private static int failures;

    private static void Check(bool ok, string name, string detail)
    {
        Console.WriteLine((ok ? "  PASS  " : "  FAIL  ") + name + (detail.Length > 0 ? "   " + detail : ""));
        if (!ok)
        {
            failures++;
        }
    }

    private static SimWorld World(List<BodyDef> bodies, StationDef station)
    {
        SimWorld w = new SimWorld(bodies, new List<BeaconDef>(), new List<WormholeDef>(), station,
            new Vector2(-50f, -50f), new Vector2(50f, 50f));
        w.maxFlightTime = 1000f;
        return w;
    }

    public static int Run()
    {
        failures = 0;
        Console.WriteLine("Gravito.Sim tests");

        // 1. Circular orbit closes and keeps its radius (leapfrog).
        {
            var bodies = new List<BodyDef> { new BodyDef { mu = 10f, radius = 0.5f, motion = BodyMotion.At(0f, 0f) } };
            SimWorld w = World(bodies, null);
            float r = 2.5f;
            float v = (float)Math.Sqrt(10f / r);
            FlightPlan plan = new FlightPlan { angleDeg = 0f, speed = v, burnTime = -1f };
            FlightState s = FlightSim.Launch(w, new Vector2(0f, -r), plan);
            double period = 2.0 * Math.PI * r / v;
            int steps = (int)Math.Round(period / FlightSim.StepSeconds);
            float rMin = 1e9f, rMax = 0f;
            for (int i = 0; i < steps * 3; i++)
            {
                FlightSim.Step(w, ref s, plan);
                float rr = s.position.magnitude;
                rMin = Math.Min(rMin, rr);
                rMax = Math.Max(rMax, rr);
            }
            float err = (s.position - new Vector2(0f, -r)).magnitude;
            Check(s.status == FlightStatus.Flying, "orbit: no crash over 3 periods", s.status.ToString());
            Check(rMax - rMin < 0.01f, "orbit: radius drift < 0.01 over 3 periods", "range " + (rMax - rMin).ToString("0.00000"));
            Check(err < 0.1f, "orbit: phase error after 3 periods < 0.1", "err " + err.ToString("0.0000"));
        }

        // 2. Energy is conserved on a hyperbolic flyby of a static planet (speed out == speed in).
        {
            var bodies = new List<BodyDef> { new BodyDef { mu = 8f, radius = 0.4f, motion = BodyMotion.At(0f, 0f) } };
            SimWorld w = World(bodies, null);
            FlightPlan plan = new FlightPlan { angleDeg = 90f, speed = 3f, burnTime = -1f };
            FlightState s = FlightSim.Launch(w, new Vector2(1.2f, -20f), plan);
            float e0 = 0.5f * 9f - 8f / 20.036f;
            for (int i = 0; i < 4000 && s.status == FlightStatus.Flying; i++)
            {
                FlightSim.Step(w, ref s, plan);
            }
            float e1 = 0.5f * s.velocity.sqrMagnitude - 8f / s.position.magnitude;
            Check(Math.Abs(e1 - e0) < 0.01f, "flyby: energy conserved (static planet)", "dE " + (e1 - e0).ToString("0.00000"));
            float turn = Vector2.Dot(s.velocity.normalized, new Vector2(0f, 1f));
            Check(turn < 0.9f, "flyby: path is bent by gravity", "cos(turn) " + turn.ToString("0.000"));
        }

        // 3. Swing-by: a planet moving +X at 2 u/s. Passing behind it speeds the probe up, in front slows it.
        {
            float vMax = 0f, vMin = 99f, dxAtMax = 0f, dxAtMin = 0f;
            for (int k = -16; k <= 16; k++)
            {
                float dx = k * 0.2f;
                // Circle of radius 1000 centered at (0, 1000): phase 270 = bottom, moving +X.
                var bodies = new List<BodyDef>
                {
                    new BodyDef { mu = 6f, radius = 0.3f, motion = BodyMotion.Orbit(new Vector2(-7f + dx, 1000f), 1000f, (float)(2.0 * Math.PI * 1000.0 / 2.0), 270f) }
                };
                SimWorld w = World(bodies, null);
                FlightPlan plan = new FlightPlan { angleDeg = 90f, speed = 2.5f, burnTime = -1f };
                FlightState s = FlightSim.Launch(w, new Vector2(0f, -8f), plan);
                // Measure once the probe is far from the encounter (before it leaves the test bounds).
                for (int i = 0; i < 8000 && s.status == FlightStatus.Flying && s.position.y < 35f; i++)
                {
                    FlightSim.Step(w, ref s, plan);
                }
                if (s.status != FlightStatus.Flying)
                {
                    continue;
                }
                float v = s.velocity.magnitude;
                if (v > vMax) { vMax = v; dxAtMax = dx; }
                if (v < vMin) { vMin = v; dxAtMin = dx; }
            }
            // Larger dx = the planet crosses x = 0 earlier, so the probe passes behind it.
            Check(vMax > 2.9f, "swing-by: best pass adds speed", "vmax " + vMax.ToString("0.00") + " at dx " + dxAtMax);
            Check(vMin < 1.7f, "swing-by: worst pass removes speed", "vmin " + vMin.ToString("0.00") + " at dx " + dxAtMin);
            Check(dxAtMax > dxAtMin, "swing-by: gain when passing behind the planet", "");
        }

        // 4. Determinism: Simulate() and manual stepping give bit-identical results.
        {
            var bodies = new List<BodyDef>
            {
                new BodyDef { mu = 30f, radius = 0.8f, motion = BodyMotion.At(0f, 0f) },
                new BodyDef { mu = 5f, radius = 0.3f, motion = BodyMotion.OrbitBody(0, 3f, 6f, 30f) }
            };
            SimWorld w = World(bodies, null);
            FlightPlan plan = new FlightPlan { launchTime = 1.37, angleDeg = 10f, speed = 3.4f, burnTime = 2.5f, burnDeltaV = 0.8f };
            var samples = new List<PathSample>();
            FlightState a = FlightSim.Simulate(w, new Vector2(0f, -2f), plan, 8f, samples, 1);
            FlightState b = FlightSim.Launch(w, new Vector2(0f, -2f), plan);
            while (b.status == FlightStatus.Flying && b.step < a.step)
            {
                FlightSim.Step(w, ref b, plan);
            }
            Check(a.position.x == b.position.x && a.position.y == b.position.y && a.status == b.status,
                "determinism: preview == flight (bit identical)", a.position + " vs " + b.position);
            Check(a.burned == (a.FlightTime >= 2.5f), "burn: fires at its node time", "burned " + a.burned);
        }

        // 5. Burn adds exactly deltaV along the velocity.
        {
            SimWorld w = World(new List<BodyDef>(), null);
            FlightPlan plan = new FlightPlan { angleDeg = 0f, speed = 2f, burnTime = 0.5f, burnDeltaV = 1f };
            FlightState s = FlightSim.Launch(w, new Vector2(0f, 0f), plan);
            for (int i = 0; i < 400; i++)
            {
                FlightSim.Step(w, ref s, plan);
            }
            Check(Math.Abs(s.velocity.x - 3f) < 1e-4f, "burn: +1 prograde in empty space -> speed 3", s.velocity.ToString());
        }

        // 6. Wormhole keeps the velocity and moves the probe to the twin mouth.
        {
            var holes = new List<WormholeDef> { new WormholeDef { a = new Vector2(0f, 2f), b = new Vector2(5f, -3f), radius = 0.5f } };
            SimWorld w = new SimWorld(new List<BodyDef>(), new List<BeaconDef>(), holes, null, new Vector2(-50f, -50f), new Vector2(50f, 50f));
            FlightPlan plan = new FlightPlan { angleDeg = 90f, speed = 2f, burnTime = -1f };
            var samples = new List<PathSample>();
            FlightState s = FlightSim.Simulate(w, new Vector2(0f, 0f), plan, 2f, samples, 4);
            Check(s.wormholeJumps == 1 && s.position.x > 4f, "wormhole: probe exits the twin mouth", s.position + " jumps " + s.wormholeJumps);
            bool hasSegments = samples.Count > 2 && samples[samples.Count - 1].segment == 1;
            Check(hasSegments, "wormhole: path samples split into segments", "");
        }

        // 7. Docking speed limit and crash detection.
        {
            var bodies = new List<BodyDef> { new BodyDef { mu = 0f, radius = 0.5f, motion = BodyMotion.At(0f, 5f), kind = BodyKind.Asteroid } };
            SimWorld w = World(bodies, new StationDef { motion = BodyMotion.At(3f, 0f), radius = 0.5f, maxDockSpeed = 1f });
            FlightState crash = FlightSim.Simulate(w, new Vector2(0f, 0f), new FlightPlan { angleDeg = 90f, speed = 3f, burnTime = -1f }, 5f, null, 1);
            Check(crash.status == FlightStatus.Crashed && crash.hitIndex == 0, "crash: asteroid hit detected", crash.status.ToString());
            FlightState fast = FlightSim.Simulate(w, new Vector2(0f, 0f), new FlightPlan { angleDeg = 0f, speed = 3f, burnTime = -1f }, 5f, null, 1);
            Check(fast.status == FlightStatus.TooFast, "dock: too fast is rejected", fast.status + " " + fast.arrivalSpeed);
            FlightState slow = FlightSim.Simulate(w, new Vector2(0f, 0f), new FlightPlan { angleDeg = 0f, speed = 0.8f, burnTime = -1f }, 10f, null, 1);
            Check(slow.status == FlightStatus.Docked, "dock: slow approach docks", slow.status + " " + slow.arrivalSpeed);
        }

        Console.WriteLine(failures == 0 ? "ALL TESTS PASSED" : failures + " TEST(S) FAILED");
        return failures;
    }
}
