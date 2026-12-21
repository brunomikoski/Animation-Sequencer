using System;
#if DOTWEEN || DOTWEEN_ENABLED
using DG.Tweening;
#endif
using UnityEngine;

namespace BrunoMikoski.AnimationSequencer
{
    [Serializable]
    public abstract class DOTweenActionBase
    {
        public enum AnimationDirection
        {
            To, 
            From
        }
        
        
        [SerializeField]
        protected AnimationDirection direction;
        public AnimationDirection Direction
        {
            get => direction;
            set => direction = value;
        }

        [SerializeField]
        protected CustomEase ease = CustomEase.InOutCirc;
        public CustomEase Ease
        {
            get => ease;
            set => ease = value;
        }

        [SerializeField]
        protected bool isRelative;
        public bool IsRelative
        {
            get => isRelative;
            set => isRelative = value;
        }

        public virtual Type TargetComponentType { get; }
        public abstract string DisplayName { get; }

        public bool CanApplyTo(GameObject target)
        {
            if (target == null)
                return false;

            return HasRequiredComponent(target);
        }

        internal virtual bool PrepareTarget(GameObject target) => HasRequiredComponent(target);

        private bool HasRequiredComponent(GameObject target)
        {
            if (TargetComponentType == null)
                return true;

            if (TargetComponentType == typeof(Transform))
                return true;

            return target.TryGetComponent(TargetComponentType, out _);
        }

        public virtual bool TryGetIssue(GameObject target, out string issue) => TryGetIssue(out issue);

        public virtual bool TryGetIssue(out string issue)
        {
            issue = string.Empty;
            if (ease == null || ease.UseCustomCurve && (ease.Curve == null || ease.Curve.length == 0))
                issue = "Choose an ease or add keys to the custom curve.";

            return issue.Length > 0;
        }

#if DOTWEEN || DOTWEEN_ENABLED
        protected abstract Tweener GenerateTween_Internal(GameObject target, float duration);

        public Tween GenerateTween(GameObject target, float duration)
        {
            Tweener tween = GenerateTween_Internal(target, duration);
            if (tween == null)
                throw new InvalidOperationException($"{DisplayName} did not create a tween.");

            if (direction == AnimationDirection.From)
                // tween.SetRelative() does not work for From variant of "Move To Anchored Position", it must be set
                // here instead. Not sure if this is a bug in DOTween or expected behaviour...
                tween.From(isRelative: isRelative);

            tween.SetEase(ease);
            tween.SetRelative(isRelative);
            return tween;
        }

#endif
        public virtual void ResetToInitialState()
        {
        }
    }
}
