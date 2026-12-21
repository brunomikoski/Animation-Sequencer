using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace BrunoMikoski.AnimationSequencer
{
    public sealed class AnimationSequencerSettings : ScriptableObject
    {
        private const string ConfigName = nameof(AnimationSequencerSettings);
        private static AnimationSequencerSettings instance;

        [SerializeField]
        private bool autoHideStepsWhenPreviewing;
        public bool AutoHideStepsWhenPreviewing => autoHideStepsWhenPreviewing;

        [SerializeField]
        private bool drawTimingsWhenPreviewing = true;
        public bool DrawTimingsWhenPreviewing => drawTimingsWhenPreviewing;

        [SerializeField]
        [Tooltip("UnityEvents can run arbitrary code. Stop cannot undo their side effects.")]
        private bool invokeEventsInEditMode;
        public bool InvokeEventsInEditMode => invokeEventsInEditMode;

        public static AnimationSequencerSettings GetInstance()
        {
            if (instance != null)
                return instance;

            instance = CreateInstance<AnimationSequencerSettings>();
            instance.hideFlags = HideFlags.HideAndDontSave;
            string json = EditorUserSettings.GetConfigValue(ConfigName);
            if (!string.IsNullOrEmpty(json))
                EditorJsonUtility.FromJsonOverwrite(json, instance);

            return instance;
        }

        [SettingsProvider]
        private static SettingsProvider SettingsProvider()
        {
            return new SettingsProvider("Preferences/Animation Sequencer", SettingsScope.User)
            {
                activateHandler = (_, root) =>
                {
                    AnimationSequencerSettings settings = GetInstance();
                    SerializedObject data = new SerializedObject(settings);
                    root.Add(new Label("Animation Sequencer") { style = { unityFontStyleAndWeight = FontStyle.Bold, marginBottom = 6 } });
                    root.Add(SequencerUI.Field(data.FindProperty(nameof(autoHideStepsWhenPreviewing)), "Hide steps during preview"));
                    root.Add(SequencerUI.Field(data.FindProperty(nameof(drawTimingsWhenPreviewing)), "Show timing bars"));
                    root.Add(SequencerUI.Field(data.FindProperty(nameof(invokeEventsInEditMode)), "Run events in Edit Mode"));
                    root.Add(new HelpBox("Event listeners can change your scene. Stopping a preview restores animated values only.", HelpBoxMessageType.Info));
                    root.Bind(data);
                    root.TrackSerializedObjectValue(data, _ => EditorUserSettings.SetConfigValue(ConfigName, EditorJsonUtility.ToJson(settings)));
                }
            };
        }
    }
}
