using UnityEngine;
using UnityEngine.EventSystems;

namespace Gravito
{
    /// <summary>
    /// Creates the full hierarchy of a GRAVITO scene in the active scene. Used by the editor bootstrap
    /// (edit mode, then saved). Only logic components are serialized; meshes, materials, stage objects and
    /// UI are generated at runtime, so one scene serves every stage.
    /// </summary>
    public static class GravitoSceneBuilder
    {
        public static void Build(string startStageId)
        {
            GameObject mission = new GameObject("Mission");
            MissionManager manager = mission.AddComponent<MissionManager>();
            SetStartStage(manager, startStageId);
            mission.AddComponent<MissionInput>();
            mission.AddComponent<DevPlayCommands>();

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
            visuals.AddComponent<SpaceView>();
            visuals.AddComponent<SpaceVisuals>();
            visuals.AddComponent<TrajectoryPreview>();
            visuals.AddComponent<DebugTools>();

            GameObject hud = new GameObject("HUD");
            hud.AddComponent<MissionHUD>();

            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        private static void SetStartStage(MissionManager manager, string id)
        {
#if UNITY_EDITOR
            UnityEditor.SerializedObject so = new UnityEditor.SerializedObject(manager);
            UnityEditor.SerializedProperty p = so.FindProperty("startStageId");
            if (p != null)
            {
                p.stringValue = id ?? "";
                so.ApplyModifiedPropertiesWithoutUndo();
            }
#endif
        }
    }
}
