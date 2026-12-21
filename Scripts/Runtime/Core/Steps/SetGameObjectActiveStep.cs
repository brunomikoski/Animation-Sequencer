using System;
using UnityEngine;

namespace BrunoMikoski.AnimationSequencer
{
    [Serializable]
    public sealed class SetGameObjectActiveStep : SetTargetStep
    {
        public override string DisplayName => "Set Game Object Active";

        [SerializeField]
        private GameObject targetGameObject;
        public GameObject TargetGameObject
        {
            get => targetGameObject;
            set => targetGameObject = value;
        }

        [SerializeField]
        private bool active;
        public bool Active
        {
            get => active;
            set => active = value;
        }

        private bool wasActive;

        public override UnityEngine.Object Target => targetGameObject;

        public override void Capture()
        {
            wasActive = targetGameObject.activeSelf;
        }

        public override void Apply()
        {
            targetGameObject.SetActive(active);
        }

        public override void ResetToInitialState()
        {
            if (targetGameObject == null)
                return;

            targetGameObject.SetActive(wasActive);
        }

        public override string GetDisplayNameForEditor(int index)
        {
            string display = "NULL";
            if (targetGameObject != null)
                display = targetGameObject.name;
            
            return $"{index}. Set {display} Active: {active}";
        }    
    }
}
