#if TMP_ENABLED
using System;
#if DOTWEEN || DOTWEEN_ENABLED
using DG.Tweening;
#endif
using TMPro;
using UnityEngine;

namespace BrunoMikoski.AnimationSequencer
{

    [Serializable]
    public sealed class TMP_FadeDOTweenAction : ComponentTweenAction<TMP_Text>
    {
        public override string DisplayName => "TMP Fade Text";

        [SerializeField]
        private float alpha;
        public float Alpha
        {
            get => alpha;
            set => alpha = value;
        }

#if DOTWEEN || DOTWEEN_ENABLED
        private float previousAlpha;

        protected override Tweener CreateTween(TMP_Text tmpTextComponent, float duration)
        {
            previousAlpha = tmpTextComponent.alpha;
            Tweener tween = tmpTextComponent.DOFade(alpha, duration);

            return tween;
        }

        public override void ResetToInitialState()
        {
            if (PreviousTarget == null)
                return;

            PreviousTarget.alpha = previousAlpha;
        }
#endif
    }
}
#endif
