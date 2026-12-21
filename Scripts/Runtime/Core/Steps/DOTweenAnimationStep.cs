using System;
using System.Text;
#if DOTWEEN || DOTWEEN_ENABLED
using DG.Tweening;
#endif
using UnityEngine;

namespace BrunoMikoski.AnimationSequencer
{
    [Serializable]
    public sealed class DOTweenAnimationStep : GameObjectAnimationStep
    {
        public override string DisplayName => "Tween Target";

        [SerializeField]
        [Min(-1)]
        private int loopCount;
        public int LoopCount
        {
            get => loopCount;
            set => loopCount = value;
        }

        public int EffectiveLoopCount
        {
            get
            {
                if (loopCount != -1)
                    return Mathf.Max(1, loopCount);

                if (!Application.isPlaying)
                    return 10;

                // A nested DOTween sequence cannot loop forever.
                return int.MaxValue;
            }
        }

        [SerializeField]
        private LoopType loopType;
        public LoopType LoopType
        {
            get => loopType;
            set => loopType = value;
        }

        [SerializeReference]
        private DOTweenActionBase[] actions = Array.Empty<DOTweenActionBase>();
        public DOTweenActionBase[] Actions
        {
            get => actions;
            set => actions = value ?? Array.Empty<DOTweenActionBase>();
        }

        public override float GetDuration() => (Delay + duration) * EffectiveLoopCount;

        public override bool TryGetIssue(out string issue)
        {
            if (target == null)
            {
                issue = "Assign a target to animate.";
                return true;
            }

            if (actions.Length == 0)
            {
                issue = "Add an action to this step.";
                return true;
            }

            foreach (DOTweenActionBase action in actions)
            {
                if (action == null)
                {
                    issue = "An action is missing. Restore its script or remove it.";
                    return true;
                }

                if (!action.PrepareTarget(target))
                {
                    issue = $"{action.DisplayName} requires {action.TargetComponentType.Name} on {target.name}.";
                    return true;
                }

                if (action.TryGetIssue(target, out issue))
                    return true;
            }

            issue = string.Empty;
            return false;
        }

#if DOTWEEN || DOTWEEN_ENABLED
        public override void AddTweenToSequence(Sequence animationSequence)
        {
            if (actions.Length == 0)
                return;

            if (actions.Length == 1 && EffectiveLoopCount == 1 && Delay == 0)
            {
                AppendOrJoin(animationSequence, actions[0].GenerateTween(target, duration));
                return;
            }

            Sequence sequence = DOTween.Sequence().SetRecyclable(true);
            try
            {
                foreach (DOTweenActionBase action in actions)
                    sequence.Join(action.GenerateTween(target, duration));

                sequence.SetLoops(EffectiveLoopCount, loopType);
                AppendOrJoin(animationSequence, sequence);
            }
            catch
            {
                DOTweenBackend.Release(sequence);
                throw;
            }
        }
#endif

        public override void ResetToInitialState()
        {
            for (int i = actions.Length - 1; i >= 0; i--)
                actions[i]?.ResetToInitialState();
        }

        public override string GetDisplayNameForEditor(int index)
        {
            StringBuilder label = new StringBuilder().Append(index).Append(". ");
            if (target != null)
                label.Append(target.name);
            else
                label.Append("Missing target");

            if (actions.Length > 0)
                label.Append(": ").Append(GetActionSummary());

            return label.ToString();
        }

        public string GetActionSummary()
        {
            StringBuilder label = new StringBuilder();
            for (int i = 0; i < actions.Length; i++)
            {
                if (i != 0)
                    label.Append(", ");

                label.Append(actions[i]?.DisplayName ?? "Missing action");
                if (actions[i] is VisualElementAction element && !string.IsNullOrEmpty(element.ElementName))
                    label.Append(" · ").Append(element.ElementName);
            }

            return label.ToString();
        }

        public bool TryGetActionAtIndex<T>(int index, out T result) where T : DOTweenActionBase
        {
            if ((uint)index >= (uint)actions.Length)
            {
                result = null;
                return false;
            }

            result = actions[index] as T;
            return result != null;
        }
    }
}
