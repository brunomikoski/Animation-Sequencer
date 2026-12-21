using System;
using UnityEngine;

namespace BrunoMikoski.AnimationSequencer
{
    [Serializable]
    public sealed class SetTargetCanvasGroupPropertiesStep : SetTargetStep
    {
        [SerializeField]
        private CanvasGroup targetCanvasGroup;

        [SerializeField] 
        private float targetAlpha = 1f;

        private float originalAlpha;
        
        public override string DisplayName => "Set Target Canvas Group Properties";
        public override UnityEngine.Object Target => targetCanvasGroup;

        public override void Capture()
        {
            originalAlpha = targetCanvasGroup.alpha;
        }

        public override void Apply()
        {
            targetCanvasGroup.alpha = targetAlpha;
        }

        public override void ResetToInitialState()
        {
            if (targetCanvasGroup == null)
                return;

            targetCanvasGroup.alpha = originalAlpha;
        }

        public override string GetDisplayNameForEditor(int index)
        {
            string display = "NULL";
            if (targetCanvasGroup != null)
                display = targetCanvasGroup.name;
            
            return $"{index}. Set {display} Properties";
        } 
    }
}
