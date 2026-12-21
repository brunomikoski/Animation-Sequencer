#if !DOTWEEN && !DOTWEEN_ENABLED
namespace BrunoMikoski.AnimationSequencer
{
    // Preserve serialized numeric values when a project removes DOTween.
    public enum UpdateType { Normal, Late, Fixed, Manual }
    public enum LoopType { Restart, Yoyo, Incremental }
    public enum RotateMode { Fast, FastBeyond360, WorldAxisAdd, LocalAxisAdd }
    public enum PathType { Linear, CatmullRom, CubicBezier }
    public enum PathMode { Ignore, Full3D, TopDown2D, Sidescroller2D }
    public enum ScrambleMode { None, All, Uppercase, Lowercase, Numerals, Custom }
    public enum AxisConstraint { None = 0, X = 2, Y = 4, Z = 8, W = 16 }
    public enum Ease
    {
        Unset, Linear, InSine, OutSine, InOutSine, InQuad, OutQuad, InOutQuad,
        InCubic, OutCubic, InOutCubic, InQuart, OutQuart, InOutQuart,
        InQuint, OutQuint, InOutQuint, InExpo, OutExpo, InOutExpo,
        InCirc, OutCirc, InOutCirc, InElastic, OutElastic, InOutElastic,
        InBack, OutBack, InOutBack, InBounce, OutBounce, InOutBounce,
        Flash, InFlash, OutFlash, InOutFlash, INTERNAL_Zero, INTERNAL_Custom
    }
}
#endif
