using UnityEngine;

namespace Gravito
{
    /// <summary>Fits a full-screen RectTransform to Screen.safeArea (notch, home indicator).</summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        private Rect lastSafe;
        private int lastW;
        private int lastH;

        private void Start()
        {
            Apply();
        }

        private void Update()
        {
            if (Screen.safeArea != lastSafe || Screen.width != lastW || Screen.height != lastH)
            {
                Apply();
            }
        }

        private void Apply()
        {
            lastSafe = Screen.safeArea;
            lastW = Screen.width;
            lastH = Screen.height;
            if (lastW <= 0 || lastH <= 0)
            {
                return;
            }
            RectTransform rt = (RectTransform)transform;
            rt.anchorMin = new Vector2(lastSafe.xMin / lastW, lastSafe.yMin / lastH);
            rt.anchorMax = new Vector2(lastSafe.xMax / lastW, lastSafe.yMax / lastH);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
