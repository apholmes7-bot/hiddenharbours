using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Economy.Factory
{
    /// <summary>The one card that says which key does what, and the line below the floor that says how to get it back.</summary>
    public sealed partial class FactoryGreyPictures
    {
        private const int CardOrder = FirstOrder * 10;
        private const float WideCard = 14.2f, HighCard = 8.3f;

        private const string Todo =
            "1.  Take the clipboard: walk to the top left corner and press {act}.\n" +
            "2.  Hold {act} and walk to push. Push the loose belt and the table into the gap.\n" +
            "3.  Tap {act} to turn. One belt points the wrong way.\n" +
            "4.  Hang the clipboard up again, where you took it.\n" +
            "5.  Hold {act} at the wheel, top right, to wind it. The belts run for a minute.\n" +
            "6.  Hold {act} at the trough to wash. Hold {act} at the table to pack.";
        private const string TodoWears =
            "1.  Things wear. Watch how somebody walks over and mends them.\n" +
            "2.  Take the clipboard: walk to the top left corner and press {act}.\n" +
            "3.  Hold {act} and push the plain table in front of the packing table.\n" +
            "4.  Hang the clipboard up. Now nobody can get there.\n" +
            "5.  {ways} shows every way. A cross means: no way there.\n" +
            "6.  Move the table away again, and the work goes on.";
        private const string What = "Walk\nTake, turn, work\nPush or pull\nRun\nTake a move back\nShow the ways\nStart again\nThis card\nClose";
        private const string OnKeys = "W A S D or arrows\nE\nhold E and walk\nShift\nBackspace\nTab\n1 from the start,  2 line ready,  3 with a helper,  4 with a crew\nF1\nEsc";
        private const string PadOnKeys = "left stick\nA\nhold A and walk\nleft trigger\nB\nY\n\nMenu";

        private GameObject _card, _hintLine;
        private GreyWords _writing;

        public bool CardShown => _card != null && _card.activeSelf;

        internal void ShowCard(bool shown)
        {
            _card.SetActive(shown);
            _hintLine.SetActive(!shown);
        }

        private void LayCard(bool wears)
        {
            _writing = GreyWords.Open(_root, _camera);
            _hintLine = Write(_root, "F1  help      Tab  ways      Esc  close", _cameraHome.x - 2.4f, _cameraHome.y - _camera.orthographicSize + 0.55f, 0.3f, _middle);
            _card = new GameObject("Card");
            _card.transform.SetParent(_root, false);
            _card.transform.localPosition = new Vector3(_cameraHome.x, _cameraHome.y, 0f);
            Box(_card.transform, 0f, 0f, WideCard + 0.16f, HighCard + 0.16f, _chalk, CardOrder);
            Box(_card.transform, 0f, 0f, WideCard, HighCard, _muddy, CardOrder + 1);
            _writing.StandsInFront(_card.transform, WideCard + 0.16f, HighCard + 0.16f);
            float left = -WideCard * 0.5f + 0.5f, top = HighCard * 0.5f;
            Write(_card.transform, wears ? "Can everybody get there?" : "Mend the line, then run it", left, top - 0.35f, 0.56f, _chalk);
            Write(_card.transform, KeyNames.Fill(wears ? TodoWears : Todo).Replace("{ways}", KeyNames.Pick(KeyNames.Tab, KeyNames.PadY)), left, top - 1.25f, 0.36f, _chalk);
            Box(_card.transform, 0f, -0.18f, WideCard - 1f, 0.04f, _middle, CardOrder + 2);
            Write(_card.transform, What, left, -0.38f, 0.33f, _light);
            Write(_card.transform, OnKeys, -2.4f, -0.38f, 0.33f, _chalk);
            Write(_card.transform, PadOnKeys, 3.3f, -0.38f, 0.33f, _chalk);
            Write(_card.transform, "Press E to start", 3.3f, top - 0.42f, 0.44f, _chalk);
            _card.SetActive(false);
        }

        private GameObject Write(Transform parent, string words, float x, float y, float high, Color colour)
            => _writing.Write(parent, words, x, y, high, colour, TextAnchor.UpperLeft).gameObject;
    }
}
