using System;
#if DOTWEEN || DOTWEEN_ENABLED
using DG.Tweening;
#endif
using UnityEngine;

namespace BrunoMikoski.AnimationSequencer
{
    [Serializable]
    public abstract class ComponentTweenAction<T> : DOTweenActionBase where T : Component
    {
        private GameObject owner;
        private T component;
        public sealed override Type TargetComponentType => typeof(T);

        internal sealed override bool PrepareTarget(GameObject target)
        {
            if (ReferenceEquals(target, owner) && component != null)
                return true;

            owner = target;
            return target.TryGetComponent(out component);
        }

#if DOTWEEN || DOTWEEN_ENABLED
        // Validation may resolve a new target while the previous one still needs to be restored.
        protected T PreviousTarget { get; private set; }

        protected sealed override Tweener GenerateTween_Internal(GameObject target, float duration)
        {
            if (!PrepareTarget(target))
                throw new InvalidOperationException($"{target.name} requires {typeof(T).Name}.");

            PreviousTarget = component;
            return CreateTween(component, duration);
        }

        protected abstract Tweener CreateTween(T target, float duration);
#endif
    }
}
