using System;
#if DOTWEEN || DOTWEEN_ENABLED
using DG.Tweening;
#endif
using UnityEngine;
using UnityEngine.UIElements;

namespace BrunoMikoski.AnimationSequencer
{
    [Serializable]
    public abstract class VisualElementAction : DOTweenActionBase
    {
        public sealed override Type TargetComponentType => typeof(UIDocument);

        [SerializeField]
        [Tooltip("The UXML name of a visual element. Leave empty to animate the document root.")]
        private string elementName;
        public string ElementName
        {
            get => elementName;
            set => elementName = value;
        }

        public bool TryGetElement(GameObject target, out VisualElement element)
        {
            element = null;
            if (!target.TryGetComponent(out UIDocument document))
                return false;

            element = document.rootVisualElement;
            if (element == null)
                return false;

            if (!string.IsNullOrEmpty(elementName))
                element = element.Q(elementName);

            return element != null;
        }

        public override bool TryGetIssue(GameObject target, out string issue)
        {
            if (TryGetElement(target, out _))
                return base.TryGetIssue(target, out issue);

            issue = $"Enable the UI Document on {target.name} and check the element name '{elementName}'.";
            return true;
        }

#if DOTWEEN || DOTWEEN_ENABLED
        private VisualElement previousTarget;

        protected sealed override Tweener GenerateTween_Internal(GameObject target, float duration)
        {
            if (!TryGetElement(target, out previousTarget))
                throw new InvalidOperationException($"Cannot resolve '{elementName}' on {target.name}.");

            return CreateTween(previousTarget, duration);
        }

        protected abstract Tweener CreateTween(VisualElement element, float duration);
        protected abstract void Restore(VisualElement element);

        public sealed override void ResetToInitialState()
        {
            // Restore the original inline value, including an unset style that inherits from USS.
            if (previousTarget != null)
                Restore(previousTarget);

            previousTarget = null;
        }
#endif
    }

    [Serializable]
    public sealed class VisualElementOpacityAction : VisualElementAction
    {
        public override string DisplayName => "Element Opacity";

        [SerializeField]
        [Range(0, 1)]
        private float opacity;
        public float Opacity
        {
            get => opacity;
            set => opacity = value;
        }

#if DOTWEEN || DOTWEEN_ENABLED
        private StyleFloat original;

        protected override Tweener CreateTween(VisualElement element, float duration)
        {
            original = element.style.opacity;
            return DOTween.To(() => element.resolvedStyle.opacity, value => element.style.opacity = value, opacity, duration);
        }

        protected override void Restore(VisualElement element) => element.style.opacity = original;
#endif
    }

    [Serializable]
    public sealed class VisualElementTranslateAction : VisualElementAction
    {
        public override string DisplayName => "Element Translate";

        [SerializeField]
        [Tooltip("Translation in UI Toolkit points. Positive Y moves down.")]
        private Vector2 translation;
        public Vector2 Translation
        {
            get => translation;
            set => translation = value;
        }

#if DOTWEEN || DOTWEEN_ENABLED
        private StyleTranslate original;

        protected override Tweener CreateTween(VisualElement element, float duration)
        {
            original = element.style.translate;
            float z = element.resolvedStyle.translate.z;
            return DOTween.To(() => (Vector2)element.resolvedStyle.translate,
                value => element.style.translate = new Translate(value.x, value.y, z), translation, duration);
        }

        protected override void Restore(VisualElement element) => element.style.translate = original;
#endif
    }

    [Serializable]
    public sealed class VisualElementScaleAction : VisualElementAction
    {
        public override string DisplayName => "Element Scale";

        [SerializeField]
        private Vector2 scale = Vector2.one;
        public Vector2 Scale
        {
            get => scale;
            set => scale = value;
        }

#if DOTWEEN || DOTWEEN_ENABLED
        private StyleScale original;

        protected override Tweener CreateTween(VisualElement element, float duration)
        {
            original = element.style.scale;
            float z = element.resolvedStyle.scale.value.z;
            return DOTween.To(() => (Vector2)element.resolvedStyle.scale.value,
                value => element.style.scale = new Scale(new Vector3(value.x, value.y, z)), scale, duration);
        }

        protected override void Restore(VisualElement element) => element.style.scale = original;
#endif
    }
}
