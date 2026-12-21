using System;
#if DOTWEEN || DOTWEEN_ENABLED
using DG.Tweening;
#endif
using UnityEngine;

namespace BrunoMikoski.AnimationSequencer
{
    [Serializable]
    public sealed class PlaySequenceAnimationStep : AnimationStepBase
    {
        public override string DisplayName => "Play Sequence";

        [SerializeField]
        private AnimationSequencerController sequencer;
        public AnimationSequencerController Sequencer
        {
            get => sequencer;
            set => sequencer = value;
        }

        public override float GetDuration()
        {
            if (sequencer == null)
                return Delay;

            return (Delay + sequencer.GetCycleDuration()) * Mathf.Max(1, sequencer.EffectiveLoops);
        }

        public override bool TryGetIssue(out string issue)
        {
            if (sequencer == null)
            {
                issue = "Assign a sequence to play.";
                return true;
            }

            return sequencer.TryGetIssue(out issue);
        }

#if DOTWEEN || DOTWEEN_ENABLED
        public override void AddTweenToSequence(Sequence animationSequence)
        {
            AppendOrJoin(animationSequence, sequencer.GenerateNestedSequence(Delay));
        }
#endif

        public override void ResetToInitialState()
        {
            if (sequencer != null)
                sequencer.ResetToInitialState();
        }

        public override string GetDisplayNameForEditor(int index)
        {
            string display = "NULL";
            if (sequencer != null)
                display = sequencer.name;
            return $"{index}. Play {display} Sequence";
        }

        public void SetTarget(AnimationSequencerController newTarget)
        {
            sequencer = newTarget;
        }
    }
}
