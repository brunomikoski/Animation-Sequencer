#if DOTWEEN || DOTWEEN_ENABLED
using System;
using DG.Tweening;
using DG.Tweening.Core.Easing;
using UnityEngine;

namespace BrunoMikoski.AnimationSequencer
{
    public sealed class DOTweenBackend : ISequenceBackend
    {
        internal static void Release(Sequence sequence, bool complete = false)
        {
            if (Application.isPlaying)
            {
                sequence.Kill(complete);
                return;
            }

            // DOTween skips Tween.Kill before runtime initialization. Filter by this exact preview.
            sequence.SetId(sequence);
            DOTween.Kill(sequence, complete);
        }

        public float Evaluate(CustomEase ease, float time, float duration, float overshootOrAmplitude)
        {
            return EaseManager.Evaluate(ease.Ease, null, time, duration, overshootOrAmplitude, DOTween.defaultEasePeriod);
        }

        public ISequencePlayback Create(AnimationSequencerController controller)
        {
            Sequence sequence = controller.GenerateSequence();
            if (!Application.isPlaying)
                sequence.SetUpdate(UpdateType.Manual).SetAutoKill(false);
            return new Playback(sequence, controller);
        }

        internal sealed class Playback : ISequencePlayback
        {
            internal readonly Sequence sequence;
            private readonly AnimationSequencerController controller;

            internal Playback(Sequence sequence, AnimationSequencerController controller)
            {
                this.sequence = sequence;
                this.controller = controller;
                sequence.onComplete += OnComplete;
                sequence.onRewind += OnRewind;
            }

            private void OnComplete() => controller.NotifyCompletion(AnimationSequencerController.PlayType.Forward);
            private void OnRewind() => controller.NotifyCompletion(AnimationSequencerController.PlayType.Backward);

            public bool IsActive => sequence.IsActive();
            public bool IsPlaying => IsActive && sequence.IsPlaying();
            public bool IsBackwards => IsActive && sequence.IsBackwards();
            public float Duration
            {
                get
                {
                    if (!IsActive)
                        return 0;

                    return sequence.Duration();
                }
            }

            public float Position
            {
                get
                {
                    if (!IsActive)
                        return 0;

                    return sequence.Elapsed();
                }
            }

            public float Speed
            {
                get => sequence.timeScale;
                set => sequence.timeScale = value;
            }

            public void Play(bool backwards)
            {
                if (backwards)
                    sequence.PlayBackwards();
                else
                    sequence.PlayForward();
            }

            public void Pause() => sequence.Pause();

            public void Seek(float seconds, bool andPlay, bool withCallbacks)
            {
                if (withCallbacks)
                {
                    // A Set callback has no inverse. Replay from the captured state on backwards seeks.
                    if (seconds < Position && ResetDiscreteSteps(controller))
                        sequence.Goto(0, false);

                    sequence.GotoWithCallbacks(seconds, andPlay);
                }
                else
                    sequence.Goto(seconds, andPlay);
            }

            private static bool ResetDiscreteSteps(AnimationSequencerController source)
            {
                bool changed = false;
                AnimationStepBase[] steps = source.AnimationSteps;
                for (int i = steps.Length - 1; i >= 0; i--)
                {
                    AnimationStepBase step = steps[i];
                    if (step is SetTargetStep)
                    {
                        step.ResetToInitialState();
                        changed = true;
                    }
                    else if (step is PlaySequenceAnimationStep nested && nested.Sequencer != null)
                        changed |= ResetDiscreteSteps(nested.Sequencer);
                }

                return changed;
            }

            public void Complete() => sequence.Complete(true);
            public void Rewind(bool includeDelay) => sequence.Rewind(includeDelay);
            public void Kill(bool complete) => Release(sequence, complete);
            public void Restore() => controller.ResetToInitialState();
            public void Tick(float seconds) => sequence.ManualUpdate(seconds, seconds);
        }
    }

    public partial class AnimationSequencerController
    {
        private bool generating;
        public Sequence PlayingSequence => (Playback as DOTweenBackend.Playback)?.sequence;

        public virtual Sequence GenerateSequence()
        {
            if (generating)
                throw new InvalidOperationException($"Circular sequence reference to {name}.");

            Sequence sequence = DOTween.Sequence().SetTarget(this).SetAutoKill(autoKill)
                .SetUpdate(updateType, timeScaleIndependent).SetRecyclable(false);
            sequence.timeScale = playbackSpeed;

            // Bookends work in both directions, including reversing after a natural completion.
            if (InvokeEvents)
                sequence.AppendCallback(NotifyStart);

            generating = true;
            try
            {
                for (int i = 0; i < animationSteps.Length; i++)
                    animationSteps[i]?.AddTweenToSequence(sequence);
            }
            catch
            {
                DOTweenBackend.Release(sequence);
                throw;
            }
            finally
            {
                generating = false;
            }

            if (InvokeEvents)
            {
                sequence.OnUpdate(onProgressEvent.Invoke);
                sequence.AppendCallback(NotifyEnd);
            }

            return sequence.SetLoops(EffectiveLoops, loopType);
        }
    }
}
#endif
