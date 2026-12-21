using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace BrunoMikoski.AnimationSequencer
{
    internal sealed class SequencePreview : VisualElement
    {
        private static SequencePreview active;
        private readonly AnimationSequencerController owner;
        private readonly ToolbarButton play;
        private readonly ToolbarButton stop;
        private readonly ToolbarToggle loop;
        private readonly Toolbar controls;
        private readonly FloatField time;
        private readonly Label total;
        private readonly FloatField speed;
        private readonly Slider scrub;
        private readonly VisualElement ruler;
        private readonly Texture playIcon;
        private readonly Texture pauseIcon;
        private readonly Label[] ticks = new Label[5];
        private AnimationSequencerController preview;
        private double lastUpdate;
        private float duration;
        private float lastFraction = -1;
        private bool valid;
        private bool playing;
        private bool ticking;

        internal event Action<float> PositionChanged;
        internal event Action<bool> PreviewChanged;
        internal bool IsPreviewing => preview != null;

        private AnimationSequencerController Source
        {
            get
            {
                if (Application.isPlaying)
                    return owner;

                return preview;
            }
        }

        internal SequencePreview(AnimationSequencerController owner)
        {
            this.owner = owner;
            name = "Preview";
            playIcon = SequencerUI.Icon("PlayButton");
            pauseIcon = SequencerUI.Icon("PauseButton");
            controls = new Toolbar();
            controls.Add(SequencerUI.Tool("Animation.FirstKey", "Go to start (Home)", () => Seek(0)));
            controls.Add(SequencerUI.Tool("Animation.PrevKey", "Step back 1%", () => Step(-1)));
            play = SequencerUI.Tool("PlayButton", "Play or pause (Space)", TogglePlay);
            controls.Add(play);
            controls.Add(SequencerUI.Tool("Animation.NextKey", "Step forward 1%", () => Step(1)));
            controls.Add(SequencerUI.Tool("Animation.LastKey", "Go to end (End)", () => Seek(duration)));
            stop = SequencerUI.Tool("StopButton", "Stop and restore initial values (Esc)", Stop);
            controls.Add(stop);
            loop = new ToolbarToggle { name = "RepeatPreview", text = "Loop", tooltip = "Repeat preview without changing the sequence" };
            if (!Application.isPlaying)
                controls.Add(loop);
            controls.Add(new ToolbarSpacer { flex = true });
            time = new FloatField { name = "Time", isDelayed = true, formatString = "0.00", tooltip = "Position in seconds" };
            time.RegisterValueChangedCallback(evt => Seek(evt.newValue));
            controls.Add(time);
            total = new Label();
            total.AddToClassList("seq-total");
            controls.Add(total);
            controls.Add(new ToolbarSpacer { flex = true });
            speed = new FloatField { name = "Speed", value = 1, formatString = "0.##", tooltip = "Preview speed multiplier" };
            speed.RegisterValueChangedCallback(_ => ChangeSpeed());
            controls.Add(speed);
            controls.Add(new Label("×") { tooltip = speed.tooltip, name = "SpeedUnit" });
            Add(controls);

            ruler = new VisualElement { name = "Ruler" };
            for (int i = 0; i < ticks.Length; i++)
            {
                ticks[i] = SequencerUI.Caption(string.Empty);
                ruler.Add(ticks[i]);
            }

            Add(ruler);
            scrub = new Slider(0, 1) { name = "Scrub", tooltip = "Drag to preview" };
            scrub.RegisterValueChangedCallback(evt => Seek(evt.newValue * duration));
            Add(scrub);

            RegisterCallback<AttachToPanelEvent>(_ =>
            {
                if (Application.isPlaying)
                    StartTicking();
            });
            RegisterCallback<DetachFromPanelEvent>(_ => Dispose());
        }

        internal void Refresh(float seconds, bool canPlay)
        {
            valid = canPlay;
            bool restart = IsPreviewing && valid;
            float position = time.value;
            bool resume = playing;
            if (IsPreviewing)
                Stop();

            SetDuration(seconds);
            controls.SetEnabled(valid);
            scrub.SetEnabled(valid && duration > 0);
            UpdatePosition();
            if (!restart)
                return;

            Seek(Mathf.Min(position, duration));
            if (resume)
                TogglePlay();
        }

        private void SetDuration(float seconds)
        {
            if (duration == seconds && !string.IsNullOrEmpty(total.text))
                return;

            duration = seconds;
            total.text = $"/ {seconds:0.00} s";
            for (int i = 0; i < ticks.Length; i++)
                ticks[i].text = $"{i * seconds / 4:0.##}";
        }

        private bool TryBegin()
        {
            if (Application.isPlaying)
            {
                if (!owner.HasPlayback)
                {
                    owner.StopAndRestore();
                    owner.Play();
                }
            }
            else if (preview == null)
            {
                active?.Stop();
                active = this;
                EditorSceneManager.sceneSaving += OnSave;
                PrefabStage.prefabSaving += OnSavePrefab;
                EditorApplication.playModeStateChanged += OnModeChange;
                AssemblyReloadEvents.beforeAssemblyReload += Stop;
                AnimationSequencerController.PreviewEvents = AnimationSequencerSettings.GetInstance().InvokeEventsInEditMode;
                // Only copy the instructions. The referenced scene objects stay live and can be restored
                // even if an edit replaces the original managed references during a preview.
                GameObject host = EditorUtility.CreateGameObjectWithHideFlags("Sequence Preview", HideFlags.HideAndDontSave);
                preview = (AnimationSequencerController)host.AddComponent(owner.GetType());
                try
                {
                    EditorUtility.CopySerializedManagedFieldsOnly(owner, preview);
                    preview.Play();
                    if (!preview.HasPlayback)
                    {
                        Stop();
                        return false;
                    }

                    PreviewChanged?.Invoke(true);
                }
                catch
                {
                    Stop();
                    throw;
                }
            }

            if (!Source.HasPlayback)
                return false;

            ChangeSpeed();
            if (!float.IsInfinity(Source.Playback.Duration))
                SetDuration(Source.Playback.Duration);

            scrub.SetEnabled(duration > 0);
            return true;
        }

        private void ChangeSpeed()
        {
            speed.SetValueWithoutNotify(Mathf.Max(0, speed.value));
            if (Source != null && Source.HasPlayback)
                Source.Playback.Speed = owner.PlaybackSpeed * speed.value;
        }

        internal void TogglePlay()
        {
            if (!valid)
                return;

            if (Source != null && Source.IsPlaying)
            {
                Source.Pause();
                UpdatePosition();
                return;
            }

            if (!TryBegin())
                return;

            ISequencePlayback playback = Source.Playback;
            if (playback.IsBackwards && playback.Position <= 0)
                playback.Seek(duration, false, false);
            else if (!playback.IsBackwards && playback.Position >= duration)
                playback.Rewind(true);

            playback.Play(playback.IsBackwards);
            StartTicking();
            UpdatePosition();
        }

        internal void Seek(float seconds)
        {
            if (!valid)
                return;

            if (!TryBegin())
                return;

            Source.Playback.Seek(Mathf.Clamp(seconds, 0, duration), false, true);
            UpdatePosition();
            EditorApplication.QueuePlayerLoopUpdate();
        }

        internal void Step(int sign) => Seek(time.value + sign * duration * 0.01f);

        private void StartTicking()
        {
            lastUpdate = EditorApplication.timeSinceStartup;
            if (ticking)
                return;

            ticking = true;
            EditorApplication.update += Tick;
        }

        private void StopTicking()
        {
            if (!ticking)
                return;

            ticking = false;
            EditorApplication.update -= Tick;
        }

        private void Tick()
        {
            if (owner == null || panel == null)
            {
                Dispose();
                return;
            }

            if (preview != null && preview.IsPlaying)
            {
                double now = EditorApplication.timeSinceStartup;
                preview.Playback.Tick((float)(now - lastUpdate));
                lastUpdate = now;
                EditorApplication.QueuePlayerLoopUpdate();
                if (loop.value && duration > 0 && preview != null && !preview.IsPlaying)
                    TogglePlay();
            }

            UpdatePosition();
        }

        private void UpdatePosition()
        {
            AnimationSequencerController source = Source;
            bool live = source != null && source.HasPlayback;
            bool running = live && source.IsPlaying;
            if (playing != running)
            {
                playing = running;
                if (playing)
                    play.Q<Image>().image = pauseIcon;
                else
                    play.Q<Image>().image = playIcon;

                play.EnableInClassList("seq-playing", playing);
            }

            if (!playing && !Application.isPlaying)
                StopTicking();

            bool canRestore = source != null && source.Playback != null;
            if (stop.enabledSelf != canRestore)
                stop.SetEnabled(canRestore);
            float seconds = 0;
            if (live)
                seconds = source.Playback.Position;

            float fraction = 0;
            if (duration > 0)
                fraction = Mathf.Clamp01(seconds / duration);

            if (seconds != time.value)
                time.SetValueWithoutNotify(seconds);
            if (fraction != scrub.value)
                scrub.SetValueWithoutNotify(fraction);
            if (lastFraction != fraction)
            {
                lastFraction = fraction;
                PositionChanged?.Invoke(fraction);
            }
        }

        internal void Stop()
        {
            if (active == this)
            {
                active = null;
                EditorSceneManager.sceneSaving -= OnSave;
                PrefabStage.prefabSaving -= OnSavePrefab;
                EditorApplication.playModeStateChanged -= OnModeChange;
                AssemblyReloadEvents.beforeAssemblyReload -= Stop;
                AnimationSequencerController.PreviewEvents = false;
            }

            if (preview != null)
            {
                try
                {
                    preview.StopAndRestore();
                }
                finally
                {
                    Object.DestroyImmediate(preview.gameObject);
                    preview = null;
                    PreviewChanged?.Invoke(false);
                    EditorApplication.QueuePlayerLoopUpdate();
                }
            }
            else if (Application.isPlaying && owner != null)
                owner.StopAndRestore();

            UpdatePosition();
        }

        internal void Dispose()
        {
            StopTicking();
            if (active == this)
                Stop();
        }

        private void OnSave(Scene scene, string path) => Stop();
        private void OnSavePrefab(GameObject root) => Stop();
        private void OnModeChange(PlayModeStateChange state) => Stop();
    }
}
