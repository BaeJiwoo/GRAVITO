using System;
using System.Collections.Generic;
using Gravito.Sim;
using UnityEngine;

namespace Gravito
{
    /// <summary>The verified campaign inputs, shared by the game's answer ghost and the level tools.</summary>
    public static class CampaignReference
    {
        private sealed class Route
        {
            public readonly string id;
            public readonly double window;
            public readonly float angle;
            public readonly float power;
            public readonly float burn;
            public readonly float[] anchorXY;

            public Route(string id, double window, float angle, float power, float burn, params float[] anchorXY)
            {
                this.id = id;
                this.window = window;
                this.angle = angle;
                this.power = power;
                this.burn = burn;
                this.anchorXY = anchorXY;
            }
        }

        // Where two routes exist, the last is the widest three-star solution found by "rules".
        private static readonly Route[] routes =
        {
            new Route("1-1", 0.0, 65.84f, 0.999f, -1f),
            new Route("2-1", 0.0, 60.77f, 0.417f, -1f, 1.428f, 1.406f),
            new Route("3-1", 0.0, 6.31f, 0.912f, 8.257f),
            new Route("4-1", 5.784, 335.76f, 0.877f, -1f),
            new Route("4-1", 6.207, 344.59f, 1.000f, -1f),
            new Route("5-1", 0.0, 12.00f, 0.603f, 4.561f),
            new Route("5-1", 0.0, 177.41f, 0.898f, 6.229f),
            new Route("5-H1", 5.440, 329.60f, 0.994f, 2.079f),
            new Route("5-H2", 7.853, 5.36f, 0.360f, -1f)
        };

        public static void Register(Action<string, double, float, float, float, float[]> add)
        {
            foreach (Route route in routes)
                add(route.id, route.window, route.angle, route.power, route.burn, (float[])route.anchorXY.Clone());
        }

        public static bool TryFly(StageDefinition stage, List<PathSample> samples, out FlightState result)
        {
            samples.Clear();
            result = default(FlightState);
            for (int i = routes.Length - 1; i >= 0; i--)
            {
                Route r = routes[i];
                if (r.id != stage.id) continue;

                var anchors = new List<BodyDef>(r.anchorXY.Length / 2);
                for (int j = 0; j < r.anchorXY.Length; j += 2)
                    anchors.Add(stage.MakeAnchor(new Vector2(r.anchorXY[j], r.anchorXY[j + 1])));

                var plan = new FlightPlan
                {
                    launchTime = r.window, angleDeg = r.angle, speed = stage.launch.SpeedFor(r.power),
                    burnTime = r.burn, burnDeltaV = stage.burnDeltaV
                };
                result = FlightSim.Simulate(stage.BuildWorld(anchors), stage.launch.position, plan,
                    stage.maxFlightTime, samples, 20);
                return result.status == FlightStatus.Docked;
            }
            return false;
        }
    }
}
