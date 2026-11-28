using UnityEngine;

namespace Gravito
{
    /// <summary>Creates gameplay objects (no visuals; VisualSystem decorates them).</summary>
    public static class GravitoFactory
    {
        private static int gravitySerial;
        private static int antiSerial;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            gravitySerial = 0;
            antiSerial = 0;
        }

        public static void ResetNaming()
        {
            gravitySerial = 0;
            antiSerial = 0;
        }

        /// <summary>Continues numbering after sources already in the scene (stage presets).</summary>
        public static void SyncNaming()
        {
            gravitySerial = Mathf.Max(gravitySerial, GravityManager.Count(Polarity.Gravity, true));
            antiSerial = Mathf.Max(antiSerial, GravityManager.Count(Polarity.AntiGravity, true));
        }

        public static GravitySource CreateSource(Transform parent, Polarity polarity, Vector2 position,
            float strength, float range, bool locked)
        {
            string label;
            if (polarity == Polarity.Gravity)
            {
                gravitySerial++;
                label = "G-" + gravitySerial.ToString("00");
            }
            else
            {
                antiSerial++;
                label = "A-" + antiSerial.ToString("00");
            }

            GameObject go = new GameObject((polarity == Polarity.Gravity ? "GravitySource " : "AntiGravitySource ") + label);
            if (parent != null)
            {
                go.transform.SetParent(parent, false);
            }
            go.transform.position = new Vector3(position.x, position.y, 0f);
            GravitySource s = go.AddComponent<GravitySource>();
            s.Polarity = polarity;
            s.Strength = strength;
            s.Range = range;
            s.Locked = locked;
            s.DisplayName = label;
            return s;
        }

        public static ObstacleController CreateObstacle(Transform parent, ObstacleSpec spec, int index)
        {
            GameObject go = new GameObject("Obstacle_" + index.ToString("00"));
            if (parent != null)
            {
                go.transform.SetParent(parent, false);
            }
            go.transform.position = new Vector3(spec.center.x, spec.center.y, 0f);
            go.transform.rotation = Quaternion.Euler(0f, 0f, spec.rotation);
            go.AddComponent<PolygonCollider2D>();
            ObstacleController o = go.AddComponent<ObstacleController>();
            o.SetShape(spec.points, spec.height);
            return o;
        }

        public static GoalController CreateGoal(Transform parent, Vector2 position, float radius)
        {
            GameObject go = new GameObject("Goal");
            if (parent != null)
            {
                go.transform.SetParent(parent, false);
            }
            go.transform.position = new Vector3(position.x, position.y, 0f);
            go.AddComponent<CircleCollider2D>();
            GoalController g = go.AddComponent<GoalController>();
            g.SetRadius(radius);
            return g;
        }
    }
}
