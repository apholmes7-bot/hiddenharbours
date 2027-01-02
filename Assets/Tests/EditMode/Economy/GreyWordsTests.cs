using System.Linq;
using HiddenHarbours.Core;
using HiddenHarbours.Economy.Factory;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace HiddenHarbours.Tests.Economy
{
    /// <summary>The words of the two plain test programs lie over the screen, in their place and size on any screen.</summary>
    public sealed class GreyWordsTests
    {
        private const float HalfHeight = 6f;
        private GameObject _place;
        private Camera _camera;
        private RenderTexture _screen;
        private GreyWords _writing;

        [SetUp]
        public void Open()
        {
            _place = new GameObject("Place");
            _camera = new GameObject("Eye").AddComponent<Camera>();
            _camera.transform.SetParent(_place.transform, false);
            _camera.transform.localPosition = new Vector3(0f, 0f, -10f);
            _camera.orthographic = true;
            _camera.orthographicSize = HalfHeight;
            _writing = GreyWords.Open(_place.transform, _camera);
        }

        [TearDown]
        public void Close()
        {
            _camera.targetTexture = null;
            Object.DestroyImmediate(_place);
            if (_screen != null) Object.DestroyImmediate(_screen);
        }

        private void ScreenOf(int wide, int high)
        {
            _camera.targetTexture = null;
            if (_screen != null) Object.DestroyImmediate(_screen);
            _camera.targetTexture = _screen = new RenderTexture(wide, high, 0);
            _writing.Lay();
        }

        private Text Drawn(string words) => _place.GetComponentsInChildren<Text>(true).Single(t => t.text == words);

        [TestCase(1280, 720)]
        [TestCase(1920, 1080)]
        [TestCase(2532, 1170)]
        public void AWordKeepsItsPlaceAndItsHeightInSquares(int wide, int high)
        {
            _writing.Write(_place.transform, "Here", 3f, 2f, 0.3f, Color.white, TextAnchor.UpperLeft);
            ScreenOf(wide, high);
            Text here = Drawn("Here");
            float dots = high / (HalfHeight * 2f);
            Assert.That(here.enabled, Is.True);
            Assert.That(here.fontSize, Is.EqualTo(0.3f * dots).Within(0.51f));
            Assert.That(here.fontSize, Is.GreaterThanOrEqualTo(18), "the smallest words can still be read");
            Assert.That(here.rectTransform.pivot, Is.EqualTo(new Vector2(0f, 1f)));
            Assert.That(here.rectTransform.anchoredPosition.x, Is.EqualTo(wide * 0.5f + 3f * dots).Within(0.5f));
            Assert.That(here.rectTransform.anchoredPosition.y, Is.EqualTo(high * 0.5f + 2f * dots).Within(0.5f));
        }

        [Test]
        public void TheyLieOverTheScreen()
        {
            var canvas = _writing.GetComponent<Canvas>();
            Assert.That(canvas.renderMode, Is.EqualTo(RenderMode.ScreenSpaceOverlay));
            Assert.That(canvas.GetComponent<ReadingSurface>(), Is.Not.Null);
        }

        [Test]
        public void AWordHangsOnItsThing_AndAnOpenCardHidesWhatIsUnderIt()
        {
            var card = new GameObject("Card");
            card.transform.SetParent(_place.transform, false);
            _writing.StandsInFront(card.transform, 8f, 4f);
            GreyWord on = _writing.Write(card.transform, "On it", 0f, 0f, 0.4f, Color.white, TextAnchor.MiddleCenter);
            GreyWord under = _writing.Write(_place.transform, "Under it", 1f, 1f, 0.4f, Color.white, TextAnchor.MiddleCenter);
            GreyWord beside = _writing.Write(_place.transform, "Beside it", 0f, 5f, 0.4f, Color.white, TextAnchor.MiddleCenter);
            ScreenOf(1280, 720);
            Assert.That(new[] { on, under, beside }.Select(GreyWords.IsShown), Is.EqualTo(new[] { true, false, true }));
            card.SetActive(false);
            _writing.Lay();
            Assert.That(new[] { on, under, beside }.Select(GreyWords.IsShown), Is.EqualTo(new[] { false, true, true }));
            under.text = "";
            _writing.Lay();
            Assert.That(GreyWords.IsShown(under), Is.False);
        }

        [Test]
        public void WhatPeopleSayGoesDarkWithTheNight_AndTheDayDoesNot()
        {
            _writing.Write(_place.transform, "Morning", 0f, 0f, 0.3f, Color.white, TextAnchor.LowerCenter, true);
            _writing.Write(_place.transform, "Day 1", 0f, 3f, 0.3f, Color.white, TextAnchor.UpperLeft);
            _writing.Night = 0.75f;
            ScreenOf(1280, 720);
            Assert.That(Drawn("Morning").color.a, Is.EqualTo(0.25f).Within(0.001f));
            Assert.That(Drawn("Day 1").color.a, Is.EqualTo(1f));
        }
    }
}
