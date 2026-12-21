using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace BrunoMikoski.AnimationSequencer
{
    internal sealed class SequencePicker : EditorWindow
    {
        internal readonly struct Choice
        {
            internal readonly string name;
            internal readonly string group;
            internal readonly Texture icon;
            internal readonly Action select;
            internal readonly string reason;

            internal Choice(string name, Action select, string group = "", Texture icon = null, string reason = "")
            {
                this.name = name;
                this.group = group;
                this.icon = icon;
                this.select = select;
                this.reason = reason;
            }
        }

        private static class Types<T>
        {
            internal static readonly List<T> Items = Discover();

            private static List<T> Discover()
            {
                List<T> items = new List<T>();
                foreach (Type type in TypeCache.GetTypesDerivedFrom<T>())
                {
                    if (type.IsAbstract || type.ContainsGenericParameters)
                        continue;

                    if (!type.IsSerializable || type.GetConstructor(Type.EmptyTypes) == null)
                        continue;

                    items.Add((T)Activator.CreateInstance(type));
                }

                return items;
            }
        }

        private readonly List<Choice> filtered = new List<Choice>();
        private List<Choice> choices;
        private ListView list;
        private ToolbarSearchField search;

        internal static void Steps(VisualElement anchor, Action<Type> add)
        {
            List<Choice> options = new List<Choice>();
            foreach (AnimationStepBase step in Types<AnimationStepBase>.Items)
            {
                Type type = step.GetType();
                options.Add(new Choice(step.DisplayName, () => add(type)));
            }

            options.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            Show(anchor, "Add Step", options);
        }

        internal static void Actions(VisualElement anchor, DOTweenAnimationStep step, Action<Type> add)
        {
            Show(anchor, "Add Action", ActionOptions(step, add));
        }

        internal static void Target(VisualElement anchor, GameObject target, Action<DOTweenAnimationStep> append)
        {
            List<Choice> options = new List<Choice>();
            foreach (UITweenPresets.Preset preset in Enum.GetValues(typeof(UITweenPresets.Preset)))
            {
                if (UITweenPresets.TryCreate(preset, target, out DOTweenAnimationStep step))
                    options.Add(new Choice(ObjectNames.NicifyVariableName(preset.ToString()), () => append(step), "UI Preset"));
            }

            DOTweenAnimationStep tween = new DOTweenAnimationStep { Target = target };
            options.AddRange(ActionOptions(tween, type =>
            {
                tween.Actions = new[] { AnimationSequencerAuthoring.NewAction(type, tween) };
                append(tween);
            }));
            Show(anchor, "Animate " + target.name, options);
        }

        private static List<Choice> ActionOptions(DOTweenAnimationStep step, Action<Type> add)
        {
            List<Choice> options = new List<Choice>();
            foreach (DOTweenActionBase action in Types<DOTweenActionBase>.Items)
            {
                Type type = action.GetType();
                Type component = action.TargetComponentType;
                string group = component?.Name ?? "General";
                Texture icon = null;
                if (component != null)
                    icon = EditorGUIUtility.ObjectContent(null, component).image;

                string reason = string.Empty;
                if (Array.Exists(step.Actions, existing => existing?.GetType() == type))
                    reason = "Already added";
                else if (step.Target == null)
                    reason = "Assign target";
                else if (!action.CanApplyTo(step.Target))
                    reason = "Needs " + group;

                options.Add(new Choice(action.DisplayName, () => add(type), group, icon, reason));
            }

            options.Sort((a, b) =>
            {
                int result = string.IsNullOrEmpty(b.reason).CompareTo(string.IsNullOrEmpty(a.reason));
                if (result == 0)
                    result = string.CompareOrdinal(a.group, b.group);
                if (result == 0)
                    result = string.CompareOrdinal(a.name, b.name);

                return result;
            });
            return options;
        }

        internal static void Elements(VisualElement anchor, GameObject target, Action<string> select)
        {
            if (target == null || !target.TryGetComponent(out UIDocument document))
                return;

            List<Choice> options = new List<Choice> { new Choice("Document Root", () => select(string.Empty)) };
            HashSet<string> names = new HashSet<string>();
            document.rootVisualElement?.Query().ForEach(element =>
            {
                string name = element.name;
                if (string.IsNullOrEmpty(name) || element == document.rootVisualElement)
                    return;

                if (names.Add(name))
                    options.Add(new Choice(name, () => select(name), element.GetType().Name));
            });
            Show(anchor, "Element Name", options);
        }

        internal static void Show(VisualElement anchor, string title, List<Choice> choices)
        {
            if (anchor.panel == null || float.IsNaN(anchor.worldBound.width))
                return;

            SequencePicker popup = CreateInstance<SequencePicker>();
            popup.choices = choices;
            popup.titleContent = new GUIContent(title);
            EditorWindow window = mouseOverWindow;
            if (window == null || window.rootVisualElement.panel != anchor.panel)
                window = focusedWindow;

            Rect rect = anchor.worldBound;
            if (window != null && window.rootVisualElement.panel == anchor.panel)
                rect.position += window.position.position;
            else
                rect = GUIUtility.GUIToScreenRect(rect);
            popup.ShowAsDropDown(rect, new Vector2(364, Mathf.Min(374, 30 + 24 * choices.Count)));
        }

        public void CreateGUI()
        {
            if (choices == null)
            {
                Close();
                return;
            }

            VisualElement root = rootVisualElement;
            SequencerUI.ApplyStyle(root);
            search = new ToolbarSearchField { name = "Search" };
            search.AddToClassList("seq-search");
            search.RegisterValueChangedCallback(evt => Filter(evt.newValue));
            root.Add(search);
            list = new ListView(filtered, 24, MakeRow, BindRow)
            {
                selectionType = SelectionType.Single,
                style = { flexGrow = 1 }
            };
            root.Add(list);
            root.RegisterCallback<KeyDownEvent>(OnKey, TrickleDown.TrickleDown);
            Filter(string.Empty);
            search.schedule.Execute(search.Focus);
        }

        private void Filter(string query)
        {
            filtered.Clear();
            foreach (Choice option in choices)
            {
                if (option.name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    option.group.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                    filtered.Add(option);
            }

            list.RefreshItems();
            list.selectedIndex = filtered.FindIndex(option => string.IsNullOrEmpty(option.reason));
            list.ScrollToItem(0);
        }

        private VisualElement MakeRow()
        {
            VisualElement row = new VisualElement();
            row.AddToClassList("seq-option");
            row.Add(new Image());
            row.Add(new Label());
            row.Add(SequencerUI.Caption(string.Empty));
            row.RegisterCallback<ClickEvent>(_ => Choose((int)row.userData));
            return row;
        }

        private void BindRow(VisualElement row, int index)
        {
            Choice option = filtered[index];
            row.userData = index;
            row.tooltip = option.name;
            ((Image)row[0]).image = option.icon;
            ((Label)row[1]).text = option.name;
            bool available = string.IsNullOrEmpty(option.reason);
            row.SetEnabled(available);
            if (available)
                ((Label)row[2]).text = option.group;
            else
                ((Label)row[2]).text = option.reason;
        }

        private void Choose(int index)
        {
            if ((uint)index >= (uint)filtered.Count)
                return;

            Choice option = filtered[index];
            if (!string.IsNullOrEmpty(option.reason))
                return;

            Close();
            option.select();
        }

        private void OnKey(KeyDownEvent evt)
        {
            switch (evt.keyCode)
            {
                case KeyCode.Escape:
                    Close();
                    break;
                case KeyCode.Return:
                case KeyCode.KeypadEnter:
                    Choose(list.selectedIndex);
                    break;
                case KeyCode.UpArrow:
                case KeyCode.DownArrow:
                    int delta = 1;
                    if (evt.keyCode == KeyCode.UpArrow)
                        delta = -1;
                    int next = list.selectedIndex + delta;
                    while ((uint)next < (uint)filtered.Count)
                    {
                        if (string.IsNullOrEmpty(filtered[next].reason))
                        {
                            list.selectedIndex = next;
                            list.ScrollToItem(next);
                            break;
                        }

                        next += delta;
                    }
                    break;
                default:
                    return;
            }

            evt.StopImmediatePropagation();
        }
    }
}
