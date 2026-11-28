using UnityEngine;

namespace Gravito
{
    /// <summary>
    /// Mouse / touch input. Every screen position is converted to the Z = 0 plane via
    /// CameraRig.ScreenToPlane (camera ray ∩ plane).
    /// </summary>
    public class InputController : MonoBehaviour
    {
        private void Update()
        {
            CameraRig rig = CameraRig.Instance;
            GameManager game = GameManager.Instance;
            if (rig == null || game == null)
            {
                return;
            }

            if (Input.GetMouseButtonDown(0))
            {
                Vector2 world;
                if (rig.ScreenToPlane(Input.mousePosition, out world))
                {
                    game.DropBall(world);
                }
            }
        }
    }
}
