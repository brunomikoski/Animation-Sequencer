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
            private bool? hasSetSteps;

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
                hasSetSteps ??= HasSetSteps(controller);
                if (!hasSetSteps.Value)
                {
                    if (withCallbacks)
                        sequence.GotoWithCallbacks(seconds, andPlay);
                    else
                        sequence.Goto(seconds, andPlay);
                    return;
                }

                // Set steps use timeline callbacks. Suppress the other built-in events during a seek.
                bool previous = controller.SilentSeek;
                bool previousStart = controller.SamplingStart;
                try
                {
                    controller.SamplingStart = seconds == 0;
                    controller.SetSilentSeek(!withCallbacks);
                    sequence.GotoWithCallbacks(seconds, andPlay);
                }
                finally
                {
                    controller.SetSilentSeek(previous);
                    controller.SamplingStart = previousStart;
                }
            }

            private static bool HasSetSteps(AnimationSequencerController source)
            {
                foreach (AnimationStepBase step in source.AnimationSteps)
                {
                    if (step is SetTargetStep)
                        return true;

                    if (step is PlaySequenceAnimationStep nested && nested.Sequencer != null && HasSetSteps(nested.Sequencer))
                        return true;
                }

                return false;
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
        private float nestedDelay;
        internal bool SilentSeek { get; private set; }
        internal bool SamplingStart { get; set; }

        internal void SetSilentSeek(bool silent)
        {
            if (SilentSeek == silent)
                return;

            SilentSeek = silent;
            foreach (AnimationStepBase step in animationSteps)
            {
                if (step == null)
                    continue;

                step.IsSeekingSilently = silent;
                if (step is PlaySequenceAnimationStep nested && nested.Sequencer != null)
                    nested.Sequencer.SetSilentSeek(silent);
            }
        }

        private void StartBoundary()
        {
            if (!SilentSeek)
                NotifyStart();
        }

        private void EndBoundary()
        {
            if (!SilentSeek)
                NotifyEnd();
        }

        public Sequence PlayingSequence => (Playback as DOTweenBackend.Playback)?.sequence;

        // DOTween prepends this delay to each loop after the child has built its Set markers.
        internal Sequence GenerateNestedSequence(float delay)
        {
            nestedDelay = delay;
            try
            {
                return GenerateSequence();
            }
            finally
            {
                nestedDelay = 0;
            }
        }

        public virtual Sequence GenerateSequence()
        {
            if (generating)
                throw new InvalidOperationException($"Circular sequence reference to {name}.");

            Sequence sequence = DOTween.Sequence().SetTarget(this).SetAutoKill(autoKill)
                .SetUpdate(updateType, timeScaleIndependent).SetRecyclable(false);
            sequence.timeScale = playbackSpeed;

            // Bookends work in both directions, including reversing after a natural completion.
            if (InvokeEvents)
                sequence.AppendCallback(StartBoundary);

            generating = true;
            try
            {
                float groupStart = 0;
                foreach (AnimationStepBase step in animationSteps)
                {
                    if (step == null)
                        continue;

                    if (step.FlowType == FlowType.Append)
                        groupStart = sequence.Duration(false);

                    if (step is SetTargetStep state)
                        state.AddAt(sequence, groupStart, nestedDelay);
                    else
                        step.AddTweenToSequence(sequence);
                }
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
                sequence.AppendCallback(EndBoundary);
            }

            return sequence.SetLoops(EffectiveLoops, loopType);
        }
    }
}
#endif
