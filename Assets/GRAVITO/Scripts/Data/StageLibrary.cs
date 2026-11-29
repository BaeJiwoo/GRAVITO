using System;
using System.Collections.Generic;
using Gravito.Sim;
using UnityEngine;

namespace Gravito
{
    /// <summary>
    /// Campaign stages (vertical slice) and the sandbox. Every stage's solvability is checked by the
    /// headless runner (Tools/simtest/run.sh verify) using the same simulator code as the game.
    ///
    /// Chapter 1 inertia, 2 gravity, 3 orbit, 4 swing-by, 5 deep burn + hard combinations.
    /// Coordinates: view is x ∈ [-4.5, 4.5], y ∈ [-8, 8]; angles in degrees, counter-clockwise from +X.
    /// </summary>
    public static class StageLibrary
    {
        public const string SandboxId = "sandbox";

        private static List<StageDefinition> cache;

        public static List<StageDefinition> Campaign()
        {
            if (cache == null)
            {
                cache = new List<StageDefinition>
                {
                    Stage1_1(),
                    Stage2_1(),
                    Stage3_1(),
                    Stage4_1(),
                    Stage5_1(),
                    Stage5_H1(),
                    Stage5_H2()
                };
            }
            return cache;
        }

        public static int Count
        {
            get { return Campaign().Count; }
        }

        public static StageDefinition Get(int index)
        {
            List<StageDefinition> list = Campaign();
            return list[Math.Max(0, Math.Min(list.Count - 1, index))];
        }

        public static int IndexOf(string id)
        {
            List<StageDefinition> list = Campaign();
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].id == id)
                {
                    return i;
                }
            }
            return -1;
        }

        public static StageDefinition Get(string id)
        {
            if (id == SandboxId)
            {
                return Sandbox();
            }
            int i = IndexOf(id);
            return i >= 0 ? Get(i) : null;
        }

        public static string ChapterName(int chapter)
        {
            switch (chapter)
            {
                case 1: return "관성 · INERTIA";
                case 2: return "중력 · GRAVITY";
                case 3: return "궤도 · ORBIT";
                case 4: return "스윙바이 · SWING-BY";
                case 5: return "종합 · MASTERY";
                default: return "실험실 · SANDBOX";
            }
        }

        // ------------------------------------------------------------------ helpers

        private static BodyDef Rock(float x, float y, float r)
        {
            return new BodyDef { name = "Asteroid", kind = BodyKind.Asteroid, mu = 0f, radius = r, motion = BodyMotion.At(x, y) };
        }

        /// <summary>A row of asteroids across the view with a gap centered at <paramref name="gapX"/>.</summary>
        private static void AsteroidRow(List<BodyDef> bodies, float y, float gapX, float gapHalfWidth, int seed)
        {
            float x = -4.4f;
            int i = 0;
            while (x <= 4.4f)
            {
                // Deterministic pseudo-random size and jitter.
                float h = Hash(seed * 31 + i);
                float r = 0.3f + 0.14f * h;
                float jitter = (Hash(seed * 17 + i * 7) - 0.5f) * 0.4f;
                if (Math.Abs(x - gapX) - r >= gapHalfWidth)
                {
                    bodies.Add(Rock(x, y + jitter, r));
                }
                x += 0.95f + 0.1f * Hash(seed * 13 + i * 3);
                i++;
            }
        }

        private static float Hash(int n)
        {
            unchecked
            {
                uint h = (uint)n * 2654435761u;
                h ^= h >> 15;
                h *= 2246822519u;
                h ^= h >> 13;
                return (h & 0xFFFF) / 65535f;
            }
        }

        private static BeaconDef Beacon(float x, float y)
        {
            return new BeaconDef { position = new Vector2(x, y) };
        }

        // ------------------------------------------------------------------ chapter 1: inertia

        private static StageDefinition Stage1_1()
        {
            StageDefinition d = new StageDefinition
            {
                id = "1-1",
                chapter = 1,
                code = "1-1",
                title = "FIRST LIGHT",
                concept = "관성",
                lesson = "우주에는 공기도, 마찰도 없습니다.\n한 번 밀린 탐사선은 그 방향 그대로, 같은 속도로 멈추지 않고 날아갑니다.",
                hint = "발사대 주변을 끌어 방향과 세기를 정하고 LAUNCH",
                launch = new LaunchDef { position = new Vector2(-3f, -6.6f), minSpeed = 0.6f, maxSpeed = 4.5f, defaultAngleDeg = 90f, defaultPower = 0.4f },
                station = new StationDef { motion = BodyMotion.At(2.6f, 6.4f), radius = 0.6f },
                previewSeconds = 12f,
                maxFlightTime = 30f
            };
            // The pad-station line crosses y = -0.8 at x = -0.50 and y = 3.2 at x = 1.22.
            AsteroidRow(d.bodies, -0.8f, -0.50f, 0.55f, 1);
            AsteroidRow(d.bodies, 3.2f, 1.22f, 0.55f, 2);
            d.beacons.Add(Beacon(-1.6f, -3.35f));
            d.beacons.Add(Beacon(0.36f, 1.2f));
            d.objectives.Add(Objective.Dock());
            d.objectives.Add(Objective.AllBeacons());
            d.objectives.Add(Objective.MaxFlightTime(4f));
            return d;
        }

        // ------------------------------------------------------------------ chapter 2: gravity

        private static StageDefinition Stage2_1()
        {
            StageDefinition d = new StageDefinition
            {
                id = "2-1",
                chapter = 2,
                code = "2-1",
                title = "GRAVITY ANCHOR",
                concept = "중력 (역제곱)",
                lesson = "질량은 주변 공간을 휘게 하고, 지나가는 것을 끌어당깁니다.\n가까울수록 훨씬 세집니다 — 거리가 절반이면 힘은 4배.",
                hint = "ANCHOR를 놓고 끌어 보세요. 경로에 가까울수록 크게 휩니다",
                launch = new LaunchDef { position = new Vector2(0f, -6.6f), minSpeed = 0.6f, maxSpeed = 4f, defaultAngleDeg = 90f, defaultPower = 0.45f },
                station = new StationDef { motion = BodyMotion.At(0f, 6.4f), radius = 0.6f },
                // Rule 2: the widest 3-star route flies 11.7 s, so the preview shows 13 s.
                previewSeconds = 13f,
                maxFlightTime = 30f,
                anchors = 1,
                anchorMu = 7f
            };
            // A rock cluster hides the station from the pad (the only straight line, x = 0, is blocked).
            d.bodies.Add(Rock(0f, 0.6f, 0.7f));
            d.bodies.Add(Rock(-1.1f, 0.2f, 0.5f));
            d.bodies.Add(Rock(1.05f, 0.9f, 0.55f));
            d.bodies.Add(Rock(-0.4f, 1.6f, 0.45f));
            d.bodies.Add(Rock(0.55f, -0.35f, 0.4f));
            d.beacons.Add(Beacon(2.6f, 2.4f));
            d.objectives.Add(Objective.Dock());
            d.objectives.Add(Objective.AllBeacons());
            d.objectives.Add(Objective.MaxAttempts(3));
            return d;
        }

        // ------------------------------------------------------------------ chapter 3: orbit

        private static StageDefinition Stage3_1()
        {
            StageDefinition d = new StageDefinition
            {
                id = "3-1",
                chapter = 3,
                code = "3-1",
                title = "FIRST ORBIT",
                concept = "궤도와 탈출",
                lesson = "너무 느리면 떨어지고, 너무 빠르면 멀어집니다. 옆으로 '딱 맞는 속도'면 영원히 돕니다.\n궤도는 닫힌 길 — 벗어나려면 분사(BURN)가 필요합니다.",
                hint = "옆으로 쏴서 궤도를 만들고, BURN 노드를 경로 위에 놓아 탈출하세요",
                // Max 2.1 u/s keeps every launch bound (apoapsis <= 5.6) so the station needs the burn.
                launch = new LaunchDef { position = new Vector2(0f, -2f), minSpeed = 0.5f, maxSpeed = 2.1f, defaultAngleDeg = 60f, defaultPower = 0.4f, aimRadius = 2.2f },
                station = new StationDef { motion = BodyMotion.At(3.2f, 6.6f), radius = 0.6f },
                previewSeconds = 14f,
                maxFlightTime = 30f,
                burns = 1,
                burnDeltaV = 1.1f
            };
            d.bodies.Add(new BodyDef { name = "Terra", kind = BodyKind.Planet, mu = 10f, radius = 0.85f, motion = BodyMotion.At(0f, 0.5f) });
            // Beacons on the circular orbit (r = 2.5 around the planet).
            d.beacons.Add(Beacon(-2.5f, 0.5f));
            d.beacons.Add(Beacon(0f, 3f));
            d.beacons.Add(Beacon(2.5f, 0.5f));
            d.objectives.Add(Objective.Dock());
            d.objectives.Add(Objective.AllBeacons());
            d.objectives.Add(Objective.MaxAttempts(3));
            return d;
        }

        // ------------------------------------------------------------------ chapter 4: swing-by

        private static StageDefinition Stage4_1()
        {
            StageDefinition d = new StageDefinition
            {
                id = "4-1",
                chapter = 4,
                code = "4-1",
                title = "SLINGSHOT",
                concept = "스윙바이 (중력 도움)",
                lesson = "발사 힘만으로는 별의 중력을 벗어날 수 없습니다.\n움직이는 행성의 '뒤'를 스쳐 지나가면, 행성이 탐사선을 끌고 가며 속도를 얹어 줍니다.",
                hint = "WINDOW로 발사 시점(행성 위치)을 고르고, 행성 뒤를 지나가게 쏘세요",
                launch = new LaunchDef { position = new Vector2(0f, -4.6f), minSpeed = 2f, maxSpeed = 5.6f, defaultAngleDeg = 90f, defaultPower = 0.5f, aimRadius = 2.6f },
                // Rule 1b: a larger station and beacon leave at most one narrow input (WINDOW ~0.14 s).
                station = new StationDef { motion = BodyMotion.At(2.8f, 6.6f), radius = 0.8f },
                previewSeconds = 8f,
                maxFlightTime = 30f,
                timingWindow = true,
                windowMax = 6.57f
            };
            d.bodies.Add(new BodyDef { name = "Sol", kind = BodyKind.Star, mu = 36f, radius = 0.9f, motion = BodyMotion.At(0f, -3f) });
            // Circular orbit speed sqrt(36 / 3.4) = 3.25 -> period 6.57 s.
            d.bodies.Add(new BodyDef { name = "Ares", kind = BodyKind.Planet, mu = 7f, radius = 0.45f, motion = BodyMotion.OrbitBody(0, 3.4f, 6.57f, 0f) });
            d.beacons.Add(new BeaconDef { position = new Vector2(3.75f, 2.4f), radius = 0.42f });
            d.objectives.Add(Objective.Dock());
            d.objectives.Add(Objective.AllBeacons());
            d.objectives.Add(Objective.MaxAttempts(3));
            // Swing-by: 98 % of random docks pass within 2.5 of the planet.
            d.intents.Add(IntentEvent.PassNear("Ares", 2.5f));
            return d;
        }

        // ------------------------------------------------------------------ chapter 5: deep burn + hard

        private static StageDefinition Stage5_1()
        {
            // Pad and station are on the same side of the star: the probe falls in, U-turns around it and
            // must climb higher than it started. Max launch energy reaches r <= 8 from the star; the station
            // is at r = 11. A 0.5 burn far out is not enough, the same burn at periapsis (v ~ 6.5) is.
            StageDefinition d = new StageDefinition
            {
                id = "5-1",
                chapter = 5,
                code = "5-1",
                title = "DEEP BURN",
                concept = "오베르트 효과",
                lesson = "같은 분사라도 빠르게 움직일 때 — 별에 가장 가까이 붙었을 때 — 하면 훨씬 큰 에너지를 얻습니다.\n멀리서 분사하면 같은 연료로도 높이 올라가지 못합니다.",
                hint = "별을 스쳐 가는 경로를 만들고, BURN 노드를 여러 위치에 놓아 비교해 보세요",
                launch = new LaunchDef { position = new Vector2(-1f, 1.5f), minSpeed = 0.2f, maxSpeed = 1.6f, defaultAngleDeg = 30f, defaultPower = 0.5f, aimRadius = 2.2f },
                station = new StationDef { motion = BodyMotion.At(-1.8f, 7f), radius = 0.8f },
                // Rule 2: flights end at 14 s and the preview shows 14.5 s, so every result is visible.
                // (Without the cap, routes that circle the star twice and burn late were the widest
                // solutions — they hide the result and skip the Oberth burn.)
                previewSeconds = 14.5f,
                maxFlightTime = 14f,
                burns = 1,
                burnDeltaV = 0.35f
            };
            d.bodies.Add(new BodyDef { name = "Helios", kind = BodyKind.Star, mu = 30f, radius = 0.7f, motion = BodyMotion.At(0f, -5f) });
            d.beacons.Add(new BeaconDef { position = new Vector2(-3.45f, 0.5f), radius = 0.4f });
            d.objectives.Add(Objective.Dock());
            d.objectives.Add(Objective.AllBeacons());
            d.objectives.Add(Objective.MaxAttempts(3));
            // The Oberth burn: 95 % of random docks burn within 3.6 of the star (the pad is 6.6 away).
            d.intents.Add(IntentEvent.BurnNear("Helios", 3.6f));
            return d;
        }

        private static StageDefinition Stage5_H1()
        {
            // Swing-by alone cannot reach the station and neither can the burn alone: the probe passes
            // just behind the orbiting planet to escape the star, then burns to correct its course.
            // (Measured on the solutions: the burn happens 4-6 from the star, so it is a course
            // correction, not an Oberth burn.)
            StageDefinition d = new StageDefinition
            {
                id = "5-H1",
                chapter = 5,
                code = "5-H1",
                title = "GRAND TOUR",
                concept = "종합: 스윙바이 + 분사",
                lesson = "행성 하나의 도움도, 분사 한 번도 혼자서는 부족합니다. 둘을 합치세요.\n움직이는 행성 바로 뒤를 스치면 별을 벗어날 속도를 얻고, 분사로 정거장 쪽을 맞춥니다. 하얀 구멍은 다가오는 것을 밀어냅니다.",
                hint = "WINDOW로 Ares 바로 뒤를 스치게 하고, BURN으로 정거장 쪽을 맞추세요",
                isHard = true,
                launch = new LaunchDef { position = new Vector2(0.4f, -4.6f), minSpeed = 2f, maxSpeed = 4.5f, defaultAngleDeg = 90f, defaultPower = 0.5f, aimRadius = 2.6f },
                station = new StationDef { motion = BodyMotion.At(-3.2f, 6.8f), radius = 0.55f },
                // Rule 2: the whole route (about 3.3 s) and the dock are visible.
                previewSeconds = 4.5f,
                maxFlightTime = 30f,
                burns = 1,
                burnDeltaV = 0.7f,
                timingWindow = true,
                windowMax = 6.17f
            };
            d.bodies.Add(new BodyDef { name = "Sol", kind = BodyKind.Star, mu = 34f, radius = 0.8f, motion = BodyMotion.At(0.4f, -3f) });
            // Circular speed sqrt(34 / 3.2) = 3.26 -> period 6.17 s. (A heavier Ares widens the WINDOW a
            // little, 0.052 -> 0.06 s, but lets 0.02-0.03 % of plain launches dock without the burn.)
            d.bodies.Add(new BodyDef { name = "Ares", kind = BodyKind.Planet, mu = 6f, radius = 0.42f, motion = BodyMotion.OrbitBody(0, 3.2f, 6.17f, 0f) });
            d.bodies.Add(new BodyDef { name = "Void", kind = BodyKind.WhiteHole, mu = -5f, radius = 0.35f, motion = BodyMotion.At(-1.4f, 3.4f) });
            // Beacon radius 0.4: the beacon route keeps the full 0.052 s WINDOW of the docking route.
            d.beacons.Add(new BeaconDef { position = new Vector2(-0.45f, 3.65f), radius = 0.4f });
            d.objectives.Add(Objective.Dock());
            d.objectives.Add(Objective.AllBeacons());
            // Rule 5: a skill star, not "within N tries".
            d.objectives.Add(Objective.MaxFlightTime(3.6f));
            d.intents.Add(IntentEvent.PassNear("Ares", 1.6f));
            return d;
        }

        private static StageDefinition Stage5_H2()
        {
            // An asteroid belt seals the upper half: the only way up is the wormhole. The binary sits right
            // above the pad, between it and the lower mouth. A gentle sideways launch swings wide around the
            // pair (never closer than ~2.5 to either star, design rule 3) and rises slowly into the mouth;
            // the binary's phase (WINDOW) decides how much it bends. The probe keeps that slow speed through
            // the wormhole and docks below 1.6. Flights end at 12 s and the preview shows 12.5 s.
            StageDefinition d = new StageDefinition
            {
                id = "5-H2",
                chapter = 5,
                code = "5-H2",
                title = "BINARY",
                concept = "종합: 쌍성 + 웜홀",
                lesson = "서로를 도는 두 별이 발사대 위를 막고 있습니다. 소행성대 너머로는 웜홀만 통합니다 — 들어간 속도 그대로 반대편 입구로 나옵니다.\n정거장에는 천천히(1.6 이하) 도착해야 합니다.",
                hint = "약하게 옆으로 쏘면 쌍성 중력이 경로를 위로 휩니다. WINDOW로 쌍성 위치를 바꿔 웜홀을 맞추세요",
                isHard = true,
                launch = new LaunchDef { position = new Vector2(0f, -6.9f), minSpeed = 0.8f, maxSpeed = 3.6f, defaultAngleDeg = 90f, defaultPower = 0.5f, aimRadius = 2.6f },
                station = new StationDef { motion = BodyMotion.At(-1.6f, 6f), radius = 0.7f, maxDockSpeed = 1.6f },
                previewSeconds = 12.5f,
                maxFlightTime = 12f,
                anchors = 1,
                anchorMu = 5f,
                timingWindow = true,
                windowMax = 9f
            };
            d.bodies.Add(new BodyDef { name = "Castor", kind = BodyKind.Star, mu = 6f, radius = 0.42f, motion = BodyMotion.Orbit(new Vector2(0f, -3.2f), 0.6f, 9f, 0f) });
            d.bodies.Add(new BodyDef { name = "Pollux", kind = BodyKind.Star, mu = 6f, radius = 0.42f, motion = BodyMotion.Orbit(new Vector2(0f, -3.2f), 0.6f, 9f, 180f) });
            // Belt across y = 2.6, extended beyond the view so it cannot be flown around (gaps < probe).
            for (float x = -7.6f; x <= 7.7f; x += 0.78f)
            {
                float h = Hash((int)(x * 100f) + 911);
                d.bodies.Add(Rock(x, 2.6f + (h - 0.5f) * 0.12f, 0.36f + 0.06f * h));
            }
            d.wormholes.Add(new WormholeDef { a = new Vector2(-0.48f, 1.3f), b = new Vector2(3.2f, 5f), radius = 0.6f });
            d.beacons.Add(new BeaconDef { position = new Vector2(1f, 5.6f), radius = 0.3f });
            d.objectives.Add(Objective.Dock());
            d.objectives.Add(Objective.AllBeacons());
            d.objectives.Add(Objective.NoAnchor());
            d.intents.Add(IntentEvent.UseWormhole());
            return d;
        }

        // ------------------------------------------------------------------ sandbox

        public static StageDefinition Sandbox()
        {
            StageDefinition d = new StageDefinition
            {
                id = SandboxId,
                chapter = 0,
                code = "LAB",
                title = "SANDBOX",
                concept = "자유 실험",
                lesson = "제한 없는 실험실입니다. PULL(끌어당김)과 PUSH(밀어냄) 질량을 놓고, 세기를 바꾸고, 마음대로 쏴 보세요.",
                hint = "PULL / PUSH로 질량을 놓고 슬라이더로 세기를 바꾸세요",
                isSandbox = true,
                launch = new LaunchDef { position = new Vector2(0f, -6.4f), minSpeed = 0.5f, maxSpeed = 5f, defaultAngleDeg = 80f, defaultPower = 0.5f, aimRadius = 3f },
                station = new StationDef { motion = BodyMotion.At(2.6f, 6.2f), radius = 0.6f },
                previewSeconds = 15f,
                maxFlightTime = 40f,
                anchors = 8,
                anchorMu = 8f
            };
            d.bodies.Add(new BodyDef { name = "Terra", kind = BodyKind.Planet, mu = 10f, radius = 0.7f, motion = BodyMotion.At(-1.5f, 1.5f) });
            d.bodies.Add(new BodyDef { name = "Luna", kind = BodyKind.Moon, mu = 2f, radius = 0.3f, motion = BodyMotion.OrbitBody(0, 1.8f, 7f, 0f) });
            d.beacons.Add(Beacon(2.2f, 0.5f));
            d.beacons.Add(Beacon(-3f, 4.5f));
            d.objectives.Add(Objective.Dock());
            d.objectives.Add(Objective.AllBeacons());
            d.objectives.Add(Objective.NoAnchor());
            return d;
        }
    }
}
