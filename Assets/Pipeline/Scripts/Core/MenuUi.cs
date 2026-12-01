using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Pipeline
{
    /// <summary>
    /// A vertical menu in the MEOW-MUNCH theme (rounded plum card, coral selection pill), shared by the
    /// title screen and the pause menu. Works with either player's keyboard keys, any gamepad and the
    /// mouse:
    /// - move: W/S, arrow keys, d-pad or left stick;
    /// - choose: Enter, E, Space or the A button (or click);
    /// - back: Esc, Backspace or the B button.
    /// Left/right on an item with <see cref="Item.adjust"/> changes its value (volume sliders).
    /// </summary>
    public class MenuUi
    {
        public class Item
        {
            public string label;
            public string note;
            public bool enabled = true;
            public Action action;
            public Action<int> adjust;   // -1 / +1 for sliders
            public Func<float> value;    // 0..1, drawn as a bar
        }

        public string title, subtitle;
        public readonly List<Item> items = new List<Item>();
        public int selected;
        public Action back;

        float _repeatAt;
        Rect[] _rects = new Rect[0];

        public Item Add(string label, Action action, string note = null, bool enabled = true)
        {
            var it = new Item { label = label, action = action, note = note, enabled = enabled };
            items.Add(it);
            return it;
        }

        public void Clear() { items.Clear(); selected = 0; }

        /// <summary>Reads navigation input. Call from Update (works while the game is paused).</summary>
        public void Update()
        {
            if (items.Count == 0) return;
            var kb = Keyboard.current;
            bool up = false, down = false, left = false, right = false, ok = false, cancel = false;
            if (kb != null)
            {
                up |= kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame;
                down |= kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame;
                left |= kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame;
                right |= kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame;
                ok |= kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame;
                cancel |= kb.escapeKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame;
            }
            foreach (var pad in Gamepad.all)
            {
                up |= pad.dpad.up.wasPressedThisFrame;
                down |= pad.dpad.down.wasPressedThisFrame;
                left |= pad.dpad.left.wasPressedThisFrame;
                right |= pad.dpad.right.wasPressedThisFrame;
                ok |= pad.buttonSouth.wasPressedThisFrame;
                cancel |= pad.buttonEast.wasPressedThisFrame;
                float y = pad.leftStick.ReadValue().y;
                if (Mathf.Abs(y) > 0.6f && Time.unscaledTime >= _repeatAt) { if (y > 0) up = true; else down = true; _repeatAt = Time.unscaledTime + 0.22f; }
                if (Mathf.Abs(y) < 0.3f && Mathf.Abs(pad.leftStick.ReadValue().x) < 0.3f) _repeatAt = 0f;
                float x = pad.leftStick.ReadValue().x;
                if (Mathf.Abs(x) > 0.6f && Time.unscaledTime >= _repeatAt) { if (x > 0) right = true; else left = true; _repeatAt = Time.unscaledTime + 0.22f; }
            }
            if (up) Move(-1);
            if (down) Move(1);
            var cur = items[Mathf.Clamp(selected, 0, items.Count - 1)];
            if ((left || right) && cur.adjust != null && cur.enabled) { cur.adjust(right ? 1 : -1); Sfx.Play(Sfx.Cue.Timeline, 0.7f); }
            if (ok) Choose(selected);
            else if (cancel && back != null) { Sfx.Play(Sfx.Cue.Cancel, 0.7f); back(); }
        }

        void Move(int d)
        {
            int n = items.Count;
            for (int i = 0; i < n; i++)
            {
                selected = (selected + d + n) % n;
                if (items[selected].enabled) break;
            }
            Sfx.Play(Sfx.Cue.Timeline, 0.6f);
        }

        public void Choose(int i)
        {
            if (i < 0 || i >= items.Count) return;
            var it = items[i];
            if (!it.enabled) { Sfx.Play(Sfx.Cue.Denied, 0.6f); return; }
            if (it.action == null) return;
            Sfx.Play(Sfx.Cue.Confirm, 0.8f);
            it.action();
        }

        GUIStyle _title, _sub, _item, _note;

        /// <summary>Draws the menu centred at <paramref name="centerY"/> (fraction of the screen height).</summary>
        public void Draw(float centerY = 0.55f, float width = 440f)
        {
            float u = Screen.height / 720f;
            _title ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            _sub ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            _item ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold };
            _note ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleRight };
            _title.fontSize = Mathf.RoundToInt(26 * u);
            _sub.fontSize = Mathf.RoundToInt(14 * u);
            _item.fontSize = Mathf.RoundToInt(17 * u);
            _note.fontSize = Mathf.RoundToInt(13 * u);

            float w = width * u, row = 40 * u, gap = 8 * u, pad = 22 * u;
            float head = (string.IsNullOrEmpty(title) ? 0 : 40 * u) + (string.IsNullOrEmpty(subtitle) ? 0 : _sub.CalcHeight(new GUIContent(subtitle), w - 2 * pad) + 8 * u);
            float h = pad * 2 + head + items.Count * (row + gap) - gap;
            var card = new Rect((Screen.width - w) * 0.5f, Screen.height * centerY - h * 0.5f, w, h);
            UiSkin.Round(new Rect(card.x - 4 * u, card.y - 4 * u, card.width + 8 * u, card.height + 8 * u), Palette.Coral, 26 * u);
            UiSkin.Round(card, Palette.WithAlpha(Palette.PlumDeep, 0.97f), 22 * u);

            float y = card.y + pad;
            if (!string.IsNullOrEmpty(title))
            {
                _title.normal.textColor = UiSkin.Ui(Palette.Cream);
                GUI.Label(new Rect(card.x, y, w, 36 * u), title, _title);
                y += 40 * u;
            }
            if (!string.IsNullOrEmpty(subtitle))
            {
                float sh = _sub.CalcHeight(new GUIContent(subtitle), w - 2 * pad);
                _sub.normal.textColor = UiSkin.Ui(Palette.LavenderSoft);
                GUI.Label(new Rect(card.x + pad, y, w - 2 * pad, sh), subtitle, _sub);
                y += sh + 8 * u;
            }

            if (_rects.Length != items.Count) _rects = new Rect[items.Count];
            var e = Event.current;
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                var r = new Rect(card.x + pad, y, w - 2 * pad, row);
                _rects[i] = r;
                bool sel = i == selected;
                if (e.type == EventType.MouseMove && r.Contains(e.mousePosition) && it.enabled && selected != i) { selected = i; sel = true; }
                if (e.type == EventType.MouseDown && e.button == 0 && r.Contains(e.mousePosition)) { selected = i; Choose(i); e.Use(); }
                UiSkin.Pill(r, sel ? Palette.Coral : Palette.WithAlpha(Palette.Plum, it.enabled ? 0.9f : 0.45f));
                if (sel) UiSkin.Icon(new Rect(r.x + 10 * u, r.y + 10 * u, row - 20 * u, row - 20 * u), UiSkin.Paw, Palette.Ink);
                _item.normal.textColor = UiSkin.Ui(sel ? Palette.Ink : it.enabled ? Palette.Cream : Palette.WithAlpha(Palette.LavenderSoft, 0.6f));
                GUI.Label(new Rect(r.x + (sel ? 36 : 18) * u, r.y, r.width - 60 * u, row), it.label, _item);
                if (it.value != null)
                {
                    float bw = 120 * u, bh = 8 * u;
                    var bar = new Rect(r.xMax - bw - 18 * u, r.center.y - bh * 0.5f, bw, bh);
                    UiSkin.Pill(bar, Palette.WithAlpha(sel ? Palette.Ink : Palette.LavenderSoft, 0.35f));
                    UiSkin.Pill(new Rect(bar.x, bar.y, Mathf.Max(bh, bw * Mathf.Clamp01(it.value())), bh), sel ? Palette.Ink : Palette.Cream);
                }
                else if (!string.IsNullOrEmpty(it.note))
                {
                    _note.normal.textColor = UiSkin.Ui(sel ? Palette.Ink : Palette.LavenderSoft);
                    GUI.Label(new Rect(r.x, r.y, r.width - 18 * u, row), it.note, _note);
                }
                y += row + gap;
            }
        }
    }
}
