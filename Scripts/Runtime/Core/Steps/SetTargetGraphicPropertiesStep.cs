using System;
using UnityEngine;
using UnityEngine.UI;

namespace BrunoMikoski.AnimationSequencer
{
    [Serializable]
    public sealed class SetTargetGraphicPropertiesStep : SetTargetStep
    {
        [SerializeField]
        private Graphic targetGraphic;

        [SerializeField] 
        private Color targetColor = Color.white;

        private Color originalColor;
        
        public override string DisplayName => "Set Target Graphic Properties";
        public override UnityEngine.Object Target => targetGraphic;

        public override void Capture()
        {
            originalColor = targetGraphic.color;
        }

        public override void Apply()
        {
            targetGraphic.color = targetColor;
        }

        public override void ResetToInitialState()
        {
            if (targetGraphic == null)
                return;

            targetGraphic.color = originalColor;
        }

        public override string GetDisplayNameForEditor(int index)
        {
            string display = "NULL";
            if (targetGraphic != null)
                display = targetGraphic.name;
            
            return $"{index}. Set {display} Properties";
        } 
    }
}
