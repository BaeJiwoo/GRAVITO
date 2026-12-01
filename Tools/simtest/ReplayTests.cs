using System;
using System.Collections.Generic;
using Gravito;
using Gravito.Sim;
using UnityEngine;

public static class ReplayTests
{
    public static int Run()
    {
        int failures = 0;
        Action<bool, string> check = (ok, label) =>
        {
            Console.WriteLine((ok ? "  PASS  " : "  FAIL  ") + "replay: " + label);
            if (!ok) failures++;
        };
        ReferenceSolutions.Register((id, window, angle, power, burn, xy) =>
        {
            StageDefinition stage = StageLibrary.Get(id);
            List<BodyDef> anchors = new List<BodyDef>();
            for (int i = 0; i < xy.Length; i += 2)
                anchors.Add(stage.MakeAnchor(new Vector2(xy[i], xy[i + 1])));
            FlightPlan plan = new FlightPlan { launchTime = window, angleDeg = angle,
                speed = stage.launch.SpeedFor(power), burnTime = burn, burnDeltaV = stage.burnDeltaV };
            SimWorld world = stage.BuildWorld(anchors);
            FlightState live = FlightSim.Launch(world, stage.launch.position, plan);
            while (!live.Done)
                FlightSim.Step(world, ref live, plan);
            PersonalFlightRecords records = new PersonalFlightRecords(id);
            bool recorded = records.Record(FlightReplay.Capture(stage, plan, power, anchors, live, 3, false));
            // A player can freely move their anchor after docking.
            if (anchors.Count > 0) anchors[0].motion.position = new Vector2(-8f, 8f);
            FlightReplay loaded = PersonalFlightRecords.Decode(stage, records.Encode()).Get(ReplayMetric.FlightTime);
            List<PathSample> ghost = new List<PathSample>();
            FlightState replay = loaded == null ? new FlightState() : loaded.Simulate(stage, ghost);
            check(recorded && loaded != null && loaded.Plan.launchTime == window && loaded.Power == power
                && loaded.Plan.angleDeg == angle && loaded.Plan.burnTime == burn && replay.status == FlightStatus.Docked
                && replay.step == live.step && replay.arrivalSpeed == live.arrivalSpeed && ghost.Count > 1
                && ghost[ghost.Count - 1].flightTime == live.FlightTime,
                id + " saved/reloaded input reproduces docking tick and speed");
        });

        StageDefinition first = StageLibrary.Get(0);
        PersonalFlightRecords ranked = new PersonalFlightRecords(first.id);
        List<BodyDef> none = new List<BodyDef>();
        FlightState result = new FlightState { status = FlightStatus.Docked, step = 100, arrivalSpeed = 2 };
        FlightPlan basePlan = new FlightPlan { angleDeg = 1, burnTime = -1 };
        FlightReplay original = FlightReplay.Capture(first, basePlan, 0, none, result, 4, false);
        ranked.Record(original);
        result.step = 75;
        result.arrivalSpeed = 3;
        FlightReplay fastest = FlightReplay.Capture(first, basePlan, 0, none, result, 5, false);
        ranked.Record(fastest);
        result.step = 125;
        result.arrivalSpeed = 1;
        FlightReplay fewest = FlightReplay.Capture(first, basePlan, 0, none, result, 2, false);
        ranked.Record(fewest);
        result.arrivalSpeed = 0.5f;
        FlightReplay softest = FlightReplay.Capture(first, basePlan, 0, none, result, 4, true);
        ranked.Record(softest);
        check(ranked.Get(ReplayMetric.FlightTime) == fastest && ranked.Get(ReplayMetric.DockSpeed) == softest
            && ranked.Get(ReplayMetric.Attempts) == fewest && !ranked.Record(softest), "three independent bests and stable ties");
        PersonalFlightRecords reloaded = PersonalFlightRecords.Decode(first, ranked.Encode());
        check(reloaded.Get(ReplayMetric.FlightTime).FlightTime == fastest.FlightTime
            && reloaded.Get(ReplayMetric.DockSpeed).DockSpeed == softest.DockSpeed
            && reloaded.Get(ReplayMetric.Attempts).Attempts == fewest.Attempts, "independent records survive a reload");
        FlightReplay independent = FlightReplay.Capture(first, basePlan, 0, none, result, 4, false);
        check(reloaded.Get(ReplayMetric.DockSpeed).UsedAnswerGhost && reloaded.Record(independent)
            && !reloaded.Get(ReplayMetric.DockSpeed).UsedAnswerGhost && !reloaded.Record(softest),
            "assistance survives reload and an equally good unassisted route wins the ghost");
        var outdatedGhost = new List<PathSample>();
        reloaded.ValidateRoutes(first, outdatedGhost);
        check(reloaded.Get(ReplayMetric.FlightTime) == null && reloaded.Get(ReplayMetric.DockSpeed) == null
            && reloaded.Get(ReplayMetric.Attempts) == null && outdatedGhost.Count == 0 && reloaded.Record(original),
            "stale stage scores are removed without blocking replacement");
        result.status = FlightStatus.Crashed;
        check(!ranked.Record(FlightReplay.Capture(first, basePlan, 0, none, result, 1, false)), "failed launch cannot replace records");
        byte[] bytes = Convert.FromBase64String(ranked.Encode());
        string truncated = Convert.ToBase64String(bytes, 0, bytes.Length - 1);
        bytes[0]++;
        check(PersonalFlightRecords.Decode(first, "bad").Get(ReplayMetric.FlightTime) == null
            && PersonalFlightRecords.Decode(first, truncated).Get(ReplayMetric.FlightTime) == null
            && PersonalFlightRecords.Decode(first, Convert.ToBase64String(bytes)).Get(ReplayMetric.FlightTime) == null
            && PersonalFlightRecords.Decode(StageLibrary.Get(1), ranked.Encode()).Get(ReplayMetric.FlightTime) == null,
            "corrupt, truncated, incompatible and wrong-stage records are ignored");
        return failures;
    }
}
