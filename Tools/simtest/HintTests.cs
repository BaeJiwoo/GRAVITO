using System;
using System.Collections.Generic;
using Gravito;
using Gravito.Sim;

public static class HintTests
{
    public static int Run()
    {
        int failures = 0;
        var expected = new List<PathSample>();
        var ghost = new List<PathSample>();
        var regions = new List<HintRegion>();
        foreach (StageDefinition stage in StageLibrary.Campaign())
        {
            var refs = StageTools.Reference[stage.id];
            FlightState reference = StageTools.Fly(stage, refs[refs.Count - 1], expected, stage.maxFlightTime);
            FlightState actual;
            bool matches = CampaignReference.TryFly(stage, ghost, out actual)
                && reference.status == FlightStatus.Docked && actual.FlightTime == reference.FlightTime
                && actual.arrivalSpeed == reference.arrivalSpeed && ghost.Count == expected.Count;
            for (int i = 0; matches && i < ghost.Count; i++)
            {
                PathSample a = expected[i], b = ghost[i];
                matches = a.flightTime == b.flightTime && a.segment == b.segment && a.afterBurn == b.afterBurn
                    && a.position.x == b.position.x && a.position.y == b.position.y
                    && a.velocity.x == b.velocity.x && a.velocity.y == b.velocity.y;
            }
            failures += Check(matches, stage.id + " answer playback matches every verification sample");
            HintGuide.GetRegions(stage, regions);
            failures += Check(regions.Count > 0 && HintGuide.Message(stage, 1).Length > 0, stage.id + " guide targets");
        }

        var swing = StageLibrary.Get("4-1");
        HintGuide.GetRegions(swing, regions);
        failures += Check(regions.Count == 1 && regions[0].bodyIndex >= 0
            && swing.bodies[regions[0].bodyIndex].name == "Ares" && regions[0].radius == 2.5f,
            "swing-by ring tracks the named moving body and intent radius");
        var hard = StageLibrary.Get("5-H2");
        HintGuide.GetRegions(hard, regions);
        failures += Check(regions.Count == 2 && regions[0].position.x == hard.wormholes[0].a.x
            && regions[1].position.y == hard.wormholes[0].b.y && regions[0].radius == hard.wormholes[0].radius,
            "wormhole rings mark both mouths");

        for (int stars = 0; stars <= 3; stars++)
        {
            failures += Check(HintGuide.AwardStars(stars, 2) == stars
                && HintGuide.AwardStars(stars, 3) == Math.Min(2, stars),
                "tier 3 preserves earned stars up to two: " + stars);
        }
        failures += Check(!HintGuide.ShouldHighlight(swing, 4, 0) && HintGuide.ShouldHighlight(swing, 5, 0)
            && !HintGuide.ShouldHighlight(hard, 19, 2) && HintGuide.ShouldHighlight(hard, 20, 2)
            && !HintGuide.ShouldHighlight(hard, 21, 3), "hint prompt after five or twenty completed failures");
        FlightState unused;
        failures += Check(!CampaignReference.TryFly(StageLibrary.Sandbox(), ghost, out unused) && ghost.Count == 0,
            "sandbox clears the previous answer ghost");
        return failures;
    }

    private static int Check(bool condition, string name)
    {
        Console.WriteLine((condition ? "  PASS  " : "  FAIL  ") + name);
        return condition ? 0 : 1;
    }
}
