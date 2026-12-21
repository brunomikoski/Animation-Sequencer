using System;
using UnityEngine;

namespace BrunoMikoski.AnimationSequencer
{
    [Serializable]
    public abstract class GameObjectAnimationStep : AnimationStepBase
    {
        [SerializeField]
        protected GameObject target;
        public GameObject Target
        {
            get => target;
            set => target = value;
        }

        [SerializeField]
        [Min(0)]
        protected float duration = 1;
        public float Duration
        {
            get => duration;
            set => duration = value;
        }

        public override float GetDuration() => Delay + duration;

        public void SetTarget(GameObject newTarget)
        {
            target = newTarget;
        }
    }
}
