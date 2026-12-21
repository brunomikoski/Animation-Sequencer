using System;
#if DOTWEEN || DOTWEEN_ENABLED
using DG.Tweening;
#endif
using UnityEngine;

namespace BrunoMikoski.AnimationSequencer
{
    [Serializable]
    public abstract class AnimationStepBase
    {
        [SerializeField]
        [Min(0)]
        private float delay;
        public float Delay
        {
            get => delay;
            set => delay = Mathf.Max(0, value);
        }

        [SerializeField]
        private FlowType flowType;
        public FlowType FlowType
        {
            get => flowType;
            set => flowType = value;
        }

        public abstract string DisplayName { get; }
        public bool IsSkippingToEnd { get; set; }
        public bool IsSeekingSilently { get; internal set; }

        public virtual float GetDuration() => Delay;

        public virtual bool TryGetIssue(out string issue)
        {
            issue = string.Empty;
            return false;
        }

#if DOTWEEN || DOTWEEN_ENABLED
        public abstract void AddTweenToSequence(Sequence animationSequence);

        protected void AppendOrJoin(Sequence parent, Tween tween)
        {
            if (Delay > 0)
                tween.SetDelay(Delay);

            if (FlowType == FlowType.Join)
                parent.Join(tween);
            else
                parent.Append(tween);
        }
#endif
        public abstract void ResetToInitialState();

        public virtual string GetDisplayNameForEditor(int index)
        {
            return $"{index}. {DisplayName}";
        }
    }
}
