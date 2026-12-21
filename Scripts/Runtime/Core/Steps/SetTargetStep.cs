using System;
#if DOTWEEN || DOTWEEN_ENABLED
using DG.Tweening;
#endif
using Object = UnityEngine.Object;

namespace BrunoMikoski.AnimationSequencer
{
    [Serializable]
    public abstract class SetTargetStep : AnimationStepBase
    {
        public abstract Object Target { get; }
        public abstract void Capture();
        public abstract void Apply();

        public sealed override bool TryGetIssue(out string issue)
        {
            issue = "Assign a target.";
            return Target == null;
        }

#if DOTWEEN || DOTWEEN_ENABLED
        public sealed override void AddTweenToSequence(Sequence animationSequence)
        {
            if (FlowType == FlowType.Append)
            {
                AddAt(animationSequence, animationSequence.Duration(false));
                return;
            }

            AppendOrJoin(animationSequence, CreateMarker(animationSequence, 0));
        }

        private static readonly TweenCallback KeepJoinPoint = () => { };

        internal void AddAt(Sequence parent, float groupStart, float nestedDelay = 0)
        {
            float time = groupStart + Delay;
            parent.Insert(time, CreateMarker(parent, time + nestedDelay));

            // Insert moves DOTween's Join point. A delayed Set still belongs to the original group.
            if (Delay > 0)
                parent.InsertCallback(groupStart, KeepJoinPoint);
        }

        private Sequence CreateMarker(Sequence parent, float time)
        {
            // Stop uses the authored pose. Reverse playback needs the state just before this crossing.
            Capture();
            SetTargetStep previous = (SetTargetStep)MemberwiseClone();
            bool applied = false;
            Sequence marker = DOTween.Sequence();
            marker.AppendCallback(() =>
            {
                if (marker.isBackwards)
                    return;

                if (!applied)
                    previous.Capture();

                applied = true;
                Apply();
            });

            void RestorePrevious()
            {
                if (!applied)
                    return;

                if (time == 0 && parent.target is AnimationSequencerController owner && owner.SamplingStart)
                    return;

                applied = false;
                previous.ResetToInitialState();
            }

            // There is no time before zero. Unwind simultaneous opening steps in reverse order.
            if (time == 0)
                parent.onRewind = (TweenCallback)RestorePrevious + parent.onRewind;

            // DOTween updates zero-length sequences on the return trip but skips their timeline callbacks.
            marker.OnUpdate(() =>
            {
                if (!marker.isBackwards)
                    return;

                if (time > 0 && UnityEngine.Mathf.Approximately(parent.ElapsedDirectionalPercentage(), time / parent.Duration(false)))
                    return;

                RestorePrevious();
            });
            return marker;
        }
#endif
    }
}
