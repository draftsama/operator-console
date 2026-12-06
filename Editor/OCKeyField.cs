#nullable enable

using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace OperatorConsole.Editor
{
    /// <summary>Picks a keyboard <see cref="KeyCode"/>: from a searchable list of the keys a hotkey can use, or by pressing the key.</summary>
    internal sealed class OCKeyField : BaseField<KeyCode>
    {
        private const string CaptureText = "Press key…";
        private const string ListeningText = "Press a key… (click to cancel)";

        private static readonly string[] GroupOrder = { "Function", "Letters", "Digits", "Navigation", "Numpad", "Modifiers", "Other" };

        private static List<KeyCode>? _usableKeys;

        private readonly VisualElement _pick;
        private readonly TextElement _pickText;
        private readonly Label _capture;
        private bool _listening;

        private OCKeyField(string label) : base(label, new VisualElement())
        {
            AddToClassList(alignedFieldUssClassName);
            var input = this.Q(className: inputUssClassName);
            input.style.flexDirection = FlexDirection.Row;

            _pick = new VisualElement { tooltip = "Pick from the keys a hotkey can use. Type to search." };
            _pick.AddToClassList(BasePopupField<string, string>.inputUssClassName);
            _pick.AddToClassList(EnumField.inputUssClassName);
            _pick.style.flexGrow = 1;
            _pick.style.flexShrink = 1;
            _pick.style.minWidth = 60;
            _pickText = new TextElement();
            _pickText.AddToClassList(BasePopupField<string, string>.textUssClassName);
            _pick.Add(_pickText);
            var arrow = new VisualElement();
            arrow.AddToClassList(BasePopupField<string, string>.arrowUssClassName);
            _pick.Add(arrow);
            _pick.RegisterCallback<ClickEvent>(_ => ShowList());
            input.Add(_pick);

            _capture = new Label(CaptureText) { focusable = true, tooltip = "Click, then press the key to use." };
            _capture.AddToClassList(Button.ussClassName);
            _capture.style.marginLeft = 4;
            _capture.style.marginRight = 0;
            _capture.RegisterCallback<ClickEvent>(_ => ToggleListening());
            _capture.RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
            _capture.RegisterCallback<FocusOutEvent>(_ => StopListening());
            input.Add(_capture);

            UpdatePickText();
        }

        /// <summary>A field that reads and writes <paramref name="prop"/>, a <see cref="KeyCode"/> property; each change is applied with Undo.</summary>
        public static OCKeyField Bound(SerializedProperty prop, string label, string? tooltip)
        {
            var field = new OCKeyField(label);
            if (tooltip != null) field.tooltip = tooltip;
            field.SetValueWithoutNotify((KeyCode)prop.intValue);
            field.RegisterValueChangedCallback(e =>
            {
                prop.intValue = (int)e.newValue;
                prop.serializedObject.ApplyModifiedProperties();
            });
            field.TrackPropertyValue(prop, p => field.SetValueWithoutNotify((KeyCode)p.intValue));
            return field;
        }

        /// <summary>True for keyboard keys the hotkey can read: not mouse or joystick buttons, and, with the Input System, only keys <see cref="OCKeyMap"/> maps.</summary>
        public static bool IsUsable(KeyCode key)
        {
            if (key == KeyCode.None || key >= KeyCode.Mouse0) return false;
#if ENABLE_INPUT_SYSTEM
            return OCKeyMap.TryGetKey(key, out _);
#else
            return true;
#endif
        }

        public static IReadOnlyList<KeyCode> UsableKeys
        {
            get
            {
                if (_usableKeys != null) return _usableKeys;
                var seen = new HashSet<int>();
                _usableKeys = new List<KeyCode>();
                foreach (KeyCode key in Enum.GetValues(typeof(KeyCode)))
                    if (seen.Add((int)key) && IsUsable(key)) _usableKeys.Add(key);
                return _usableKeys;
            }
        }

        public static string GroupOf(KeyCode key)
        {
            if (key >= KeyCode.F1 && key <= KeyCode.F15) return "Function";
            if (key >= KeyCode.A && key <= KeyCode.Z) return "Letters";
            if (key >= KeyCode.Alpha0 && key <= KeyCode.Alpha9) return "Digits";
            if ((key >= KeyCode.UpArrow && key <= KeyCode.PageDown) || key == KeyCode.Delete) return "Navigation";
            if ((key >= KeyCode.Keypad0 && key <= KeyCode.KeypadEquals) || key == KeyCode.Numlock) return "Numpad";
            if (key >= KeyCode.RightShift && key <= KeyCode.AltGr) return "Modifiers";
            return "Other";
        }

        public override void SetValueWithoutNotify(KeyCode newValue)
        {
            base.SetValueWithoutNotify(newValue);
            UpdatePickText();
        }

        private void UpdatePickText()
        {
            if (_pickText == null) return;
            _pickText.text = value.ToString();
        }

        private void ShowList()
        {
            StopListening();
            new KeyDropdown(key => value = key).Show(_pick.worldBound);
        }

        private void ToggleListening()
        {
            if (_listening)
            {
                StopListening();
                return;
            }
            _listening = true;
            _capture.text = ListeningText;
            _capture.Focus();
        }

        private void StopListening()
        {
            _listening = false;
            _capture.text = CaptureText;
        }

        private void OnKeyDown(KeyDownEvent evt)
        {
            if (!_listening) return;
            evt.StopImmediatePropagation();
            var key = evt.keyCode;
            if (key == KeyCode.None) return;
            if (!IsUsable(key))
            {
                _capture.text = $"{key} can't be used: press another";
                return;
            }
            StopListening();
            value = key;
        }

        private sealed class KeyDropdown : AdvancedDropdown
        {
            private readonly Action<KeyCode> _chosen;

            public KeyDropdown(Action<KeyCode> chosen) : base(new AdvancedDropdownState())
            {
                _chosen = chosen;
                minimumSize = new Vector2(220, 320);
            }

            protected override AdvancedDropdownItem BuildRoot()
            {
                var root = new AdvancedDropdownItem("Toggle Key");
                var groups = new Dictionary<string, AdvancedDropdownItem>();
                foreach (var key in UsableKeys)
                {
                    var name = GroupOf(key);
                    if (!groups.TryGetValue(name, out var group)) groups[name] = group = new AdvancedDropdownItem(name);
                    group.AddChild(new AdvancedDropdownItem(key.ToString()));
                }
                foreach (var name in GroupOrder)
                    if (groups.TryGetValue(name, out var group)) root.AddChild(group);
                return root;
            }

            protected override void ItemSelected(AdvancedDropdownItem item)
            {
                if (Enum.TryParse(item.name, out KeyCode key) && IsUsable(key)) _chosen(key);
            }
        }
    }
}
