using System;
using UnityEngine;

namespace GlucoCare.Core.Settings
{
    /// <summary>
    /// "Reduce motion" accessibility setting (default off). When on, every animation jumps straight to
    /// its end state. Persisted as a cosmetic preference, never health data.
    /// </summary>
    public static class MotionPreference
    {
        const string Key = "glucocare.ui.reduce_motion";
        static bool loaded;
        static bool reduceMotion;

        public static event Action Changed;

        public static bool ReduceMotion
        {
            get
            {
                if (!loaded)
                {
                    reduceMotion = PlayerPrefs.GetInt(Key, 0) == 1;
                    loaded = true;
                }
                return reduceMotion;
            }
            set
            {
                if (loaded && value == reduceMotion) return;
                reduceMotion = value;
                loaded = true;
                PlayerPrefs.SetInt(Key, value ? 1 : 0);
                PlayerPrefs.Save();
                Changed?.Invoke();
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Changed = null;
            loaded = false;
        }
    }
}
