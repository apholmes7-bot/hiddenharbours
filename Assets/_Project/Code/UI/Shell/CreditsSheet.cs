using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HiddenHarbours.UI
{
    /// <summary>A child of the opening menu. The shell keeps its phase and pause ownership.</summary>
    public sealed class CreditsSheet : MonoBehaviour
    {
        private const float Margin = 110f;
        private const float Width = 1060f;
        private const float WindowHeight = 474f;
        private const float ScrollSpeed = 350f;

        private RectTransform _menu;
        private Button _entry;
        private ScrollRect _scroll;

        // Destroy runs after Update, so the pause presenter still sees this on the Back frame.
        private static CreditsSheet _active;
        public static bool IsOpen => _active != null;

        public static Button MakeEntry(RectTransform menu, RectTransform column, float x, float y, float w, float h)
        {
            var entry = PaperUi.MakeMenuItem(column, "Credits", ShellStrings.Credits, x, y, w, h, null);
            entry.onClick.AddListener(() =>
            {
                if (IsOpen) return;
                var go = new GameObject("CreditsSheet");
                go.transform.SetParent(menu.parent.parent, false);
                _active = go.AddComponent<CreditsSheet>();
                _active.Build(menu, entry);
            });
            return entry;
        }

        private void Back()
        {
            PaperUi.SetPageVisible(_menu, true);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(_entry.gameObject);
            Destroy(gameObject);
        }

        private void Update()
        {
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            if (kb?.escapeKey.wasPressedThisFrame == true || pad?.buttonEast.wasPressedThisFrame == true)
            {
                Back();
                return;
            }

            float direction = 0;
            if (pad != null)
            {
                direction = pad.dpad.y.ReadValue();
                if (direction == 0) direction = pad.leftStick.y.ReadValue();
            }
            if (kb != null)
            {
                if (kb.upArrowKey.isPressed) direction = 1;
                if (kb.downArrowKey.isPressed) direction = -1;
            }
            float travel = _scroll.content.rect.height - WindowHeight;
            if (direction != 0 && travel > 0)
                _scroll.verticalNormalizedPosition = Mathf.Clamp01(_scroll.verticalNormalizedPosition
                    + direction * ScrollSpeed * Time.unscaledDeltaTime / travel);
        }

        private void Build(RectTransform menu, Button entry)
        {
            _menu = menu;
            _entry = entry;
            PaperUi.SetPageVisible(menu, false);
            var host = PaperUi.MakeScreen(transform, "Credits_Canvas", PaperUi.SettingsSortingOrder, pixelFace: true);
            PaperUi.MakeScrim(host, PaperUi.WashNear);
            PaperUi.MakeText(host, ShellStrings.Credits, 48, TextAnchor.UpperLeft,
                             Margin, -48, Width, 60, PaperUi.Chalk);
            PaperUi.MakeRule(host, Margin, -114, Width);

            var window = Rect(host, "CreditsScroll", Margin, -132, Width - 30, WindowHeight);
            window.gameObject.AddComponent<Image>().color = Color.clear;
            window.gameObject.AddComponent<RectMask2D>();
            var content = Rect(window, "Recordings and notices", 0, 0, window.rect.width, 0);
            Fill(content, Resources.Load<TextAsset>("Credits").text);

            _scroll = window.gameObject.AddComponent<ScrollRect>();
            _scroll.viewport = window;
            _scroll.content = content;
            _scroll.horizontal = false;
            _scroll.movementType = ScrollRect.MovementType.Clamped;
            _scroll.inertia = false;
            _scroll.scrollSensitivity = 32;

            var rail = Rect(host, "Track", Margin + Width - 12, -132, 12, WindowHeight);
            rail.gameObject.AddComponent<Image>().color = PaperUi.RuleInk;
            var handle = Rect(rail, "Handle", 0, 0, 0, 0);
            var thumb = handle.gameObject.AddComponent<Image>();
            thumb.color = PaperUi.Chalk;
            var bar = rail.gameObject.AddComponent<Scrollbar>();
            bar.navigation = new Navigation { mode = Navigation.Mode.None };
            bar.targetGraphic = thumb;
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.handleRect = handle;
            _scroll.verticalScrollbar = bar;

            PaperUi.MakeRule(host, Margin, -615, Width);
            var back = PaperUi.MakeMenuItem(host, "Back", ShellStrings.Back, Margin, -627, 200, 54, Back);
            PaperUi.MakeText(host, ShellStrings.CreditsHint, 24, TextAnchor.MiddleRight,
                             Margin + 210, -627, Width - 210, 54, PaperUi.Chalk);
            PaperUi.WireVerticalNavigation(new[] { back });
        }

        // Plain text, also distributed verbatim. A blank line starts a section with a heading.
        private static void Fill(RectTransform content, string credits)
        {
            float y = 0;
            foreach (string section in credits.Trim().Replace("\r", "").Split(new[] { "\n\n" },
                         System.StringSplitOptions.RemoveEmptyEntries))
            {
                int start = section.IndexOf('\n');
                string heading = start < 0 ? section : section.Substring(0, start);
                if (y > 0) y += 30;
                y += Line(heading, PaperUi.WarnInk) + 9;
                if (start >= 0) y += Line(section.Substring(start + 1), PaperUi.Chalk);
            }
            content.sizeDelta = new Vector2(content.rect.width, y + 6);

            float Line(string value, Color ink)
            {
                var text = PaperUi.MakeText(content, value, 24, TextAnchor.UpperLeft,
                                            0, -y, content.rect.width, 0, ink);
                text.supportRichText = false;
                float height = text.preferredHeight;
                text.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
                return height;
            }
        }

        private static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
        {
            var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.up;
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }
    }
}
