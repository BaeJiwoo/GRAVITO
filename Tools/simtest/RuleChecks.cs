// Design-rule checks from "GRAVITO 스테이지 기획 규칙":
//   rule 1  solution width — 1a floor (every input wider than 2x the smallest UI step),
//           1b learning stages: at most 2 inputs narrower than the "broad" widths
//   rule 2  the dock is inside the predicted path (preview >= flight + 0.5 s)
//   rule 4  intent events happen on the solution path, and on most random solutions
//   rule 5  the 3-star route also passes rule 1; hard stages do not use "within N tries"
// Widths are measured on the widest solution found (seeds re-centred input by input), not on
// whichever reference solution happens to be stored.
using System;
using System.Collections.Generic;
using System.Globalization;
using Gravito;
using Gravito.Sim;
using UnityEngine;

public static class RuleChecks
{
    // 1a: two smallest UI steps. PC = Shift steps, mobile = buttons (no Shift).
    public const double FloorAnglePC = 0.2, FloorPowerPC = 0.004, FloorWindow = 0.04, FloorBurn = 0.04, FloorAnchor = 0.1;
    // Mobile buttons get the same fine steps through the HUD's FINE toggle.
    public const double FloorAngleMobile = 0.2, FloorPowerMobile = 0.004;
    // 1b: "broad" widths. Learning stages may have at most MaxNarrowLearning inputs narrower than these.
    public const double BroadAngle = 5.0, BroadPower = 0.10, BroadWindow = 0.5, BroadBurn = 0.5, BroadAnchor = 0.5;
    public const int MaxNarrowLearning = 2;
    public const float PreviewMargin = 0.5f;
    public const double IntentShare = 0.9;

    public class Dim
    {
        public string name;
        public double lo, hi;
        public bool clamped;
        public double floorPC, floorMobile, broad;
        public double Width { get { return hi - lo; } }
        public bool Narrow { get { return !clamped && Width < broad; } }
        public bool BelowFloorPC { get { return !clamped && Width < floorPC; } }
        public bool BelowFloorMobile { get { return !clamped && Width < floorMobile; } }
        public double Ratio { get { return clamped ? 10.0 : Width / broad; } }

        public string Show()
        {
            string w;
            if (name == "angle") w = Width.ToString("0.0#", CultureInfo.InvariantCulture) + "deg";
            else if (name == "power") w = (Width * 100).ToString("0.0#", CultureInfo.InvariantCulture) + "%";
            else if (name == "window" || name == "burn") w = Width.ToString("0.0##", CultureInfo.InvariantCulture) + "s";
            else w = Width.ToString("0.0##", CultureInfo.InvariantCulture) + "u";
            return name + " " + w + (clamped ? "(edge)" : "") + (BelowFloorPC ? "!!" : BelowFloorMobile ? "!m" : Narrow ? "*" : "");
        }
    }

    public class Report
    {
        public StageTools.Solution sol;
        public FlightState flight;
        public int stars;
        public List<Dim> dims = new List<Dim>();

        public int Narrow { get { int n = 0; foreach (Dim d in dims) if (d.Narrow) n++; return n; } }
        public bool FloorPC { get { foreach (Dim d in dims) if (d.BelowFloorPC) return false; return true; } }
        public bool FloorMobile { get { foreach (Dim d in dims) if (d.BelowFloorMobile) return false; return true; } }
        public double MinRatio { get { double m = 10.0; foreach (Dim d in dims) m = Math.Min(m, d.Ratio); return m; } }

        public string Widths()
        {
            var parts = new List<string>();
            foreach (Dim d in dims) parts.Add(d.Show());
            return string.Join(" | ", parts.ToArray());
        }

        public bool BetterThan(Report o)
        {
            if (o == null) return true;
            if (FloorPC != o.FloorPC) return FloorPC;
            if (FloorMobile != o.FloorMobile) return FloorMobile;
            if (Narrow != o.Narrow) return Narrow < o.Narrow;
            return MinRatio > o.MinRatio;
        }
    }

    // ------------------------------------------------------------------ flights

    public static StageTools.Solution Clone(StageTools.Solution s)
    {
        var c = new StageTools.Solution { launchTime = s.launchTime, angle = s.angle, power = s.power, burnTime = s.burnTime };
        c.anchors.AddRange(s.anchors);
        return c;
    }

    public static int Stars(StageDefinition st, StageTools.Solution s, out FlightState f)
    {
        f = StageTools.Fly(st, s, null, st.maxFlightTime);
        if (f.status != FlightStatus.Docked) return 0;
        bool[] met = new bool[st.objectives.Count];
        return MissionRules.CountStars(st, f, 1, s.anchors.Count, met);
    }

    /// <summary>Stars needed for "success" (1 = dock).</summary>
    public static bool Ok(StageDefinition st, StageTools.Solution s, int needStars)
    {
        FlightState f;
        return Stars(st, s, out f) >= needStars;
    }

    // ------------------------------------------------------------------ inputs

    private static int InputCount(StageTools.Solution s, StageDefinition st)
    {
        return 2 + (st.timingWindow ? 1 : 0) + (s.burnTime >= 0f ? 1 : 0) + 2 * s.anchors.Count;
    }

    private static string InputName(StageTools.Solution s, StageDefinition st, int k)
    {
        if (k == 0) return "angle";
        if (k == 1) return "power";
        k -= 2;
        if (st.timingWindow) { if (k == 0) return "window"; k--; }
        if (s.burnTime >= 0f) { if (k == 0) return "burn"; k--; }
        return "anchor" + (k / 2) + (k % 2 == 0 ? ".x" : ".y");
    }

    private static double Get(StageTools.Solution s, string name)
    {
        switch (name)
        {
            case "angle": return s.angle;
            case "power": return s.power;
            case "window": return s.launchTime;
            case "burn": return s.burnTime;
        }
        int i = name[6] - '0';
        return name.EndsWith(".x") ? s.anchors[i].x : s.anchors[i].y;
    }

    private static void Set(StageTools.Solution s, string name, double v)
    {
        switch (name)
        {
            case "angle": s.angle = (float)v; return;
            case "power": s.power = (float)v; return;
            case "window": s.launchTime = v; return;
            case "burn": s.burnTime = (float)v; return;
        }
        int i = name[6] - '0';
        Vector2 a = s.anchors[i];
        s.anchors[i] = name.EndsWith(".x") ? new Vector2((float)v, a.y) : new Vector2(a.x, (float)v);
    }

    private static void Range(StageDefinition st, StageTools.Solution s, string name, out double lo, out double hi, out double step)
    {
        double v = Get(s, name);
        switch (name)
        {
            case "angle": lo = v - 30; hi = v + 30; step = 0.05; return;
            case "power": lo = 0; hi = 1; step = 0.002; return;
            case "window": lo = 0; hi = st.windowMax; step = 0.004; return;
            case "burn": lo = 0; hi = st.previewSeconds; step = 0.01; return;
        }
        lo = v - 2; hi = v + 2; step = 0.02;
    }

    /// <summary>Contiguous interval of the input around its current value where the plan still succeeds.</summary>
    public static Dim Measure(StageDefinition st, StageTools.Solution s, string name, int needStars)
    {
        double lo, hi, step;
        Range(st, s, name, out lo, out hi, out step);
        double v0 = Get(s, name), a = v0, b = v0;
        bool touchLo = false, touchHi = false;
        StageTools.Solution t = Clone(s);
        for (double v = v0 - step; ; v -= step)
        {
            if (v < lo - 1e-9) { touchLo = true; a = lo; break; }
            Set(t, name, v);
            if (!Ok(st, t, needStars)) break;
            a = v;
        }
        for (double v = v0 + step; ; v += step)
        {
            if (v > hi + 1e-9) { touchHi = true; b = hi; break; }
            Set(t, name, v);
            if (!Ok(st, t, needStars)) break;
            b = v;
        }
        var d = new Dim { name = name, lo = a, hi = b, clamped = name == "power" && (touchLo || touchHi) };
        switch (name)
        {
            case "angle": d.floorPC = FloorAnglePC; d.floorMobile = FloorAngleMobile; d.broad = BroadAngle; break;
            case "power": d.floorPC = FloorPowerPC; d.floorMobile = FloorPowerMobile; d.broad = BroadPower; break;
            case "window": d.floorPC = d.floorMobile = FloorWindow; d.broad = BroadWindow; break;
            case "burn": d.floorPC = d.floorMobile = FloorBurn; d.broad = BroadBurn; break;
            default: d.floorPC = d.floorMobile = FloorAnchor; d.broad = BroadAnchor; break;
        }
        return d;
    }

    /// <summary>Move every input to the middle of its own success interval (power to the slider end it touches).</summary>
    public static void Center(StageDefinition st, StageTools.Solution s, int needStars, int passes)
    {
        int n = InputCount(s, st);
        for (int p = 0; p < passes; p++)
        {
            for (int k = 0; k < n; k++)
            {
                string name = InputName(s, st, k);
                Dim d = Measure(st, s, name, needStars);
                double target = d.clamped ? (d.hi >= 1.0 - 1e-9 ? 1.0 : 0.0) : 0.5 * (d.lo + d.hi);
                double old = Get(s, name);
                Set(s, name, target);
                if (!Ok(st, s, needStars)) Set(s, name, old);
            }
        }
    }

    public static Report Evaluate(StageDefinition st, StageTools.Solution s, int needStars)
    {
        var r = new Report { sol = s };
        r.stars = Stars(st, s, out r.flight);
        int n = InputCount(s, st);
        for (int k = 0; k < n; k++)
        {
            r.dims.Add(Measure(st, s, InputName(s, st, k), needStars));
        }
        // An anchor counts once: the narrower of its two axes.
        for (int i = r.dims.Count - 1; i > 0; i--)
        {
            if (r.dims[i].name.EndsWith(".y") && r.dims[i - 1].name.EndsWith(".x"))
            {
                Dim x = r.dims[i - 1], y = r.dims[i];
                Dim keep = x.Width <= y.Width ? x : y;
                keep.name = x.name.Substring(0, x.name.Length - 2);
                r.dims.RemoveAt(i);
                r.dims[i - 1] = keep;
            }
        }
        return r;
    }

    // ------------------------------------------------------------------ seeds

    public static List<StageTools.Solution> RandomSuccesses(StageDefinition st, int needStars, int maxSamples, int wanted, int seed, out int samples, out List<StageTools.Solution> docks)
    {
        var rng = new System.Random(seed);
        var found = new List<StageTools.Solution>();
        docks = new List<StageTools.Solution>();
        samples = 0;
        while (samples < maxSamples && found.Count < wanted)
        {
            samples++;
            var sol = new StageTools.Solution
            {
                launchTime = st.timingWindow ? rng.NextDouble() * st.windowMax : 0.0,
                angle = (float)(rng.NextDouble() * 360.0),
                power = (float)rng.NextDouble()
            };
            if (st.burns > 0 && rng.NextDouble() < 0.85) sol.burnTime = (float)(rng.NextDouble() * st.previewSeconds);
            int anchorCount = st.anchors > 0 ? rng.Next(0, Math.Min(st.anchors, 2) + 1) : 0;
            for (int i = 0; i < anchorCount; i++)
            {
                sol.anchors.Add(new Vector2((float)(st.viewMin.x + rng.NextDouble() * (st.viewMax.x - st.viewMin.x)),
                                            (float)(st.viewMin.y + rng.NextDouble() * (st.viewMax.y - st.viewMin.y))));
            }
            FlightState f;
            int stars = Stars(st, sol, out f);
            if (stars >= 1) docks.Add(sol);
            if (stars >= needStars) found.Add(sol);
        }
        return found;
    }

    public static Report Best(StageDefinition st, List<StageTools.Solution> seeds, int needStars, int maxSeeds)
    {
        Report best = null;
        int used = 0;
        foreach (StageTools.Solution seed in seeds)
        {
            if (used >= maxSeeds) break;
            if (!Ok(st, seed, needStars)) continue;
            used++;
            // Measure the seed as it is and re-centred: centring one input can shrink another's
            // interval, so the centred point is not always the wider one.
            Report raw = Evaluate(st, Clone(seed), needStars);
            if (raw.BetterThan(best)) best = raw;
            StageTools.Solution s = Clone(seed);
            Center(st, s, needStars, 2);
            Report r = Evaluate(st, s, needStars);
            if (r.BetterThan(best)) best = r;
        }
        return best;
    }


    // ------------------------------------------------------------------ local search seeds (rare solutions)

    private static StageTools.Solution RandomPlan(StageDefinition st, System.Random rng)
    {
        var sol = new StageTools.Solution
        {
            launchTime = st.timingWindow ? rng.NextDouble() * st.windowMax : 0.0,
            angle = (float)(rng.NextDouble() * 360.0),
            power = (float)rng.NextDouble()
        };
        if (st.burns > 0 && rng.NextDouble() < 0.85) sol.burnTime = (float)(rng.NextDouble() * st.previewSeconds);
        int anchorCount = st.anchors > 0 ? rng.Next(0, Math.Min(st.anchors, 2) + 1) : 0;
        for (int i = 0; i < anchorCount; i++)
        {
            sol.anchors.Add(new Vector2((float)(st.viewMin.x + rng.NextDouble() * (st.viewMax.x - st.viewMin.x)),
                                        (float)(st.viewMin.y + rng.NextDouble() * (st.viewMax.y - st.viewMin.y))));
        }
        return sol;
    }

    /// <summary>0 when the plan earns needStars; otherwise how far it is from doing so (station miss + missed beacons).</summary>
    public static double Miss(StageDefinition st, StageTools.Solution sol, int needStars)
    {
        var anchors = new List<BodyDef>();
        foreach (Vector2 a in sol.anchors) anchors.Add(st.MakeAnchor(a));
        SimWorld w = st.BuildWorld(anchors);
        var plan = new FlightPlan
        {
            launchTime = sol.launchTime, angleDeg = sol.angle, speed = st.launch.SpeedFor(sol.power),
            burnTime = sol.burnTime, burnDeltaV = st.burnDeltaV
        };
        FlightState s = FlightSim.Launch(w, st.launch.position, plan);
        double station = double.MaxValue;
        double[] beacon = new double[st.beacons.Count];
        for (int i = 0; i < beacon.Length; i++) beacon[i] = double.MaxValue;
        while (s.status == FlightStatus.Flying)
        {
            FlightSim.Step(w, ref s, plan);
            w.Evaluate(s.time);
            station = Math.Min(station, (s.position - w.StationPosition).magnitude);
            for (int i = 0; i < beacon.Length; i++) beacon[i] = Math.Min(beacon[i], (s.position - st.beacons[i].position).magnitude);
        }
        double miss = 0;
        if (s.status == FlightStatus.Docked)
        {
            bool[] met = new bool[st.objectives.Count];
            int stars = MissionRules.CountStars(st, s, 1, sol.anchors.Count, met);
            if (stars >= needStars) return 0;
            miss += 0.3;
        }
        else
        {
            miss += Math.Max(0.05, station - st.station.radius);
            if (s.status == FlightStatus.TooFast) miss += 0.2 + (s.arrivalSpeed - st.station.maxDockSpeed);
        }
        if (needStars >= 2)
        {
            for (int i = 0; i < beacon.Length; i++)
            {
                if ((s.beacons & (1u << i)) == 0) miss += Math.Max(0.05, beacon[i] - st.beacons[i].radius);
            }
        }
        return miss;
    }

    /// <summary>Stochastic local search on Miss(): finds rare solutions that pure random sampling misses.</summary>
    public static List<StageTools.Solution> SearchSeeds(StageDefinition st, int needStars, int restarts, int iters, int seed, int wanted)
    {
        var rng = new System.Random(seed);
        var found = new List<StageTools.Solution>();
        for (int r = 0; r < restarts && found.Count < wanted; r++)
        {
            StageTools.Solution s = RandomPlan(st, rng);
            double score = Miss(st, s, needStars);
            for (int it = 0; it < iters && score > 0; it++)
            {
                double k = 1.0 - 0.85 * it / iters;
                StageTools.Solution c = Clone(s);
                c.angle = (float)(((c.angle + (rng.NextDouble() * 2 - 1) * 12.0 * k) % 360.0 + 360.0) % 360.0);
                c.power = (float)Math.Min(1.0, Math.Max(0.0, c.power + (rng.NextDouble() * 2 - 1) * 0.12 * k));
                if (st.timingWindow) c.launchTime = Math.Min(st.windowMax, Math.Max(0.0, c.launchTime + (rng.NextDouble() * 2 - 1) * 0.5 * k));
                if (c.burnTime >= 0f) c.burnTime = (float)Math.Min(st.previewSeconds, Math.Max(0.0, c.burnTime + (rng.NextDouble() * 2 - 1) * 0.8 * k));
                for (int i = 0; i < c.anchors.Count; i++)
                {
                    c.anchors[i] += new Vector2((float)((rng.NextDouble() * 2 - 1) * 1.0 * k), (float)((rng.NextDouble() * 2 - 1) * 1.0 * k));
                }
                double sc = Miss(st, c, needStars);
                if (sc <= score)
                {
                    s = c;
                    score = sc;
                }
            }
            if (score == 0) found.Add(s);
        }
        return found;
    }

    // ------------------------------------------------------------------ intents (rule 4)

    public class PathFacts
    {
        public float[] minDist;
        public float[] burnDist;
        public int jumps;
    }

    public static PathFacts Facts(StageDefinition st, StageTools.Solution sol)
    {
        var anchors = new List<BodyDef>();
        foreach (Vector2 a in sol.anchors) anchors.Add(st.MakeAnchor(a));
        SimWorld w = st.BuildWorld(anchors);
        var plan = new FlightPlan
        {
            launchTime = sol.launchTime, angleDeg = sol.angle, speed = st.launch.SpeedFor(sol.power),
            burnTime = sol.burnTime, burnDeltaV = st.burnDeltaV
        };
        FlightState s = FlightSim.Launch(w, st.launch.position, plan);
        int n = w.BodyCount;
        var facts = new PathFacts { minDist = new float[n] };
        for (int i = 0; i < n; i++) facts.minDist[i] = float.MaxValue;
        while (s.status == FlightStatus.Flying)
        {
            bool burnedBefore = s.burned;
            FlightSim.Step(w, ref s, plan);
            w.Evaluate(s.time);
            for (int i = 0; i < n; i++)
            {
                float d = (s.position - w.BodyPosition(i)).magnitude;
                if (d < facts.minDist[i]) facts.minDist[i] = d;
            }
            if (!burnedBefore && s.burned)
            {
                facts.burnDist = new float[n];
                for (int i = 0; i < n; i++) facts.burnDist[i] = (s.position - w.BodyPosition(i)).magnitude;
            }
        }
        facts.jumps = s.wormholeJumps;
        return facts;
    }

    public static bool Follows(StageDefinition st, PathFacts f, IntentEvent e)
    {
        int idx = st.bodies.FindIndex(b => b.name == e.body);
        switch (e.kind)
        {
            case IntentKind.PassNear: return idx >= 0 && f.minDist[idx] <= e.distance;
            case IntentKind.BurnNear: return idx >= 0 && f.burnDist != null && f.burnDist[idx] <= e.distance;
            default: return f.jumps > 0;
        }
    }

    public static bool FollowsAll(StageDefinition st, StageTools.Solution sol)
    {
        PathFacts f = Facts(st, sol);
        foreach (IntentEvent e in st.intents) if (!Follows(st, f, e)) return false;
        return true;
    }

    // ------------------------------------------------------------------ the check

    public static int Check(StageDefinition st, List<StageTools.Solution> refs, int maxSamples, bool verbose)
    {
        if (st.isSandbox) return 0;
        int problems = 0;
        int full = st.objectives.Count;
        int samples;
        List<StageTools.Solution> docks;
        List<StageTools.Solution> seeds1 = RandomSuccesses(st, 1, maxSamples, 24, 7, out samples, out docks);
        var all1 = new List<StageTools.Solution>();
        if (refs != null) all1.AddRange(refs);
        all1.AddRange(seeds1);
        if (seeds1.Count < 8) all1.AddRange(SearchSeeds(st, 1, 40, 160, 3, 8));

        // Rule 1 + 2 on the widest docking solution.
        Report r1 = Best(st, all1, 1, 8);
        if (r1 == null)
        {
            Console.WriteLine("   rule1  FAIL no docking solution found (" + samples + " random plans)");
            return 1;
        }
        bool learning = !st.isHard;
        bool ok1 = r1.FloorPC && (!learning || r1.Narrow <= MaxNarrowLearning);
        Console.WriteLine("   rule1  " + (ok1 ? "OK  " : "FAIL") + " " + r1.Widths() + "   narrow " + r1.Narrow +
                          (r1.FloorMobile ? "" : "  [mobile floor: FAIL]"));
        Console.WriteLine("          widest: " + r1.sol + "  t=" + r1.flight.FlightTime.ToString("0.00") + " v=" + r1.flight.arrivalSpeed.ToString("0.00") + " stars=" + r1.stars);
        if (!ok1) problems++;

        // Rule 5: the full-star route.
        bool hasTries = st.objectives.Exists(o => !o.IsSkillBased);
        Report r5 = null;
        if (st.isHard && hasTries)
        {
            Console.WriteLine("   rule5  FAIL hard stage uses a 'within N tries' star");
            problems++;
        }
        var all5 = new List<StageTools.Solution>();
        if (refs != null) all5.AddRange(refs);
        foreach (StageTools.Solution s in docks) all5.Add(s);
        if (r1.stars >= full) all5.Insert(0, r1.sol);
        int samples5;
        List<StageTools.Solution> docks5;
        List<StageTools.Solution> seeds5 = RandomSuccesses(st, full, maxSamples, 12, 11, out samples5, out docks5);
        all5.AddRange(seeds5);
        if (seeds5.Count < 6) all5.AddRange(SearchSeeds(st, full, 40, 160, 5, 6));
        r5 = Best(st, all5, full, 6);
        if (r5 == null)
        {
            Console.WriteLine("   rule5  FAIL no " + full + "-star solution found");
            problems++;
        }
        else
        {
            bool ok5 = r5.FloorPC && (!learning || r5.Narrow <= MaxNarrowLearning);
            Console.WriteLine("   rule5  " + (ok5 ? "OK  " : "FAIL") + " " + full + "-star route: " + r5.Widths() + "   narrow " + r5.Narrow +
                              (r5.FloorMobile ? "" : "  [mobile floor: FAIL]"));
            Console.WriteLine("          widest: " + r5.sol + "  t=" + r5.flight.FlightTime.ToString("0.00") + " v=" + r5.flight.arrivalSpeed.ToString("0.00"));
            if (!ok5) problems++;
        }

        // Rule 2: the dock of the route the stage is designed around (the full-star route) is inside the predicted path.
        float flight = r5 != null ? r5.flight.FlightTime : r1.flight.FlightTime;
        bool ok2 = st.previewSeconds >= flight + PreviewMargin;
        Console.WriteLine("   rule2  " + (ok2 ? "OK  " : "FAIL") + " preview " + st.previewSeconds.ToString("0.0#") + "s, " + (r5 != null ? full + "-star" : "dock") +
                          " route flight " + flight.ToString("0.00") + "s (needs >= " + (flight + PreviewMargin).ToString("0.00") + ")" +
                          (r1.flight.FlightTime > st.previewSeconds ? "  [note: widest dock route " + r1.flight.FlightTime.ToString("0.0") + "s]" : ""));
        if (!ok2) problems++;

        // Rule 4: intents on the widest route and on random docking plans.
        if (st.intents.Count > 0)
        {
            bool onBest = FollowsAll(st, r1.sol) && (r5 == null || FollowsAll(st, r5.sol));
            int follow = 0;
            foreach (StageTools.Solution s in docks) if (FollowsAll(st, s)) follow++;
            double share = docks.Count > 0 ? (double)follow / docks.Count : 1.0;
            bool ok4 = onBest && (docks.Count < 8 || share >= IntentShare);
            var names = new List<string>();
            foreach (IntentEvent e in st.intents) names.Add(e.ToString());
            Console.WriteLine("   rule4  " + (ok4 ? "OK  " : "FAIL") + " [" + string.Join(", ", names.ToArray()) + "] widest route " + (onBest ? "follows" : "DOES NOT follow") +
                              ", random docks " + follow + "/" + docks.Count + " follow");
            if (!ok4) problems++;
        }
        if (verbose)
        {
            Console.WriteLine("          (" + samples + " random plans, " + docks.Count + " dock)");
        }
        return problems;
    }
}
