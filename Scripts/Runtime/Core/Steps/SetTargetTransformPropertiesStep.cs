using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace BrunoMikoski.AnimationSequencer
{
    [Serializable]
    public sealed class SetTargetTransformPropertiesStep : SetTargetStep
    {
        public override string DisplayName => "Set Target Transform Properties";
        [FormerlySerializedAs("targetGameObject")]
        [SerializeField]
        private Transform targetTransform;
        
        [SerializeField]
        private bool useLocal;
        [SerializeField]
        private Vector3 position;
        [SerializeField] 
        private Vector3 eulerAngles;
        [SerializeField] 
        private Vector3 scale = Vector3.one;

        private Vector3 originalPosition;
        private Quaternion originalRotation;
        private Vector3 originalScale;
        
        public override UnityEngine.Object Target => targetTransform;

        public override void Capture()
        {
            originalPosition = targetTransform.localPosition;
            originalRotation = targetTransform.localRotation;
            originalScale = targetTransform.localScale;
        }

        public override void Apply()
        {
            if (useLocal)
                targetTransform.SetLocalPositionAndRotation(position, Quaternion.Euler(eulerAngles));
            else
                targetTransform.SetPositionAndRotation(position, Quaternion.Euler(eulerAngles));

            targetTransform.localScale = scale;
        }

        public override void ResetToInitialState()
        {
            if (targetTransform == null)
                return;

            targetTransform.SetLocalPositionAndRotation(originalPosition, originalRotation);
            targetTransform.localScale = originalScale;
        }

        public override string GetDisplayNameForEditor(int index)
        {
            string display = "NULL";
            if (targetTransform != null)
                display = targetTransform.name;
            
            return $"{index}. Set {display} Transform Properties";
        }   
    }
}
