using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HiddenHarbours.UI
{
    /// <summary>
    /// A line of the title page. The line the player is on lies on a torn slip with a pencil pointing at
    /// it; the others are bare words. Paper and pencil are shapes, so the choice never rests on colour.
    ///
    /// <para>Moving the mouse onto a line chooses it, so there is one slip on the page and Enter always
    /// means the line that has it. Two exceptions keep a harbour safe: a mouse that merely lies where a
    /// line appears chooses nothing, and a line that destroys something lights up under the mouse without
    /// taking the choice from the safe one.</para>
    /// </summary>
    public sealed class TitleLine : Button, IPointerMoveHandler
    {
        private Image _paper, _mark;
        private Text _words;
        private Vector2 _markRest, _wordsRest;
        private Sprite _idle, _chosen, _pressed;
        private Color _idleInk, _chosenInk;
        private int _push;
        private bool _danger;

        internal void Bind(Image paper, Image mark, Text words, int push, bool danger,
                           Sprite idle, Sprite chosen, Sprite pressed, Color idleInk, Color chosenInk)
        {
            _paper = paper; _mark = mark; _words = words; _push = push; _danger = danger;
            _idle = idle; _chosen = chosen; _pressed = pressed; _idleInk = idleInk; _chosenInk = chosenInk;
            _markRest = mark.rectTransform.anchoredPosition;
            _wordsRest = words.rectTransform.anchoredPosition;
            targetGraphic = paper;
            transition = Transition.None;
            DoStateTransition(currentSelectionState, true);
        }

        public void OnPointerMove(PointerEventData eventData)
        {
            var events = EventSystem.current;
            if (_danger || events == null || events.currentSelectedGameObject == gameObject) return;
            events.SetSelectedGameObject(gameObject, eventData);
        }

        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            if (_paper == null) return;   // Unity asks once before the line is bound

            bool down = state == SelectionState.Pressed;
            bool on = down || state == SelectionState.Selected;
            bool lit = on || (_danger && state == SelectionState.Highlighted);

            Sprite sheet = down ? _pressed : lit ? _chosen : _idle;
            _paper.sprite = sheet;
            _paper.color = sheet != null ? Color.white : Color.clear;   // clear still takes the mouse
            _mark.enabled = on;
            _words.color = lit ? _chosenInk : _idleInk;

            var push = down ? new Vector2(_push, -_push) : Vector2.zero;
            _mark.rectTransform.anchoredPosition = _markRest + push;
            _words.rectTransform.anchoredPosition = _wordsRest + push;
        }
    }
}