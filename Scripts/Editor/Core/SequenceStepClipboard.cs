using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace BrunoMikoski.AnimationSequencer
{
    internal static class SequenceStepClipboard
    {
        internal enum PasteMode
        {
            Insert,
            Replace,
            KeepTarget
        }

        private static AnimationStepBase snapshot;
        private static bool targetsSelf;

        internal static bool HasStep => snapshot != null;

        internal static bool CanKeepTarget(AnimationStepBase destination)
        {
            if (!(snapshot is DOTweenAnimationStep))
                return false;

            return destination is DOTweenAnimationStep;
        }

        internal static void Copy(AnimationStepBase step, GameObject owner)
        {
            snapshot = AnimationSequencerAuthoring.Clone(step);
            targetsSelf = step is GameObjectAnimationStep animation && animation.Target == owner;
        }

        internal static int Paste(SerializedProperty steps, int index, PasteMode mode)
        {
            AnimationSequencerController destination = (AnimationSequencerController)steps.serializedObject.targetObject;
            AnimationStepBase copy = AnimationSequencerAuthoring.Clone(snapshot);
            if (mode == PasteMode.KeepTarget)
            {
                DOTweenAnimationStep current = (DOTweenAnimationStep)destination.AnimationSteps[index];
                ((DOTweenAnimationStep)copy).Target = current.Target;
            }
            else if (targetsSelf)
                ((GameObjectAnimationStep)copy).Target = destination.gameObject;

            if (mode == PasteMode.Insert)
                steps.InsertArrayElementAtIndex(index);

            SerializedProperty slot = steps.GetArrayElementAtIndex(index);
            slot.managedReferenceValue = copy;
            int cleared = ClearForeignSceneReferences(slot, destination.gameObject);
            steps.serializedObject.ApplyModifiedProperties();
            return cleared;
        }

        private static int ClearForeignSceneReferences(SerializedProperty step, GameObject destination)
        {
            // Custom actions and UnityEvents can also hold scene references. Walk only the pasted subtree.
            using SerializedProperty field = step.Copy();
            int depth = step.depth;
            int cleared = 0;
            HashSet<long> visited = new HashSet<long>();
            bool descend = true;
            while (field.Next(descend) && field.depth > depth)
            {
                descend = field.propertyType == SerializedPropertyType.Generic;
                if (field.propertyType == SerializedPropertyType.ManagedReference)
                    descend = visited.Add(field.managedReferenceId);

                if (field.propertyType != SerializedPropertyType.ObjectReference)
                    continue;

                Object value = field.objectReferenceValue;
                if (value == null || EditorUtility.IsPersistent(value))
                    continue;

                if (value is Component component)
                    value = component.gameObject;

                if (value is GameObject target && target.scene != destination.scene)
                {
                    field.objectReferenceValue = null;
                    cleared++;
                }
            }

            return cleared;
        }
    }
}
