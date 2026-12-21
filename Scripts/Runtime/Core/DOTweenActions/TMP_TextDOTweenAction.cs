#if TMP_ENABLED
using System;
#if DOTWEEN || DOTWEEN_ENABLED
using DG.Tweening;
using DG.Tweening.Core;
using DG.Tweening.Plugins.Options;
#endif
using TMPro;
using UnityEngine;

namespace BrunoMikoski.AnimationSequencer
{

    [Serializable]
    public sealed class TMP_TextDOTweenAction : ComponentTweenAction<TMP_Text>
    {
        public override string DisplayName => "TMP Text";

        [SerializeField]
        private string text;
        public string Text
        {
            get => text;
            set => text = value;
        }

        [SerializeField]
        private bool richText;
        public bool RichText
        {
            get => richText;
            set => richText = value;
        }

        [SerializeField]
        private ScrambleMode scrambleMode = ScrambleMode.None;
        public ScrambleMode ScrambleMode
        {
            get => scrambleMode;
            set => scrambleMode = value;
        }
        
#if DOTWEEN || DOTWEEN_ENABLED
        
        private string previousText;

        protected override Tweener CreateTween(TMP_Text tmpTextComponent, float duration)
        {
            previousText = tmpTextComponent.text;
            TweenerCore<string, string, StringOptions> tween = tmpTextComponent.DOText(text, duration, richText, scrambleMode);
            return tween;
        }

        public override void ResetToInitialState()
        {
            if (PreviousTarget == null)
                return;
            
            PreviousTarget.text = previousText;
        }
#endif
    }
}
#endif
