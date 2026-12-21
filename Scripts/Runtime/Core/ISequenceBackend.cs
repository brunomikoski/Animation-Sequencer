namespace BrunoMikoski.AnimationSequencer
{
    public interface ISequenceBackend
    {
        ISequencePlayback Create(AnimationSequencerController controller);
        float Evaluate(CustomEase ease, float time, float duration, float overshootOrAmplitude);
    }

    public interface ISequencePlayback
    {
        bool IsActive { get; }
        bool IsPlaying { get; }
        bool IsBackwards { get; }
        float Duration { get; }
        float Position { get; }
        float Speed { get; set; }

        void Play(bool backwards);
        void Pause();
        void Seek(float seconds, bool andPlay, bool withCallbacks);
        void Complete();
        void Rewind(bool includeDelay);
        void Kill(bool complete);
        void Restore();
        void Tick(float seconds);
    }
}
