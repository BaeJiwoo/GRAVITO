using System;
using UnityEngine;

namespace Gravito
{
    /// <summary>
    /// Global visualization switch. Physics never reads this:
    /// toggling it must not change gameplay results.
    /// </summary>
    public static class VisualSettings
    {
        private static bool enabled = true;

        public static event Action Changed;

        public static bool Enabled
        {
            get { return enabled; }
            set
            {
                if (enabled == value)
                {
                    return;
                }
                enabled = value;
                if (Changed != null)
                {
                    Changed();
                }
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            enabled = true;
            Changed = null;
        }
    }
}
