using UnityEngine;

namespace Gravito
{
    /// <summary>
    /// Attaches visual components to gameplay objects. Gameplay code never references
    /// visual types; this one-way bridge is the only link.
    /// </summary>
    [DefaultExecutionOrder(40)]
    public class VisualSystem : MonoBehaviour
    {
        private void OnEnable()
        {
            BallSpawner.BallSpawned += HandleBallSpawned;
        }

        private void OnDisable()
        {
            BallSpawner.BallSpawned -= HandleBallSpawned;
        }

        private void HandleBallSpawned(BallController ball)
        {
            if (ball.GetComponent<BallVisual>() == null)
            {
                ball.gameObject.AddComponent<BallVisual>();
            }
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.V))
            {
                VisualSettings.Enabled = !VisualSettings.Enabled;
            }
        }
    }
}
