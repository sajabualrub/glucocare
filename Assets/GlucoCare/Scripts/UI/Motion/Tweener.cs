using System;
using GlucoCare.Core.Settings;
using UnityEngine;

namespace GlucoCare.UI.Motion
{
    /// <summary>Motion tokens: short, ease-out, never bouncy.</summary>
    public static class MotionTokens
    {
        public const float Press = 0.12f;
        public const float Fast = 0.18f;
        public const float Standard = 0.28f;
        public const float Emphasis = 0.35f;
        public const float Stagger = 0.05f;

        /// <summary>Cubic ease-out.</summary>
        public static float EaseOut(float t)
        {
            t = 1f - Mathf.Clamp01(t);
            return 1f - t * t * t;
        }
    }

    /// <summary>
    /// Minimal tween runner. A fixed pool of slots is updated once per frame with no allocations;
    /// callers pass cached delegates (created once, not per tween) that receive eased progress 0..1.
    /// With "reduce motion" on, a tween applies its end state immediately.
    /// </summary>
    [DefaultExecutionOrder(-900)]
    public sealed class Tweener : MonoBehaviour
    {
        const int Capacity = 96;

        struct Slot
        {
            public Action<float> apply;
            public float start;
            public float delay;
            public float duration;
            public int generation;
            public bool active;
        }

        static Tweener s_instance;
        readonly Slot[] slots = new Slot[Capacity];

        public static bool Animating => !MotionPreference.ReduceMotion && Application.isPlaying;

        static Tweener Instance
        {
            get
            {
                if (s_instance == null)
                {
                    // HideInHierarchy only: unlike DontSave flags, the runner is destroyed when Play mode ends.
                    var go = new GameObject("[Tweener]") { hideFlags = HideFlags.HideInHierarchy };
                    DontDestroyOnLoad(go);
                    s_instance = go.AddComponent<Tweener>();
                }
                return s_instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_instance = null;

        /// <summary>Starts a tween and returns a handle (slot * 65536 + generation), or -1 if applied instantly.</summary>
        public static int Play(Action<float> apply, float duration, float delay = 0f)
        {
            if (apply == null) return -1;
            if (!Animating || duration <= 0f)
            {
                apply(1f);
                return -1;
            }
            return Instance.Add(apply, duration, delay);
        }

        /// <summary>Stops a tween; optionally applies its end state.</summary>
        public static void Stop(int handle, bool complete = false)
        {
            if (handle < 0 || s_instance == null) return;
            int index = handle >> 16;
            if (index >= Capacity) return;
            ref var slot = ref s_instance.slots[index];
            if (!slot.active || slot.generation != (handle & 0xFFFF)) return;
            slot.active = false;
            if (complete) slot.apply(1f);
        }

        int Add(Action<float> apply, float duration, float delay)
        {
            for (int i = 0; i < Capacity; i++)
            {
                ref var slot = ref slots[i];
                if (slot.active) continue;
                slot.active = true;
                slot.apply = apply;
                slot.start = Time.unscaledTime;
                slot.delay = delay;
                slot.duration = duration;
                slot.generation = (slot.generation + 1) & 0xFFFF;
                apply(0f);
                return (i << 16) | slot.generation;
            }
            apply(1f); // pool full: never leave UI half-animated
            return -1;
        }

        void Update()
        {
            float now = Time.unscaledTime;
            bool reduce = MotionPreference.ReduceMotion;
            for (int i = 0; i < Capacity; i++)
            {
                ref var slot = ref slots[i];
                if (!slot.active) continue;
                float t = reduce ? 1f : (now - slot.start - slot.delay) / slot.duration;
                if (t < 0f) continue;
                if (t >= 1f)
                {
                    slot.active = false;
                    slot.apply(1f);
                }
                else slot.apply(MotionTokens.EaseOut(t));
            }
        }
    }
}
