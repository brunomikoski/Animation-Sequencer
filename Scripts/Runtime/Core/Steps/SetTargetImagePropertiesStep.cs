using System;
using UnityEngine;
using UnityEngine.UI;

namespace BrunoMikoski.AnimationSequencer
{
    [Serializable]
    public sealed class SetTargetImagePropertiesStep : SetTargetStep
    {
        [SerializeField]
        private Image targetGraphic;

        [SerializeField] 
        private Color targetColor = Color.white;
        [SerializeField]
        private Sprite targetSprite;
        [SerializeField] 
        private Material targetMaterial;

        private Color originalColor = Color.white;
        private Material originalMaterial;
        private Sprite originalSprite;

        public override string DisplayName => "Set Target Image Properties";
        public override UnityEngine.Object Target => targetGraphic;

        public override void Capture()
        {
            originalColor = targetGraphic.color;
            originalSprite = targetGraphic.sprite;
            originalMaterial = targetGraphic.material;
            if (originalMaterial == targetGraphic.defaultMaterial)
                originalMaterial = null;
        }

        public override void Apply()
        {
            targetGraphic.color = targetColor;
            if (targetSprite != null)
                targetGraphic.sprite = targetSprite;

            if (targetMaterial != null)
                targetGraphic.material = targetMaterial;
        }

        public override void ResetToInitialState()
        {
            if (targetGraphic == null)
                return;

            targetGraphic.color = originalColor;
            if (targetSprite != null)
                targetGraphic.sprite = originalSprite;

            if (targetMaterial != null)
                targetGraphic.material = originalMaterial;
        }

        public override string GetDisplayNameForEditor(int index)
        {
            string display = "NULL";
            if (targetGraphic != null)
                display = targetGraphic.name;
            
            return $"{index}. Set {display}(Image) Properties";
        } 
    }
}
