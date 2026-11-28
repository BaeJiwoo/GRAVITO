using Gravito.Sim;

namespace Gravito
{
    /// <summary>Star rating: each objective met in a docked flight is one star.</summary>
    public static class MissionRules
    {
        public static bool IsMet(Objective o, StageDefinition stage, FlightState final, int attempts, int anchorsUsed, int beaconCount)
        {
            if (final.status != FlightStatus.Docked)
            {
                return false;
            }
            switch (o.type)
            {
                case ObjectiveType.Dock:
                    return true;
                case ObjectiveType.AllBeacons:
                    uint all = beaconCount >= 32 ? 0xFFFFFFFFu : (1u << beaconCount) - 1u;
                    return (final.beacons & all) == all;
                case ObjectiveType.MaxFlightTime:
                    return final.FlightTime <= o.value + 1e-4f;
                case ObjectiveType.MaxAttempts:
                    return attempts <= (int)o.value;
                case ObjectiveType.NoBurn:
                    return !final.burned;
                case ObjectiveType.NoAnchor:
                    return anchorsUsed == 0;
                case ObjectiveType.MaxDockSpeed:
                    return final.arrivalSpeed <= o.value + 1e-4f;
                default:
                    return false;
            }
        }

        public static int CountStars(StageDefinition stage, FlightState final, int attempts, int anchorsUsed, bool[] metOut)
        {
            int stars = 0;
            for (int i = 0; i < stage.objectives.Count; i++)
            {
                bool met = IsMet(stage.objectives[i], stage, final, attempts, anchorsUsed, stage.beacons.Count);
                if (metOut != null && i < metOut.Length)
                {
                    metOut[i] = met;
                }
                if (met)
                {
                    stars++;
                }
            }
            return stars;
        }

        public static string FailureText(FlightState s, StageDefinition stage)
        {
            switch (s.status)
            {
                case FlightStatus.Crashed:
                    string what = s.hitIndex >= 0 && s.hitIndex < stage.bodies.Count ? KindName(stage.bodies[s.hitIndex].kind) : "ANCHOR";
                    return "CRASHED INTO " + what;
                case FlightStatus.TooFast:
                    return "TOO FAST TO DOCK  " + s.arrivalSpeed.ToString("0.00") + " > " + stage.station.maxDockSpeed.ToString("0.00");
                case FlightStatus.Lost:
                    return "LOST IN DEEP SPACE";
                case FlightStatus.Timeout:
                    return "SIGNAL LOST  (" + stage.maxFlightTime.ToString("0") + "s)";
                default:
                    return "";
            }
        }

        public static string KindName(BodyKind kind)
        {
            switch (kind)
            {
                case BodyKind.Star: return "STAR";
                case BodyKind.Moon: return "MOON";
                case BodyKind.BlackHole: return "BLACK HOLE";
                case BodyKind.WhiteHole: return "WHITE HOLE";
                case BodyKind.Anchor: return "ANCHOR";
                case BodyKind.Asteroid: return "ASTEROID";
                default: return "PLANET";
            }
        }
    }
}
