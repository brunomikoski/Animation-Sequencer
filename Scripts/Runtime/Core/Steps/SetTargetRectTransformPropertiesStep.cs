using System;
using UnityEngine;

namespace BrunoMikoski.AnimationSequencer
{
    [Serializable]
    public sealed class SetTargetRectTransformPropertiesStep : SetTargetStep
    {
        public override string DisplayName => "Set Target RectTransform Properties";
        [SerializeField]
        private RectTransform targetRectTransform;
        
        [SerializeField]
        private bool useLocal;
        [SerializeField]
        private Vector3 position;
        [SerializeField] 
        private Vector3 eulerAngles;
        [SerializeField] 
        private Vector3 scale = Vector3.one;

        [SerializeField] 
        private Vector2 anchorMin =  new Vector2(0.5f, 0.5f);
        [SerializeField] 
        private Vector2 anchorMax =  new Vector2(0.5f, 0.5f);
        [SerializeField] 
        private Vector2 anchoredPosition;
        [SerializeField] 
        private Vector2 sizeDelta;
        [SerializeField] 
        private Vector2 pivot = new Vector2(0.5f, 0.5f);

        private Vector3 originalPosition;
        private Quaternion originalRotation;
        private Vector3 originalScale;
        private Vector2 originalAnchorMin;
        private Vector2 originalAnchorMax;
        private Vector2 originalSizeDelta;
        private Vector2 originalPivot;
        
        public override UnityEngine.Object Target => targetRectTransform;

        public override void Capture()
        {
            originalPosition = targetRectTransform.anchoredPosition3D;
            originalRotation = targetRectTransform.localRotation;
            originalScale = targetRectTransform.localScale;
            originalAnchorMin = targetRectTransform.anchorMin;
            originalAnchorMax = targetRectTransform.anchorMax;
            originalSizeDelta = targetRectTransform.sizeDelta;
            originalPivot = targetRectTransform.pivot;
        }

        public override void Apply()
        {
            if (useLocal)
                targetRectTransform.SetLocalPositionAndRotation(position, Quaternion.Euler(eulerAngles));
            else
                targetRectTransform.SetPositionAndRotation(position, Quaternion.Euler(eulerAngles));

            targetRectTransform.localScale = scale;
            targetRectTransform.anchorMin = anchorMin;
            targetRectTransform.anchorMax = anchorMax;
            targetRectTransform.pivot = pivot;
            targetRectTransform.sizeDelta = sizeDelta;
            targetRectTransform.anchoredPosition = anchoredPosition;
        }

        public override void ResetToInitialState()
        {
            if (targetRectTransform == null)
                return;

            targetRectTransform.anchorMin = originalAnchorMin;
            targetRectTransform.anchorMax = originalAnchorMax;
            targetRectTransform.pivot = originalPivot;
            targetRectTransform.sizeDelta = originalSizeDelta;
            targetRectTransform.anchoredPosition3D = originalPosition;
            targetRectTransform.localRotation = originalRotation;
            targetRectTransform.localScale = originalScale;
        }

        public override string GetDisplayNameForEditor(int index)
        {
            string display = "NULL";
            if (targetRectTransform != null)
                display = targetRectTransform.name;
            
            return $"{index}. Set {display}(RectTransform) Properties";
        }  

    }
}
