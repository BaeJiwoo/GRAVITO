using UnityEngine;
using UnityEngine.EventSystems;

namespace Gravito
{
    /// <summary>
    /// Creates the full object hierarchy for a stage in the active scene. Used by the editor
    /// bootstrap (edit mode, then saved) and usable at runtime. Only gameplay/logic components
    /// are serialized; meshes, materials and UI are generated at runtime by their components.
    /// </summary>
    public static class GravitoSceneBuilder
    {
        public static void Build(StageDefinition def)
        {
            GravitoFactory.ResetNaming();

            // Systems first so the camera rig can fit to the stage bounds in edit mode.
            GameObject systems = new GameObject("GameSystems");
            StageManager stage = systems.AddComponent<StageManager>();
            stage.SetDefinition(def);
            systems.AddComponent<GravityManager>();
            GameManager game = systems.AddComponent<GameManager>();
            systems.AddComponent<BallSpawner>();
            systems.AddComponent<InputController>();

            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.AddComponent<Camera>();
            camGo.AddComponent<CameraRig>();
            camGo.AddComponent<BloomEffect>();
            camGo.AddComponent<BackgroundRenderer>();

            GameObject field = new GameObject("GravityField");
            field.AddComponent<GravityFieldSurface>();
            field.AddComponent<GravityFieldRenderer>();

            GameObject visuals = new GameObject("Visuals");
            visuals.AddComponent<VisualSystem>();
            visuals.AddComponent<TrajectoryPredictor>();
            visuals.AddComponent<DebugTools>();

            GameObject stageRoot = new GameObject("Stage");
            Transform obstacles = new GameObject("Obstacles").transform;
            obstacles.SetParent(stageRoot.transform, false);
            Transform sources = new GameObject("Sources").transform;
            sources.SetParent(stageRoot.transform, false);
            game.SourceRoot = sources;

            for (int i = 0; i < def.obstacles.Count; i++)
            {
                GravitoFactory.CreateObstacle(obstacles, def.obstacles[i], i + 1);
            }
            for (int i = 0; i < def.sources.Count; i++)
            {
                SourceSpec s = def.sources[i];
                GravitoFactory.CreateSource(sources, s.polarity, s.position, s.strength, s.range, s.locked);
            }
            if (def.hasGoal)
            {
                GravitoFactory.CreateGoal(stageRoot.transform, def.goalPosition, def.goalRadius);
            }

            GameObject hud = new GameObject("HUD");
            hud.AddComponent<UIController>();

            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }
    }
}
