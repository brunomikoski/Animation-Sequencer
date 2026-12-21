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
            Capture();
            AppendOrJoin(animationSequence, DOTween.Sequence().AppendCallback(Apply));
        }
#endif
    }
}
