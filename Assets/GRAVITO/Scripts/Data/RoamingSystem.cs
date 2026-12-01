using Gravito.Sim;
using UnityEngine;

namespace Gravito
{
    /// <summary>Large simulation fixture, intentionally separate from the selectable campaign.</summary>
    public static class RoamingSystem
    {
        public static StageDefinition CreateTestSystem()
        {
            var stage = new StageDefinition
            {
                id = "roaming-test",
                title = "Roaming test system",
                flightBounds = new FlightBounds { min = new Vector2(-45f, -80f), max = new Vector2(45f, 80f) },
                launch = new LaunchDef { position = new Vector2(0f, -26f), defaultAngleDeg = 0f, maxSpeed = 1.6f },
                station = new StationDef { motion = BodyMotion.At(0f, 72f) },
                maxFlightTime = 300f,
                previewSeconds = 60f,
                burns = 6,
                deltaVBudget = 1f
            };
            stage.bodies.Add(new BodyDef
            {
                name = "Primary", kind = BodyKind.Star, mu = 36f, radius = 1.4f, motion = BodyMotion.At(0f, 0f)
            });
            for (int i = 0; i < 7; i++)
            {
                stage.bodies.Add(new BodyDef
                {
                    name = "Planet " + (i + 1), kind = BodyKind.Planet, mu = 0.04f * (i + 1),
                    radius = 0.3f + 0.025f * i,
                    motion = BodyMotion.OrbitBody(0, 4f + 6f * i, 26f + 20f * i, i * 49f)
                });
            }
            return stage;
        }
    }
}
