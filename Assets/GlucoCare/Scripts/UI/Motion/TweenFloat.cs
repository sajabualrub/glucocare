using System;
using UnityEngine;

namespace GlucoCare.UI.Motion
{
    /// <summary>
    /// Reusable float tween bound to one setter. Allocates once (constructor); each <see cref="To"/>
    /// call reuses the same delegate, so retargeting is allocation-free.
    /// </summary>
    public sealed class TweenFloat
    {
        readonly Action<float> setter;
        readonly Action<float> apply;
        float from, to;
        int handle = -1;

        public TweenFloat(Action<float> setter)
        {
            this.setter = setter;
            apply = p => this.setter(Mathf.LerpUnclamped(from, to, p));
        }

        public void To(float start, float end, float duration, float delay = 0f)
        {
            Tweener.Stop(handle);
            from = start;
            to = end;
            if (Mathf.Approximately(start, end)) { setter(end); return; }
            handle = Tweener.Play(apply, duration, delay);
        }

        public void Stop() => Tweener.Stop(handle);
    }
}
