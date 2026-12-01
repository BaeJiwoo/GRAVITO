using System;
using System.Collections.Generic;
using Gravito;
using Gravito.Sim;
using UnityEngine;

public static class FlightFeedbackTests
{
    public static int Run()
    {
        int failures = 0;
        var pad = new Vector2(0f, 0f);
        var plan = new FlightPlan { launchTime = 12, angleDeg = 0f, speed = 2f, burnTime = -1f };
        var station = new StationDef { motion = BodyMotion.At(2f, 1f), radius = 0.1f };
        var world = World(station);
        world.maxFlightTime = 2f;
        var result = FlightSim.Simulate(world, pad, plan, 4f, null, 7);
        Check(ref failures, result.status == FlightStatus.Timeout && result.hasClosestApproach
            && Near(result.closestStationDistanceSquared, 1f) && Near(result.closestFlightTime, 1f)
            && Near(result.closestProbePosition.x, 2f) && Near(result.closestProbePosition.y, 0f),
            "miss records the closest probe sample and elapsed time before timeout");
        var manual = FlightSim.Launch(world, pad, plan);
        while (!manual.Done) FlightSim.Step(world, ref manual, plan);
        Check(ref failures, manual.closestStationDistanceSquared == result.closestStationDistanceSquared
            && manual.closestFlightTime == result.closestFlightTime
            && manual.closestProbePosition.x == result.closestProbePosition.x
            && manual.closestProbePosition.y == result.closestProbePosition.y,
            "preview and fixed-step flight agree on closest approach");

        var obstacle = new BodyDef { name = "Surveyor", mu = 0f, radius = 0.2f, motion = BodyMotion.At(1f, 0f) };
        var crash = FlightSim.Simulate(World(station, obstacle), pad, plan, 2f, null, 1);
        Check(ref failures, crash.status == FlightStatus.Crashed && crash.hitBodyName == "Surveyor"
            && crash.hitIndex == 0 && Math.Abs(crash.FlightTime - 0.33f) <= FlightSim.StepSeconds
            && crash.closestFlightTime == crash.FlightTime, "impact identifies the body and impact time");

        // At t=0 the probe and station share a position; the station is moving toward +Y.
        station.motion = BodyMotion.Orbit(pad, 3f, (float)(2.0 * Math.PI), 0f);
        station.maxDockSpeed = 1f;
        plan.launchTime = 0;
        plan.speed = 0;
        var fast = FlightSim.Launch(World(station), new Vector2(3f, 0f), plan);
        Check(ref failures, fast.status == FlightStatus.TooFast && Near(fast.arrivalSpeed, 3f)
            && fast.dockSpeedLimit == 1f && fast.closestStationDistanceSquared == 0f,
            "overspeed reports moving-station relative speed and limit at contact");

        var empty = World(null);
        var lost = FlightSim.Launch(empty, empty.boundsMax, plan);
        Check(ref failures, lost.status == FlightStatus.Lost && lost.exitSide == (ExitSide.North | ExitSide.East)
            && !lost.hasClosestApproach, "exact corner loss reports both boundaries without a station");
        plan.angleDeg = 180f;
        plan.speed = 3f;
        lost = FlightSim.Simulate(empty, pad, plan, 4f, null, 1);
        Check(ref failures, lost.status == FlightStatus.Lost && lost.exitSide == ExitSide.West,
            "crossing just the west edge reports west");

        // Teleport skips the station entirely. A line segment connecting the mouths would pass through it.
        var mouths = new[] { new WormholeDef { a = new Vector2(-2f, 0f), b = new Vector2(2f, 0f), radius = 0.2f } };
        var holeWorld = new SimWorld(null, null, mouths, new StationDef { motion = BodyMotion.At(0f, 0f), radius = 0.1f },
            new Vector2(-10f, -10f), new Vector2(10f, 10f));
        plan.speed = 1f;
        plan.angleDeg = 0f;
        var jump = FlightSim.Simulate(holeWorld, new Vector2(-3f, 0f), plan, 2f, new List<PathSample>(), 9);
        Check(ref failures, jump.wormholeJumps == 1 && jump.closestStationDistanceSquared > 4f,
            "closest approach never interpolates across a wormhole gap");
        return failures;
    }

    private static SimWorld World(StationDef station, BodyDef obstacle = null)
    {
        var bodies = obstacle == null ? null : new[] { obstacle };
        return new SimWorld(bodies, null, null, station, new Vector2(-5f, -5f), new Vector2(5f, 5f))
            { boundsMargin = 0f };
    }

    private static bool Near(float actual, float expected)
    {
        return Math.Abs(actual - expected) < 0.001f;
    }

    private static void Check(ref int failures, bool passed, string message)
    {
        Console.WriteLine((passed ? "  PASS  " : "  FAIL  ") + "feedback: " + message);
        if (!passed) failures++;
    }
}
