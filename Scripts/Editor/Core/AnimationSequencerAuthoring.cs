using System;
using UnityEditor;
using UnityEngine;

namespace BrunoMikoski.AnimationSequencer
{
    public static class AnimationSequencerAuthoring
    {
        public static void Append(AnimationSequencerController controller, AnimationStepBase step)
        {
            using SerializedObject data = new SerializedObject(controller);
            SerializedProperty steps = data.FindProperty("animationSteps");
            Insert(steps, steps.arraySize, step);
        }

        internal static void Insert(SerializedProperty array, int index, object value)
        {
            array.InsertArrayElementAtIndex(index);
            array.GetArrayElementAtIndex(index).managedReferenceValue = value;
            array.serializedObject.ApplyModifiedProperties();
        }

        internal static void Duplicate(SerializedProperty array, int index)
        {
            if (!(array.GetArrayElementAtIndex(index).managedReferenceValue is AnimationStepBase original))
                return;

            Insert(array, index + 1, Clone(original));
        }

        internal static AnimationStepBase Clone(AnimationStepBase original)
        {
            AnimationStepBase copy = (AnimationStepBase)Activator.CreateInstance(original.GetType());
            EditorUtility.CopySerializedManagedFieldsOnly(original, copy);
            return copy;
        }

        public static void ApplyDefaults(AnimationSequencerController controller)
        {
            if (!controller.IsResetRequired())
                return;

            AnimationControllerDefaults settings = AnimationControllerDefaults.Instance;
            controller.SetAutoplayMode(settings.AutoplayMode);
            controller.SetPauseOnAwake(settings.PauseOnAwake);
            controller.SetTimeScaleIndependent(settings.TimeScaleIndependent);
            controller.SetPlayType(settings.PlayType);
            controller.SetUpdateType(settings.UpdateType);
            controller.SetAutoKill(settings.AutoKill);
            controller.SetLoops(settings.Loops);
            controller.ResetComplete();
        }

        internal static AnimationStepBase NewStep(Type type, GameObject target)
        {
            AnimationStepBase step = (AnimationStepBase)Activator.CreateInstance(type);
            if (step is GameObjectAnimationStep animation)
                animation.Target = target;
            else if (step is SetGameObjectActiveStep active)
                active.TargetGameObject = target;
            else if (step is PlayParticleSystemAnimationStep particles && target.TryGetComponent(out ParticleSystem system))
                particles.ParticleSystem = system;

            return step;
        }

        internal static DOTweenActionBase NewAction(Type type, DOTweenAnimationStep step)
        {
            AnimationControllerDefaults defaults = AnimationControllerDefaults.Instance;
            DOTweenActionBase action = (DOTweenActionBase)Activator.CreateInstance(type);
            action.Direction = defaults.DefaultDirection;
            action.IsRelative = defaults.UseRelative;
            CustomEase ease = defaults.DefaultEasing;
            if (step.TryGetActionAtIndex(step.Actions.Length - 1, out DOTweenActionBase previous))
            {
                if (defaults.PreferUsingPreviousDirection)
                    action.Direction = previous.Direction;

                if (defaults.PreferUsingPreviousRelativeValue)
                    action.IsRelative = previous.IsRelative;

                if (defaults.PreferUsingPreviousActionEasing)
                    ease = previous.Ease;
            }

            // Sharing the inline ease lets the second serialized field overwrite edits to the first.
            action.Ease = new CustomEase();
            EditorUtility.CopySerializedManagedFieldsOnly(ease, action.Ease);

            return action;
        }
    }
}
