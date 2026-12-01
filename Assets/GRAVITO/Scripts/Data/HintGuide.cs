using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gravito
{
    /// <summary>Location for a hint ring. Named bodies and the dock track the visual world time.</summary>
    public struct HintRegion
    {
        public int bodyIndex;
        public bool station;
        public Vector2 position;
        public float radius;

        public HintRegion(Vector2 position, float radius, int bodyIndex = -1, bool station = false)
        {
            this.position = position;
            this.radius = radius;
            this.bodyIndex = bodyIndex;
            this.station = station;
        }
    }

    public static class HintGuide
    {
        public static bool ShouldHighlight(StageDefinition stage, int failures, int tier)
        {
            return !stage.isSandbox && tier < 3 && failures >= (stage.isHard ? 20 : 5);
        }

        public static int AwardStars(int earned, int tier)
        {
            return tier >= 3 ? Math.Min(2, earned) : earned;
        }

        public static string Message(StageDefinition stage, int tier)
        {
            if (tier >= 3) return "보라색은 정답 고스트입니다. 최대 ★2이며, RESET으로 조작값과 힌트를 초기화하면 다시 ★3에 도전할 수 있습니다.";
            var lines = new List<string>();
            foreach (IntentEvent intent in stage.intents)
            {
                switch (intent.kind)
                {
                    case IntentKind.PassNear:
                        lines.Add(intent.body + " 중심에서 " + intent.distance.ToString("0.#") + " 이내로 지나가세요.");
                        break;
                    case IntentKind.BurnNear:
                        lines.Add(intent.body + " 중심에서 " + intent.distance.ToString("0.#") + " 이내에서 분사하세요.");
                        break;
                    case IntentKind.UseWormhole:
                        lines.Add("웜홀을 통과하세요.");
                        break;
                }
            }
            // Chapters 1–3 have no authored intent events. Show only their verifiable objectives.
            if (lines.Count == 0)
                lines.Add(HasBeaconGoal(stage) ? "정거장에 도킹하세요. 비콘을 모두 지나면 별 하나를 더 얻습니다." : "정거장에 도킹하세요.");
            if (tier == 2) lines.Add("표시된 원이 목표 범위입니다.");
            return string.Join(" ", lines.ToArray());
        }

        public static void GetRegions(StageDefinition stage, List<HintRegion> regions)
        {
            regions.Clear();
            foreach (IntentEvent intent in stage.intents)
            {
                if (intent.kind == IntentKind.UseWormhole)
                {
                    foreach (var pair in stage.wormholes)
                    {
                        regions.Add(new HintRegion(pair.a, pair.radius));
                        regions.Add(new HintRegion(pair.b, pair.radius));
                    }
                    continue;
                }
                for (int i = 0; i < stage.bodies.Count; i++)
                {
                    if (stage.bodies[i].name == intent.body)
                    {
                        regions.Add(new HintRegion(Vector2.zero, intent.distance, i));
                        break;
                    }
                }
            }
            if (stage.intents.Count == 0)
            {
                if (stage.station != null) regions.Add(new HintRegion(Vector2.zero, stage.station.radius, -1, true));
                if (HasBeaconGoal(stage))
                    foreach (var beacon in stage.beacons) regions.Add(new HintRegion(beacon.position, beacon.radius));
            }
        }

        private static bool HasBeaconGoal(StageDefinition stage)
        {
            foreach (var objective in stage.objectives)
                if (objective.type == ObjectiveType.AllBeacons) return true;
            return false;
        }
    }
}
