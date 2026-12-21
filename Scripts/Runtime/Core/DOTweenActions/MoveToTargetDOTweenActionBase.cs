using System;
using UnityEngine;

namespace BrunoMikoski.AnimationSequencer
{
    [Serializable]
    public sealed class MoveToTargetDOTweenActionBase : MoveDOTweenActionBase
    {
        public override Type TargetComponentType => typeof(Transform);

        [SerializeField]
        private Transform target;
        public Transform Target
        {
            get => target;
            set => target = value;
        }

        [SerializeField]
        private bool useLocalPosition;
        public bool UseLocalPosition
        {
            get => useLocalPosition;
            set => useLocalPosition = value;
        }

        public override string DisplayName => "Move To Transform Position";

        public override bool TryGetIssue(out string issue)
        {
            if (target == null)
            {
                issue = "Assign a destination transform.";
                return true;
            }

            return base.TryGetIssue(out issue);
        }

        protected override Vector3 GetPosition()
        {
            if (useLocalPosition)
                return target.localPosition;
            return target.position;
        }
    }
}
