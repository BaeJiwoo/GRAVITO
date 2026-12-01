using System;
using System.Collections.Generic;
using Gravito.Sim;
using UnityEngine;

namespace Gravito
{
    public enum ObjectiveType
    {
        /// <summary>Reach the station (always the first objective).</summary>
        Dock,
        AllBeacons,
        MaxFlightTime,
        MaxAttempts,
        NoBurn,
        NoAnchor,
        MaxDockSpeed
    }

    [Serializable]
    public class Objective
    {
        public ObjectiveType type;
        public float value;

        public Objective(ObjectiveType type, float value)
        {
            this.type = type;
            this.value = value;
        }

        public static Objective Dock() { return new Objective(ObjectiveType.Dock, 0f); }
        public static Objective AllBeacons() { return new Objective(ObjectiveType.AllBeacons, 0f); }
        public static Objective MaxFlightTime(float seconds) { return new Objective(ObjectiveType.MaxFlightTime, seconds); }
        public static Objective MaxAttempts(int tries) { return new Objective(ObjectiveType.MaxAttempts, tries); }
        public static Objective NoBurn() { return new Objective(ObjectiveType.NoBurn, 0f); }
        public static Objective NoAnchor() { return new Objective(ObjectiveType.NoAnchor, 0f); }
        public static Objective MaxDockSpeed(float speed) { return new Objective(ObjectiveType.MaxDockSpeed, speed); }

        /// <summary>True when the objective can be checked by simulation alone (not "within N tries").</summary>
        public bool IsSkillBased { get { return type != ObjectiveType.MaxAttempts; } }

        /// <summary>Short HUD label.</summary>
        public string Label
        {
            get
            {
                switch (type)
                {
                    case ObjectiveType.Dock: return "DOCK";
                    case ObjectiveType.AllBeacons: return "ALL BEACONS";
                    case ObjectiveType.MaxFlightTime: return "FLIGHT ≤ " + value.ToString("0.#") + "s";
                    case ObjectiveType.MaxAttempts: return "WITHIN " + ((int)value) + (value > 1f ? " TRIES" : " TRY");
                    case ObjectiveType.NoBurn: return "NO BURN";
                    case ObjectiveType.NoAnchor: return "NO ANCHOR";
                    case ObjectiveType.MaxDockSpeed: return "DOCK ≤ " + value.ToString("0.0#") + " u/s";
                    default: return type.ToString();
                }
            }
        }

        /// <summary>Korean description for the briefing card.</summary>
        public string Description
        {
            get
            {
                switch (type)
                {
                    case ObjectiveType.Dock: return "정거장에 도킹";
                    case ObjectiveType.AllBeacons: return "한 번의 비행으로 비콘 모두 수집";
                    case ObjectiveType.MaxFlightTime: return value.ToString("0.#") + "초 안에 도착";
                    case ObjectiveType.MaxAttempts: return ((int)value) + "번 이내 발사로 성공";
                    case ObjectiveType.NoBurn: return "분사 없이 성공";
                    case ObjectiveType.NoAnchor: return "앵커 없이 성공";
                    case ObjectiveType.MaxDockSpeed: return "도킹 속도 " + value.ToString("0.0#") + " 이하";
                    default: return type.ToString();
                }
            }
        }
    }

    /// <summary>All data for one mission. Pure data: also compiled by the headless test runner.</summary>
    /// <summary>What a stage's concept must make happen on a solution path (design rule 4).</summary>
    public enum IntentKind
    {
        /// <summary>The path passes within <c>distance</c> of the named body (swing-by).</summary>
        PassNear,
        /// <summary>The burn fires within <c>distance</c> of the named body (Oberth effect).</summary>
        BurnNear,
        /// <summary>The probe goes through a wormhole.</summary>
        UseWormhole
    }

    /// <summary>
    /// One intended event. Hints and briefings may only describe events listed here, and the
    /// verification tool checks that solution paths really contain them.
    /// </summary>
    [Serializable]
    public struct IntentEvent
    {
        public IntentKind kind;
        public string body;
        public float distance;

        public static IntentEvent PassNear(string body, float distance) { return new IntentEvent { kind = IntentKind.PassNear, body = body, distance = distance }; }
        public static IntentEvent BurnNear(string body, float distance) { return new IntentEvent { kind = IntentKind.BurnNear, body = body, distance = distance }; }
        public static IntentEvent UseWormhole() { return new IntentEvent { kind = IntentKind.UseWormhole, body = "", distance = 0f }; }

        public override string ToString()
        {
            switch (kind)
            {
                case IntentKind.PassNear: return "pass " + body + " <= " + distance.ToString("0.0#");
                case IntentKind.BurnNear: return "burn near " + body + " <= " + distance.ToString("0.0#");
                default: return "use wormhole";
            }
        }
    }

    /// <summary>Explicit loss boundaries, independent of the camera's framing.</summary>
    [Serializable]
    public sealed class FlightBounds
    {
        public Vector2 min;
        public Vector2 max;
    }

    [Serializable]
    public class StageDefinition
    {
        public string id = "sandbox";
        public int chapter;
        public string code = "S";
        public string title = "SANDBOX";

        /// <summary>Physics concept taught (Korean, short).</summary>
        public string concept = "";

        /// <summary>One or two lines shown on the briefing card (Korean).</summary>
        public string lesson = "";

        /// <summary>Short hint shown under the HUD while aiming (Korean).</summary>
        public string hint = "";

        public bool isSandbox;
        public bool isHard;

        public Vector2 viewMin = new Vector2(-4.5f, -8f);
        public Vector2 viewMax = new Vector2(4.5f, 8f);
        /// <summary>When omitted, use the original view bounds plus the simulation's 2.5-unit margin.</summary>
        public FlightBounds flightBounds;

        public LaunchDef launch = new LaunchDef();
        public List<BodyDef> bodies = new List<BodyDef>();
        public List<BeaconDef> beacons = new List<BeaconDef>();
        public List<WormholeDef> wormholes = new List<WormholeDef>();
        public StationDef station = new StationDef();

        /// <summary>Seconds of predicted path shown while aiming (difficulty lever).</summary>
        public float previewSeconds = 12f;

        public float maxFlightTime = 30f;

        [Header("Player tools")]
        public int anchors;
        public float anchorMu = 6f;
        public float anchorRadius = 0.22f;

        /// <summary>Maximum maneuver nodes. Campaign stages allow zero or one.</summary>
        public int burns;

        /// <summary>Total absolute velocity change available during a flight.</summary>
        public float deltaVBudget = float.MaxValue;

        /// <summary>Positive = boost along velocity, negative = brake.</summary>
        public float burnDeltaV = 1f;

        /// <summary>Launch window slider: choose the world time at launch (moving bodies).</summary>
        public bool timingWindow;

        public float windowMax = 10f;

        public List<Objective> objectives = new List<Objective>();

        /// <summary>Events the stage's concept must produce on solution paths (design rule 4).</summary>
        public List<IntentEvent> intents = new List<IntentEvent>();

        /// <summary>
        /// Area the camera should frame: launch pad, station, beacons, wormholes and bodies (including
        /// their orbits), plus a margin, clamped to the view bounds. Visual only — the simulation keeps
        /// using its own loss bounds.
        /// </summary>
        public void ContentBounds(float margin, out Vector2 min, out Vector2 max)
        {
            float x0 = launch.position.x, x1 = x0, y0 = launch.position.y, y1 = y0;
            Include(ref x0, ref x1, ref y0, ref y1, MotionCenter(station.motion), MotionReach(station.motion) + station.radius);
            for (int i = 0; i < beacons.Count; i++)
            {
                Include(ref x0, ref x1, ref y0, ref y1, beacons[i].position, beacons[i].radius);
            }
            for (int i = 0; i < wormholes.Count; i++)
            {
                Include(ref x0, ref x1, ref y0, ref y1, wormholes[i].a, wormholes[i].radius);
                Include(ref x0, ref x1, ref y0, ref y1, wormholes[i].b, wormholes[i].radius);
            }
            for (int i = 0; i < bodies.Count; i++)
            {
                // Strong attractors bend paths wide around them: frame some of that space too.
                float influence = bodies[i].mu > 0f ? 0.35f * (float)Math.Sqrt(bodies[i].mu) : 0f;
                Include(ref x0, ref x1, ref y0, ref y1, MotionCenter(bodies[i].motion),
                    MotionReach(bodies[i].motion) + Math.Max(bodies[i].radius, influence));
            }
            min = new Vector2(Math.Max(viewMin.x, x0 - margin), Math.Max(viewMin.y, y0 - margin));
            max = new Vector2(Math.Min(viewMax.x, x1 + margin), Math.Min(viewMax.y, y1 + margin));
        }

        private Vector2 MotionCenter(BodyMotion m)
        {
            if (!m.IsOrbit)
            {
                return m.position;
            }
            if (m.aroundBody && m.body >= 0 && m.body < bodies.Count)
            {
                return MotionCenter(bodies[m.body].motion);
            }
            return m.position;
        }

        private float MotionReach(BodyMotion m)
        {
            if (!m.IsOrbit)
            {
                return 0f;
            }
            float r = m.orbitRadius;
            if (m.aroundBody && m.body >= 0 && m.body < bodies.Count)
            {
                r += MotionReach(bodies[m.body].motion);
            }
            return r;
        }

        private static void Include(ref float x0, ref float x1, ref float y0, ref float y1, Vector2 c, float r)
        {
            x0 = Math.Min(x0, c.x - r);
            x1 = Math.Max(x1, c.x + r);
            y0 = Math.Min(y0, c.y - r);
            y1 = Math.Max(y1, c.y + r);
        }

        public SimWorld BuildWorld(IList<BodyDef> playerAnchors)
        {
            List<BodyDef> all = new List<BodyDef>(bodies.Count + (playerAnchors != null ? playerAnchors.Count : 0));
            all.AddRange(bodies);
            if (playerAnchors != null)
            {
                all.AddRange(playerAnchors);
            }
            Vector2 min = flightBounds == null ? viewMin : flightBounds.min;
            Vector2 max = flightBounds == null ? viewMax : flightBounds.max;
            SimWorld w = new SimWorld(all, beacons, wormholes, station, min, max);
            if (flightBounds != null) w.boundsMargin = 0f;
            w.maxBurns = burns;
            w.deltaVBudget = deltaVBudget;
            w.maxFlightTime = maxFlightTime;
            return w;
        }

        public BodyDef MakeAnchor(Vector2 position)
        {
            return new BodyDef
            {
                name = "Anchor",
                kind = BodyKind.Anchor,
                mu = anchorMu,
                radius = anchorRadius,
                motion = BodyMotion.At(position),
                playerPlaced = true
            };
        }
    }
}
