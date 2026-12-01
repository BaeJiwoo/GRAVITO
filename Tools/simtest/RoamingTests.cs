using System;
using System.Collections.Generic;
using System.Diagnostics;
using Gravito;
using Gravito.Sim;
using UnityEngine;

public static class RoamingTests
{
    private static int Check(bool passed, string description)
    {
        Console.WriteLine((passed ? "  PASS  " : "  FAIL  ") + description);
        return passed ? 0 : 1;
    }

    public static int Run()
    {
        int failures = 0;
        var stage = new StageDefinition { station = null, burns = 3, deltaVBudget = 1.5f };
        SimWorld world = stage.BuildWorld(null);
        failures += Check(world.InsideBounds(new Vector2(6.99f, 0f)) &&
                          !world.InsideBounds(new Vector2(7f, 0f)), "legacy stage retains its 2.5-unit loss margin");
        stage.flightBounds = new FlightBounds { min = new Vector2(-50f, -60f), max = new Vector2(50f, 60f) };
        world = stage.BuildWorld(null);
        failures += Check(world.InsideBounds(new Vector2(49.99f, 0f)) &&
                          !world.InsideBounds(new Vector2(0f, -60f)), "custom flight bounds ignore camera edges");
        var nodes = new[] { new BurnNode(0.01f, 1f), new BurnNode(0.01f, -2f), new BurnNode(0.1f, 3f) };
        var plan = new FlightPlan { speed = 2f, burnSequence = new BurnSequence(nodes) };
        // The original input can be edited after creating a plan, even between preview and launch.
        nodes[0] = new BurnNode(0f, 10f);
        FlightState state = FlightSim.Launch(world, new Vector2(0, 0), plan);
        FlightSim.Step(world, ref state, plan);
        FlightSim.Step(world, ref state, plan);
        failures += Check(!state.burned, "maneuvers wait for their declared flight time");
        FlightSim.Step(world, ref state, plan);
        failures += Check(state.burnCount == 2 && state.velocity.x == 2.5f && state.deltaVUsed == 1.5f,
            "simultaneous nodes execute in order and partial final impulse spends the remaining budget");
        while (state.FlightTime < 0.2f) FlightSim.Step(world, ref state, plan);
        failures += Check(state.burnCount == 2 && state.velocity.x == 2.5f, "exhausted budget suppresses later burns");
        world.maxBurns = 1;
        state = FlightSim.Simulate(world, new Vector2(0, 0), plan, 0.2f, null, 1);
        failures += Check(state.burnCount == 1 && state.velocity.x == 3f, "one-burn stage caps a multi-node plan");
        world.maxBurns = 0;
        plan = new FlightPlan { speed = 1f, burnTime = 0f, burnDeltaV = -3f };
        state = FlightSim.Simulate(world, new Vector2(0, 0), plan, 0.1f, null, 1);
        failures += Check(!state.burned && state.velocity.x == 1f, "zero-burn stage rejects even a legacy maneuver");
        world.maxBurns = 1;
        state = FlightSim.Simulate(world, new Vector2(0, 0), plan, 0.1f, null, 1);
        failures += Check(state.burnCount == 1 && state.velocity.x == 0f && state.deltaVUsed == 1f,
            "braking spends only the velocity actually removed");
        return failures + LargeSystem();
    }

    private static int LargeSystem()
    {
        StageDefinition stage = RoamingSystem.CreateTestSystem();
        SimWorld world = stage.BuildWorld(null);
        var plan = new FlightPlan
        {
            angleDeg = stage.launch.defaultAngleDeg,
            speed = stage.launch.SpeedFor(stage.launch.defaultPower),
            launchTime = 3.25,
            burnSequence = new BurnSequence(new BurnNode(8f, 0.13f), new BurnNode(21f, -0.1f), new BurnNode(44f, 0.07f))
        };
        int steps = (int)Math.Ceiling(stage.previewSeconds / FlightSim.StepSeconds);
        var path = new List<PathSample>(steps + 1);
        FlightState preview = FlightSim.Simulate(world, stage.launch.position, plan, stage.previewSeconds, path, 1);
        FlightState live = FlightSim.Launch(world, stage.launch.position, plan);
        bool same = true;
        for (int i = 1; i < path.Count; i++)
        {
            FlightSim.Step(world, ref live, plan);
            PathSample sample = path[i];
            same &= live.position.x == sample.position.x && live.position.y == sample.position.y &&
                    live.velocity.x == sample.velocity.x && live.velocity.y == sample.velocity.y &&
                    live.burned == sample.afterBurn;
        }
        int failures = Check(same && preview.step == steps && live.step == steps &&
            live.burnCount == 3 && live.status == FlightStatus.Flying, "60-second roaming preview matches live flight at every step");

        const int repetitions = 5;
        var elapsed = new double[repetitions];
        var watch = new Stopwatch();
        for (int i = 0; i < repetitions; i++)
        {
            watch.Restart();
            FlightSim.Simulate(world, stage.launch.position, plan, stage.previewSeconds, path, 4);
            watch.Stop();
            elapsed[i] = watch.Elapsed.TotalMilliseconds;
        }
        Array.Sort(elapsed);
        Console.WriteLine("  BENCH roaming: {0} bodies, {1} steps, {2} preview samples, median of {3}: {4:0.00} ms",
            world.BodyCount, steps, path.Count, repetitions, elapsed[repetitions / 2]);
        return failures;
    }
}
