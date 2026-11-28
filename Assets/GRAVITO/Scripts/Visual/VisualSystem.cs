using UnityEngine;

namespace Gravito
{
    /// <summary>
    /// Attaches visual components to gameplay objects. Gameplay code never references
    /// visual types; this one-way bridge is the only link. Disabling visualization
    /// (V key / VisualSettings.Enabled) hides all of it without touching physics.
    /// </summary>
    [DefaultExecutionOrder(40)]
    public class VisualSystem : MonoBehaviour
    {
        [SerializeField] private bool addBloomIfMissing = true;
        [SerializeField] private bool addBackgroundIfMissing = true;

        private void OnEnable()
        {
            BallSpawner.BallSpawned += HandleBallSpawned;
        }

        private void OnDisable()
        {
            BallSpawner.BallSpawned -= HandleBallSpawned;
        }

        private void Start()
        {
            CameraRig rig = CameraRig.Instance;
            if (rig != null)
            {
                if (addBloomIfMissing && rig.GetComponent<BloomEffect>() == null)
                {
                    rig.gameObject.AddComponent<BloomEffect>();
                }
                if (addBackgroundIfMissing && rig.GetComponent<BackgroundRenderer>() == null)
                {
                    rig.gameObject.AddComponent<BackgroundRenderer>();
                }
            }

#if UNITY_2023_1_OR_NEWER
            ObstacleController[] obstacles = Object.FindObjectsByType<ObstacleController>(FindObjectsSortMode.None);
            GoalController[] goals = Object.FindObjectsByType<GoalController>(FindObjectsSortMode.None);
#else
            ObstacleController[] obstacles = Object.FindObjectsOfType<ObstacleController>();
            GoalController[] goals = Object.FindObjectsOfType<GoalController>();
#endif
            for (int i = 0; i < obstacles.Length; i++)
            {
                if (obstacles[i].GetComponent<ObstacleVisual>() == null)
                {
                    obstacles[i].gameObject.AddComponent<ObstacleVisual>();
                }
            }
            for (int i = 0; i < goals.Length; i++)
            {
                if (goals[i].GetComponent<GoalVisual>() == null)
                {
                    goals[i].gameObject.AddComponent<GoalVisual>();
                }
            }
        }

        private void HandleBallSpawned(BallController ball)
        {
            if (ball.GetComponent<BallVisual>() == null)
            {
                ball.gameObject.AddComponent<BallVisual>();
            }
            if (ball.GetComponent<TrajectoryRenderer>() == null)
            {
                ball.gameObject.AddComponent<TrajectoryRenderer>();
            }
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.V))
            {
                VisualSettings.Enabled = !VisualSettings.Enabled;
            }

            // Sources can be created at any time (player, stage presets): decorate new ones.
            var sources = GravityManager.Sources;
            for (int i = 0; i < sources.Count; i++)
            {
                GravitySource s = sources[i];
                if (s != null && s.GetComponent<GravitySourceVisual>() == null)
                {
                    s.gameObject.AddComponent<GravitySourceVisual>();
                }
            }
        }
    }
}
