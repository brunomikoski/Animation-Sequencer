using System;
#if DOTWEEN || DOTWEEN_ENABLED
using DG.Tweening;
#endif
using UnityEngine;

namespace BrunoMikoski.AnimationSequencer
{
    [Serializable]
    public sealed class WaitForIntervalStep : AnimationStepBase
    {
        public override string DisplayName => "Wait for Interval";

        [SerializeField]
        [Min(0)]
        private float interval;
        public float Interval
        {
            get => interval;
            set => interval = value;
        }

        public override float GetDuration() => Delay + interval;

#if DOTWEEN || DOTWEEN_ENABLED
        public override void AddTweenToSequence(Sequence animationSequence)
        {
            AppendOrJoin(animationSequence, DOTween.Sequence().AppendInterval(interval));
        }
#endif

        public override void ResetToInitialState()
        {
        }

        public override string GetDisplayNameForEditor(int index)
        {
            return $"{index}. Wait {interval} seconds";
        }
    }
}
