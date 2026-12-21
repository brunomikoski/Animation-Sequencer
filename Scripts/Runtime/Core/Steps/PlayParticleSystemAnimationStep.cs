using System;
#if DOTWEEN || DOTWEEN_ENABLED
using DG.Tweening;
#endif
using UnityEngine;

namespace BrunoMikoski.AnimationSequencer
{
    [Serializable]
    public sealed class PlayParticleSystemAnimationStep : AnimationStepBase
    {
        [SerializeField]
        private ParticleSystem particleSystem;
        public ParticleSystem ParticleSystem
        {
            get => particleSystem;
            set => particleSystem = value;
        }

        [SerializeField]
        [Min(0)]
        private float duration = 1;
        public float Duration
        {
            get => duration;
            set => duration = value;
        }

        [SerializeField]
        private bool stopEmittingWhenOver;
        public bool StopEmittingWhenOver
        {
            get => stopEmittingWhenOver;
            set => stopEmittingWhenOver = value;
        }

        public override string DisplayName => "Play Particle System";

        public override float GetDuration() => Delay + duration;

        public override bool TryGetIssue(out string issue)
        {
            issue = "Assign a particle system.";
            return particleSystem == null;
        }

#if DOTWEEN || DOTWEEN_ENABLED
#if UNITY_EDITOR
        private sealed class ParticleSnapshot
        {
            private readonly ParticleSystem system;
            private readonly ParticleSystem.PlaybackState playback;
            private readonly ParticleSystem.Particle[] particles;
            private readonly ParticleSystem.Trails trails;
            private readonly bool playing;
            private readonly bool stopped;

            internal ParticleSnapshot(ParticleSystem system)
            {
                this.system = system;
                playing = system.isPlaying;
                stopped = system.isStopped;
                playback = system.GetPlaybackState();
                particles = new ParticleSystem.Particle[system.particleCount];
                system.GetParticles(particles);
                if (system.trails.enabled)
                    trails = system.GetTrails();
            }

            internal void Restore()
            {
                if (system == null)
                    return;

                if (stopped)
                    system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);

                system.SetPlaybackState(playback);
                if (!system.trails.enabled)
                    system.SetParticles(particles);
                else
                {
#if UNITY_6000_3_OR_NEWER
                    system.SetParticlesAndTrails(particles, trails);
#else
                    system.SetParticles(particles);
                    system.SetTrails(trails);
#endif
                }
                if (playing)
                    system.Play(false);
            }
        }

        private ParticleSnapshot[] snapshots;
        private float simulatedTime;

        private void Simulate(float time)
        {
            if (particleSystem == null)
                return;

            bool restart = simulatedTime == 0 || time < simulatedTime;
            float delta = time;
            if (!restart)
                delta -= simulatedTime;

            particleSystem.Simulate(delta, true, restart, false);
            simulatedTime = time;
        }
#endif

        public override void AddTweenToSequence(Sequence animationSequence)
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                ParticleSystem[] systems = particleSystem.GetComponentsInChildren<ParticleSystem>(true);
                snapshots = Array.ConvertAll(systems, system => new ParticleSnapshot(system));
                simulatedTime = 0;
                AppendOrJoin(animationSequence, DOTween.To(() => 0f, Simulate, duration, duration).SetEase(Ease.Linear));
                return;
            }
#endif

            Sequence sequence = DOTween.Sequence().AppendCallback(PlayParticles);
            sequence.AppendInterval(duration);
            if (stopEmittingWhenOver)
                sequence.AppendCallback(StopParticles);

            AppendOrJoin(animationSequence, sequence);
        }

        private void PlayParticles()
        {
            if (!IsSeekingSilently)
                particleSystem.Play();
        }

        private void StopParticles()
        {
            if (!IsSeekingSilently)
                particleSystem.Stop();
        }
#endif

        public override void ResetToInitialState()
        {
#if UNITY_EDITOR && (DOTWEEN || DOTWEEN_ENABLED)
            if (snapshots == null)
                return;

            foreach (ParticleSnapshot snapshot in snapshots)
                snapshot.Restore();

            snapshots = null;
#endif
        }

        public void SetTarget(ParticleSystem newTarget)
        {
            particleSystem = newTarget;
        }

        public override string GetDisplayNameForEditor(int index)
        {
            string display = "NULL";
            if (particleSystem != null)
                display = particleSystem.name;
            return $"{index}. Play {display} particle system";
        }

    }
}
