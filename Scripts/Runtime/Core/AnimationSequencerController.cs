using System;
using System.Collections;
using System.Collections.Generic;
#if UNITASK_ENABLED
using Cysharp.Threading.Tasks;
#endif
#if DOTWEEN || DOTWEEN_ENABLED
using DG.Tweening;
#endif
using UnityEngine;
using UnityEngine.Events;

namespace BrunoMikoski.AnimationSequencer
{
    [DisallowMultipleComponent]
    [AddComponentMenu("UI/Animation Sequencer Controller", 200)]
    public partial class AnimationSequencerController : MonoBehaviour
    {
        public enum PlayType
        {
            Forward,
            Backward
        }

        public enum AutoplayType
        {
            Awake,
            OnEnable,
            Nothing
        }

        [SerializeReference] 
        private AnimationStepBase[] animationSteps = Array.Empty<AnimationStepBase>();
        public AnimationStepBase[] AnimationSteps => animationSteps;

        [SerializeField] 
        private UpdateType updateType = UpdateType.Normal;
        public UpdateType UpdateMode => updateType;
        [SerializeField] 
        private bool timeScaleIndependent = false;
        public bool TimeScaleIndependent => timeScaleIndependent;
        [SerializeField] 
        private AutoplayType autoplayMode = AutoplayType.Awake;
        [SerializeField] 
        protected bool startPaused;
        [SerializeField] 
        [Min(0)]
        private float playbackSpeed = 1f;
        public float PlaybackSpeed => playbackSpeed;
        [SerializeField] 
        protected PlayType playType = PlayType.Forward;
        public PlayType Direction => playType;
        [SerializeField] 
        [Min(-1)]
        private int loops = 0;
        public int Loops => loops;
        public int EffectiveLoops
        {
            get
            {
                if (loops == -1 && !Application.isPlaying)
                    return 10;

                return loops;
            }
        }
        [SerializeField] 
        private LoopType loopType = LoopType.Restart;
        public LoopType LoopMode => loopType;
        [SerializeField] 
        private bool autoKill = true;
        public bool AutoKill => autoKill;

        [SerializeField] 
        private UnityEvent onStartEvent = new UnityEvent();

        public UnityEvent OnStartEvent
        {
            get => onStartEvent;
            protected set => onStartEvent = value;
        }

        [SerializeField] 
        private UnityEvent onFinishedEvent = new UnityEvent();

        public UnityEvent OnFinishedEvent
        {
            get => onFinishedEvent;
            protected set => onFinishedEvent = value;
        }

        [SerializeField] 
        private UnityEvent onProgressEvent = new UnityEvent();
        public UnityEvent OnProgressEvent => onProgressEvent;

#if DOTWEEN || DOTWEEN_ENABLED
        public static ISequenceBackend Backend { get; set; } = new DOTweenBackend();
#else
        public static ISequenceBackend Backend { get; set; }
#endif
        public ISequencePlayback Playback { get; private set; }
        public bool HasPlayback => Playback != null && Playback.IsActive;
        public bool IsPlaying => HasPlayback && Playback.IsPlaying;
        public bool IsPaused => HasPlayback && !Playback.IsPlaying;

        private PlayType playTypeInternal;
        private Action completion;
        private bool measuring;
        private bool validating;
        private bool resetting;
#if UNITY_EDITOR
        private bool requiresReset;
        public static bool PreviewEvents { get; set; }
        public static bool InvokeEvents => Application.isPlaying || PreviewEvents;
#else
        public static bool InvokeEvents => true;
#endif

        [SerializeField]
        [Range(-1, 1)]
        [Tooltip("Use 0 to 1 to control playback from an animation clip. Negative values disable clip control.")]
        private float progress = -1;

        protected virtual void Awake()
        {
            progress = -1;
            if (autoplayMode != AutoplayType.Awake)
                return;

            Autoplay();
        }

        protected virtual void OnEnable()
        {
            if (autoplayMode != AutoplayType.OnEnable)
                return;

            Autoplay();
        }

        private void Autoplay()
        {
            if (animationSteps.Length == 0)
                return;

            Play();
            if (startPaused)
                Pause();
        }

        protected virtual void OnDisable()
        {
            if (autoplayMode != AutoplayType.OnEnable)
                return;

            StopAndRestore();
        }

        protected virtual void OnDestroy()
        {
            ClearPlayingSequence();
        }

        public virtual void Play()
        {
            Play(null);
        }

        public virtual void Play(Action onCompleteCallback)
        {
            ClearPlayingSequence();
            StartPlayback(playType, true, onCompleteCallback);
        }

        public virtual void PlayForward(bool resetFirst = true, Action onCompleteCallback = null)
        {
            StartPlayback(PlayType.Forward, resetFirst, onCompleteCallback);
        }

        public virtual void PlayBackwards(bool completeFirst = true, Action onCompleteCallback = null)
        {
            StartPlayback(PlayType.Backward, completeFirst, onCompleteCallback);
        }

        private void StartPlayback(PlayType direction, bool restart, Action onCompleteCallback)
        {
            playTypeInternal = direction;
            bool backwards = direction == PlayType.Backward;
            if (!HasPlayback)
            {
                if (Backend == null)
                {
                    Debug.LogWarning("AnimationSequencerController->Play: Set up DOTween or register a playback backend.", this);
                    return;
                }

                if (TryGetIssue(out string issue))
                {
                    Debug.LogWarning($"AnimationSequencerController->Play: {issue}", this);
                    return;
                }

                Playback = Backend.Create(this);
                restart = backwards;
            }

            if (restart)
            {
                float start = 0;
                if (backwards)
                    start = SeekableDuration();
                Playback.Seek(start, false, false);
            }

            completion = onCompleteCallback;
            if (HasPlayback)
                Playback.Play(backwards);
        }

        private float SeekableDuration()
        {
            if (float.IsInfinity(Playback.Duration))
                return GetCycleDuration();

            return Playback.Duration;
        }

        public void NotifyStart()
        {
            if (playTypeInternal == PlayType.Forward)
                onStartEvent.Invoke();
            else
                onFinishedEvent.Invoke();
        }

        public void NotifyEnd()
        {
            if (playTypeInternal == PlayType.Forward)
                onFinishedEvent.Invoke();
            else
                onStartEvent.Invoke();
        }

        public void NotifyCompletion(PlayType direction)
        {
            if (direction != playTypeInternal)
                return;

            Action callback = completion;
            completion = null;
            callback?.Invoke();
        }

        public virtual void SetTime(float seconds, bool andPlay = true)
        {
            if (!HasPlayback)
                Play();

            if (HasPlayback)
                Playback.Seek(Mathf.Max(0, seconds), andPlay, false);
        }

        public virtual void SetProgress(float targetProgress, bool andPlay = true)
        {
            if (!HasPlayback)
                Play();

            if (HasPlayback)
                SetTime(Mathf.Clamp01(targetProgress) * SeekableDuration(), andPlay);
        }

        public virtual void TogglePause()
        {
            if (IsPlaying)
                Pause();
            else
                Resume();
        }

        public virtual void Pause()
        {
            if (IsPlaying)
                Playback.Pause();
        }

        public virtual void Resume()
        {
            if (IsPaused)
                Playback.Play(Playback.IsBackwards);
        }

        public virtual void Complete(bool withCallbacks = true)
        {
            if (!HasPlayback)
                return;

            SetSkipping(true, withCallbacks);
            try
            {
                Playback.Complete();
            }
            finally
            {
                SetSkipping(false, true);
            }
        }

        private void SetSkipping(bool skipping, bool withCallbacks)
        {
            foreach (AnimationStepBase step in animationSteps)
            {
                if (step == null)
                    continue;

                step.IsSkippingToEnd = skipping;
                if (step is InvokeCallbackAnimationStep callback)
                    callback.AllowCallbacks = withCallbacks;
                else if (step is PlaySequenceAnimationStep nested && nested.Sequencer != null)
                    nested.Sequencer.SetSkipping(skipping, withCallbacks);
            }
        }

        public virtual void Rewind(bool includeDelay = true)
        {
            if (HasPlayback)
                Playback.Rewind(includeDelay);
        }

        public virtual void Kill(bool complete = false)
        {
            if (HasPlayback)
                Playback.Kill(complete);
        }

        public virtual IEnumerator PlayEnumerator()
        {
            Play();
            ISequencePlayback current = Playback;
            if (current == null)
                yield break;

            while (current.IsActive)
            {
                if (!current.IsPlaying)
                {
                    if (current.IsBackwards && current.Position <= 0)
                        yield break;

                    if (!current.IsBackwards && current.Position >= current.Duration)
                        yield break;
                }

                yield return null;
            }
        }

        public bool TryGetIssue(out string issue)
        {
            if (validating)
            {
                issue = $"Circular sequence reference to {name}.";
                return true;
            }

            validating = true;
            try
            {
                for (int i = 0; i < animationSteps.Length; i++)
                {
                    AnimationStepBase step = animationSteps[i];
                    if (step == null)
                    {
                        issue = $"Step {i + 1} is missing. Restore its script or remove it.";
                        return true;
                    }

                    if (step.TryGetIssue(out string reason))
                    {
                        issue = $"Step {i + 1} · {reason}";
                        return true;
                    }
                }
            }
            finally
            {
                validating = false;
            }

            issue = string.Empty;
            return false;
        }

        public float GetCycleDuration(List<(float start, float end)> timings = null)
        {
            if (measuring)
                return 0;

            measuring = true;
            try
            {
                timings?.Clear();
                float start = 0;
                float duration = 0;
                foreach (AnimationStepBase step in animationSteps)
                {
                    if (step == null)
                    {
                        timings?.Add((duration, duration));
                        continue;
                    }

                    if (step.FlowType == FlowType.Append)
                        start = duration;

                    float end = start + step.GetDuration();
                    timings?.Add((start + step.Delay, end));
                    duration = Mathf.Max(duration, end);
                }

                return duration;
            }
            finally
            {
                measuring = false;
            }
        }

        public virtual void ResetToInitialState()
        {
            if (resetting)
                return;

            resetting = true;
            try
            {
                progress = -1.0f;
                for (int i = animationSteps.Length - 1; i >= 0; i--)
                    animationSteps[i]?.ResetToInitialState();
            }
            finally
            {
                resetting = false;
            }
        }

        public void ClearPlayingSequence()
        {
            Kill();
            Playback = null;
            completion = null;
        }

        public void StopAndRestore()
        {
            ISequencePlayback current = Playback;
            ClearPlayingSequence();
            current?.Restore();
        }

        public void SetAutoplayMode(AutoplayType autoplayType)
        {
            autoplayMode = autoplayType;
        }

        public void SetPlayOnAwake(bool targetPlayOnAwake)
        {
            if (targetPlayOnAwake)
                autoplayMode = AutoplayType.Awake;
            else
                autoplayMode = AutoplayType.Nothing;
        }

        public void SetPauseOnAwake(bool targetPauseOnAwake)
        {
            startPaused = targetPauseOnAwake;
        }

        public void SetTimeScaleIndependent(bool targetTimeScaleIndependent)
        {
            timeScaleIndependent = targetTimeScaleIndependent;
        }

        public void SetPlayType(PlayType targetPlayType)
        {
            playType = targetPlayType;
        }

        public void SetUpdateType(UpdateType targetUpdateType)
        {
            updateType = targetUpdateType;
        }

        public void SetAutoKill(bool targetAutoKill)
        {
            autoKill = targetAutoKill;
        }

        public void SetLoops(int targetLoops)
        {
            loops = targetLoops;
        }

        private void OnDidApplyAnimationProperties()
        {
            if (!Application.isPlaying)
                return;

            if (progress < 0)
                return;

            SetProgress(progress);
        }

#if UNITY_EDITOR
        // Unity Event Function called when component is added or reset.
        private void Reset()
        {
            requiresReset = true;
        }

        // Used by the CustomEditor so it knows when to reset to the defaults.
        public bool IsResetRequired()
        {
            return requiresReset;
        }

        // Called by the CustomEditor once the reset has been completed 
        public void ResetComplete()
        {
            requiresReset = false;
        }
#endif
        public bool TryGetStepAtIndex<T>(int index, out T result) where T : AnimationStepBase
        {
            if ((uint)index >= (uint)animationSteps.Length)
            {
                result = null;
                return false;
            }

            result = animationSteps[index] as T;
            return result != null;
        }

        public void ReplaceTarget<T>(GameObject targetGameObject) where T : GameObjectAnimationStep
        {
            for (int i = animationSteps.Length - 1; i >= 0; i--)
            {
                AnimationStepBase animationStepBase = animationSteps[i];
                if (animationStepBase == null)
                    continue;

                if (animationStepBase is not T gameObjectAnimationStep)
                    continue;

                gameObjectAnimationStep.SetTarget(targetGameObject);
            }
        }

        public void ReplaceTargets(params (GameObject original, GameObject target)[] replacements)
        {
            for (int i = 0; i < replacements.Length; i++)
            {
                (GameObject original, GameObject target) replacement = replacements[i];
                ReplaceTargets(replacement.original, replacement.target);
            }
        }

        public void ReplaceTargets(GameObject originalTarget, GameObject newTarget)
        {
            for (int i = animationSteps.Length - 1; i >= 0; i--)
            {
                AnimationStepBase animationStepBase = animationSteps[i];
                if (animationStepBase == null)
                    continue;
                
                if(animationStepBase is not GameObjectAnimationStep gameObjectAnimationStep)
                    continue;

                if (gameObjectAnimationStep.Target == originalTarget)
                    gameObjectAnimationStep.SetTarget(newTarget);
            }
        }

#if UNITASK_ENABLED
        public async UniTask PlayAsync()
        {
            await PlayEnumerator().ToUniTask(this);
        }
#endif
    }
}
