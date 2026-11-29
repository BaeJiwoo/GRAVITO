// Level design / verification tools running the real game simulator headless.
//   run.sh verify                 – all stages: sanity, "no tools" search, reference solutions
//   run.sh search <id> [samples]  – random search over every player control, prints solutions
//   run.sh path <id> <solution#>  – prints the path of a reference solution (for placing beacons)
using System;
using System.Collections.Generic;
using System.Globalization;
using Gravito;
using Gravito.Sim;
using UnityEngine;

public static class StageTools
{
    /// <summary>One complete set of player inputs.</summary>
    public class Solution
    {
        public double launchTime;
        public float angle;
        public float power;
        public float burnTime = -1f;
        public List<Vector2> anchors = new List<Vector2>();

        public override string ToString()
        {
            string s = string.Format(CultureInfo.InvariantCulture, "t={0:0.000} angle={1:0.00} power={2:0.000}", launchTime, angle, power);
            if (burnTime >= 0f) s += string.Format(CultureInfo.InvariantCulture, " burn@{0:0.000}", burnTime);
            foreach (Vector2 a in anchors) s += " anchor" + a;
            return s;
        }
    }

    // Reference solutions found with "search" and kept as regression checks (stage id -> solutions).
    public static readonly Dictionary<string, List<Solution>> Reference = new Dictionary<string, List<Solution>>();

    private static void Ref(string id, double t, float angle, float power, float burn, params float[] anchorXY)
    {
        Solution s = new Solution { launchTime = t, angle = angle, power = power, burnTime = burn };
        for (int i = 0; i + 1 < anchorXY.Length; i += 2)
        {
            s.anchors.Add(new Vector2(anchorXY[i], anchorXY[i + 1]));
        }
        List<Solution> list;
        if (!Reference.TryGetValue(id, out list))
        {
            list = new List<Solution>();
            Reference[id] = list;
        }
        list.Add(s);
    }

    static StageTools()
    {
        ReferenceSolutions.Register((id, t, a, p, b, xy) => Ref(id, t, a, p, b, xy));
    }

    public static FlightState Fly(StageDefinition st, Solution sol, List<PathSample> samples, float seconds)
    {
        List<BodyDef> anchors = new List<BodyDef>();
        foreach (Vector2 a in sol.anchors)
        {
            anchors.Add(st.MakeAnchor(a));
        }
        SimWorld w = st.BuildWorld(anchors);
        FlightPlan plan = new FlightPlan
        {
            launchTime = sol.launchTime,
            angleDeg = sol.angle,
            speed = st.launch.SpeedFor(sol.power),
            burnTime = sol.burnTime,
            burnDeltaV = st.burnDeltaV
        };
        return FlightSim.Simulate(w, st.launch.position, plan, seconds, samples, 20);
    }

    public static int Run(string[] args)
    {
        string mode = args[0];
        if (mode == "verify")
        {
            return Verify();
        }
        if (mode == "search" && args.Length >= 2)
        {
            int n = args.Length >= 3 ? int.Parse(args[2]) : 20000;
            int seed = args.Length >= 4 ? int.Parse(args[3]) : 1;
            Search(StageLibrary.Get(args[1]), n, seed);
            return 0;
        }
        if (mode == "rules")
        {
            // Design-rule checks only (faster to iterate on one stage): rules [id] [samples]
            int problems = 0;
            int n = args.Length >= 3 ? int.Parse(args[2]) : 20000;
            foreach (StageDefinition st in StageLibrary.Campaign())
            {
                if (args.Length >= 2 && args[1] != "all" && st.id != args[1]) continue;
                Console.WriteLine("== " + st.code + " " + st.title + (st.isHard ? " [HARD]" : ""));
                List<Solution> refs;
                Reference.TryGetValue(st.id, out refs);
                problems += RuleChecks.Check(st, refs, n, true);
            }
            Console.WriteLine(problems == 0 ? "RULES OK" : problems + " RULE PROBLEM(S)");
            return problems;
        }
        if (mode == "path" && args.Length >= 3)
        {
            StageDefinition st = StageLibrary.Get(args[1]);
            Solution sol = Reference[st.id][int.Parse(args[2])];
            var samples = new List<PathSample>();
            FlightState f = Fly(st, sol, samples, st.maxFlightTime);
            Console.WriteLine(st.id + " " + sol + " -> " + f.status + " t=" + f.FlightTime.ToString("0.00"));
            foreach (PathSample p in samples)
            {
                Console.WriteLine(string.Format(CultureInfo.InvariantCulture, "  t={0,6:0.00}  pos=({1,6:0.00},{2,6:0.00})  v={3:0.00}{4}",
                    p.flightTime, p.position.x, p.position.y, p.velocity.magnitude, p.afterBurn ? "  [after burn]" : ""));
            }
            return 0;
        }
        Console.WriteLine("usage: verify | rules [id|all] [samples] | search <id> [samples] [seed] | path <id> <n>");
        return 1;
    }

    // ------------------------------------------------------------------ verify

    private static int Verify()
    {
        int problems = 0;
        List<StageDefinition> stages = new List<StageDefinition>(StageLibrary.Campaign());
        stages.Add(StageLibrary.Sandbox());
        foreach (StageDefinition st in stages)
        {
            Console.WriteLine("== " + st.code + " " + st.title + (st.isHard ? " [HARD]" : ""));
            problems += Sanity(st);

            // Can it be solved with nothing but launch angle/power (and window)?
            int plain = CountPlainSolutions(st);
            // Tools are required unless the stage rewards NOT using them (e.g. a "NO ANCHOR" star).
            bool anchorOptional = st.objectives.Exists(o => o.type == ObjectiveType.NoAnchor);
            bool needsTools = st.burns > 0 || (st.anchors > 0 && !anchorOptional);
            int grid = (st.timingWindow ? 24 : 1) * 720 * 21;
            double density = 100.0 * plain / grid;
            // Hard stages may keep ultra-narrow accidental routes (< 0.01 % of the launch grid).
            bool tolerated = st.isHard && density < 0.01;
            Console.WriteLine("   plain launches that dock (no anchor/burn): " + plain + " (" + density.ToString("0.0000") + "% of grid)" +
                              (needsTools && !st.isSandbox ? (plain == 0 ? "  OK (tools required)" : tolerated ? "  NOTE: narrow accidental routes" : "  WARNING: solvable without tools") : ""));
            if (needsTools && !st.isSandbox && plain > 0 && !tolerated)
            {
                problems++;
            }

            if (st.timingWindow)
            {
                // Same search with every moving body's gravity switched off: must be unsolvable if the stage is about swing-bys.
                StageDefinition noAssist = CloneWithoutMovingGravity(st);
                int unassisted = CountPlainSolutions(noAssist);
                Console.WriteLine("   ...without moving-body gravity: " + unassisted + (unassisted == 0 ? "  OK (needs the moving bodies)" : "  NOTE"));
            }

            List<Solution> refs;
            if (Reference.TryGetValue(st.id, out refs))
            {
                for (int i = 0; i < refs.Count; i++)
                {
                    FlightState f = Fly(st, refs[i], null, st.maxFlightTime);
                    bool[] met = new bool[st.objectives.Count];
                    int stars = MissionRules.CountStars(st, f, 1, refs[i].anchors.Count, met);
                    Console.WriteLine("   ref#" + i + " " + f.status + " stars=" + stars + " beacons=" + CountBits(f.beacons) + "/" + st.beacons.Count +
                                      " t=" + f.FlightTime.ToString("0.00") + " v=" + f.arrivalSpeed.ToString("0.00") + "   (" + refs[i] + ")");
                    if (f.status != FlightStatus.Docked)
                    {
                        problems++;
                    }
                }
            }
            else if (!st.isSandbox)
            {
                Console.WriteLine("   WARNING: no reference solution");
                problems++;
            }
            problems += RuleChecks.Check(st, refs, 20000, false);
        }
        Console.WriteLine(problems == 0 ? "VERIFY OK" : problems + " PROBLEM(S)");
        return problems;
    }

    private static int Sanity(StageDefinition st)
    {
        int p = 0;
        SimWorld w = st.BuildWorld(null);
        w.Evaluate(0);
        if (w.HitBody(st.launch.position) >= 0) { Console.WriteLine("   PROBLEM: pad inside a body"); p++; }
        for (int i = 0; i < st.beacons.Count; i++)
        {
            if (w.HitBody(st.beacons[i].position) >= 0) { Console.WriteLine("   PROBLEM: beacon " + i + " inside a body"); p++; }
        }
        Vector2 s = w.StationPosition;
        if (w.HitBody(s) >= 0) { Console.WriteLine("   PROBLEM: station inside a body"); p++; }
        if (s.x < st.viewMin.x || s.x > st.viewMax.x || s.y < st.viewMin.y || s.y > st.viewMax.y) { Console.WriteLine("   PROBLEM: station outside view"); p++; }
        return p;
    }

    private static StageDefinition CloneWithoutMovingGravity(StageDefinition st)
    {
        StageDefinition c = (StageDefinition)st.GetType().GetMethod("MemberwiseClone", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(st, null);
        c.bodies = new List<BodyDef>();
        foreach (BodyDef b in st.bodies)
        {
            BodyDef nb = b.Clone();
            if (nb.motion.IsOrbit)
            {
                nb.mu = 0f;
            }
            c.bodies.Add(nb);
        }
        return c;
    }

    private static int CountPlainSolutions(StageDefinition st)
    {
        SimWorld w = st.BuildWorld(null);
        int count = 0;
        int windows = st.timingWindow ? 24 : 1;
        for (int wi = 0; wi < windows; wi++)
        {
            double t = st.timingWindow ? st.windowMax * wi / windows : 0.0;
            for (int a = 0; a < 720; a++)
            {
                for (int pw = 0; pw <= 20; pw++)
                {
                    FlightPlan plan = new FlightPlan { launchTime = t, angleDeg = a * 0.5f, speed = st.launch.SpeedFor(pw / 20f), burnTime = -1f };
                    FlightState f = FlightSim.Simulate(w, st.launch.position, plan, st.maxFlightTime, null, 1);
                    if (f.status == FlightStatus.Docked)
                    {
                        count++;
                    }
                }
            }
        }
        return count;
    }

    // ------------------------------------------------------------------ search

    private static void Search(StageDefinition st, int samples, int seed)
    {
        System.Random rng = new System.Random(seed);
        var found = new List<KeyValuePair<FlightState, Solution>>();
        int docks = 0;
        for (int n = 0; n < samples; n++)
        {
            Solution sol = new Solution
            {
                launchTime = st.timingWindow ? rng.NextDouble() * st.windowMax : 0.0,
                angle = (float)(rng.NextDouble() * 360.0),
                power = (float)rng.NextDouble()
            };
            if (st.burns > 0 && rng.NextDouble() < 0.85)
            {
                sol.burnTime = (float)(rng.NextDouble() * st.previewSeconds);
            }
            int anchorCount = st.anchors > 0 ? rng.Next(0, Math.Min(st.anchors, 2) + 1) : 0;
            for (int i = 0; i < anchorCount; i++)
            {
                sol.anchors.Add(new Vector2((float)(st.viewMin.x + rng.NextDouble() * (st.viewMax.x - st.viewMin.x)),
                    (float)(st.viewMin.y + rng.NextDouble() * (st.viewMax.y - st.viewMin.y))));
            }
            FlightState f = Fly(st, sol, null, st.maxFlightTime);
            if (f.status == FlightStatus.Docked)
            {
                docks++;
                found.Add(new KeyValuePair<FlightState, Solution>(f, sol));
            }
        }
        Console.WriteLine(st.code + ": " + docks + " / " + samples + " random plans dock (" + (100.0 * docks / samples).ToString("0.000") + "%)");
        found.Sort((x, y) =>
        {
            int b = CountBits(y.Key.beacons).CompareTo(CountBits(x.Key.beacons));
            return b != 0 ? b : x.Key.FlightTime.CompareTo(y.Key.FlightTime);
        });
        for (int i = 0; i < found.Count && i < 12; i++)
        {
            FlightState f = found[i].Key;
            Console.WriteLine("  beacons=" + CountBits(f.beacons) + " t=" + f.FlightTime.ToString("0.00") + " v=" + f.arrivalSpeed.ToString("0.00") +
                              " burned=" + f.burned + BurnInfo(st, found[i].Value) + "   " + found[i].Value);
        }
    }

    /// <summary>Distance to the nearest gravity body and speed at the moment of the burn.</summary>
    public static string BurnInfo(StageDefinition st, Solution sol)
    {
        if (sol.burnTime < 0f)
        {
            return "";
        }
        List<BodyDef> anchors = new List<BodyDef>();
        foreach (Vector2 a in sol.anchors) anchors.Add(st.MakeAnchor(a));
        SimWorld w = st.BuildWorld(anchors);
        FlightPlan plan = new FlightPlan { launchTime = sol.launchTime, angleDeg = sol.angle, speed = st.launch.SpeedFor(sol.power), burnTime = -1f };
        FlightState s = FlightSim.Launch(w, st.launch.position, plan);
        while (s.status == FlightStatus.Flying && s.FlightTime < sol.burnTime) FlightSim.Step(w, ref s, plan);
        float best = 1e9f;
        for (int i = 0; i < w.BodyCount; i++)
        {
            if (w.bodies[i].mu > 0f) best = Math.Min(best, (w.BodyPosition(i) - s.position).magnitude);
        }
        return " burnR=" + best.ToString("0.00") + " burnV=" + s.velocity.magnitude.ToString("0.00");
    }

    public static int CountBits(uint v)
    {
        int c = 0;
        while (v != 0)
        {
            c += (int)(v & 1u);
            v >>= 1;
        }
        return c;
    }
}
