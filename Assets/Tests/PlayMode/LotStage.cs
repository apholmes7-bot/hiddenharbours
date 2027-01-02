using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using HiddenHarbours.Core.Placing;
using HiddenHarbours.Economy.Factory;
using HiddenHarbours.Economy.OwnLot;
using HiddenHarbours.Tests.Support;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>A lot opened in its own scene, worked by made-up hands, and photographed when asked.</summary>
    public abstract class LotStage
    {
        private const string FilmVariable = "HH_LOT_FILM";
        protected const float Frame = 1f / 60f;

        protected abstract string ScenePath { get; }

        protected LotGrey _place;

        [UnitySetUp]
        public IEnumerator Open()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            _place = Object.FindAnyObjectByType<LotGrey>();
            Assert.That(_place, Is.Not.Null);
            _place.enabled = false;   // the tests hand it every frame themselves
            _place.Pictures.ShowCard(false);
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            Scene opened = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("After the lot " + Guid.NewGuid().ToString("N")));
            yield return SceneManager.UnloadSceneAsync(opened);
        }

        protected LotRoutine Hand(bool runs = false) => new LotRoutine(_place.Lot, _place.Walker, _place.Hands) { Runs = runs };

        protected void Play(LotRoutine hand, IEnumerable<FactoryButtons> round, float step = Frame, Action after = null)
        {
            using IEnumerator<FactoryButtons> steps = round.GetEnumerator();
            FactoryButtons next = default;
            _place.Buttons = () => next;
            for (bool more = true; more;)
            {
                next = hand.Next(steps, step, out more);
                _place.Advance(step);
                after?.Invoke();
            }
        }

        /// <summary>The bytes made in one second of walking to and fro, the least of five.</summary>
        protected long LeastGarbage()
        {
            var push = new FactoryButtons { Across = 1f };
            _place.Buttons = () => push;
            for (int i = 0; i < 120; i++) _place.Advance(Frame);
            using var probe = new ManagedAllocationProbe();
            // Ten minutes on the lot's clock change the words above once; between those nothing is made.
            long least = long.MaxValue;
            for (int go = 0; go < 5; go++)
            {
                probe.Begin();
                for (int i = 0; i < 60; i++)
                {
                    push.Across = i < 30 ? 1f : -1f;
                    _place.Advance(Frame);
                }
                least = Math.Min(least, probe.End());
            }
            return least;
        }

        // ---- pictures and the film, only when asked for ----

        private string _folder;
        protected int _shot;
        protected double _seconds;
        protected Texture2D _page;
        protected RenderTexture _screen;
        protected StreamWriter _said;
        protected int _every, _skip;

        protected void OpenPictures(string name, int wide, int high)
        {
            string folder = System.Environment.GetEnvironmentVariable(FilmVariable);
            if (string.IsNullOrEmpty(folder)) Assert.Ignore("Pictures only when " + FilmVariable + " names a folder.");
            _folder = Path.Combine(folder, name);
            Directory.CreateDirectory(_folder);
            _shot = 0; _seconds = 0; _every = 1; _skip = 0;
            _screen = new RenderTexture(wide, high, 24) { antiAliasing = 4 };
            _page = new Texture2D(wide, high, TextureFormat.RGB24, false);
            _said = new StreamWriter(Path.Combine(_folder, "sounds.txt"));
        }

        protected void ClosePictures()
        {
            _said?.Dispose();
            _said = null;
            if (_place != null && _place.Pictures.Camera != null) _place.Pictures.Camera.targetTexture = null;
            if (_screen != null) { _screen.Release(); Object.Destroy(_screen); Object.Destroy(_page); }
        }

        protected void Shoot(string name = null)
        {
            Camera eye = _place.Pictures.Camera;
            if (eye.targetTexture != _screen) { eye.targetTexture = _screen; _place.Advance(0f); }   // the lot fits itself to the page
            eye.Render();
            RenderTexture before = RenderTexture.active;
            RenderTexture.active = _screen;
            _page.ReadPixels(new Rect(0, 0, _screen.width, _screen.height), 0, 0);
            RenderTexture.active = before;
            if (name != null) File.WriteAllBytes(Path.Combine(_folder, name + ".png"), _page.EncodeToPNG());
            else File.WriteAllBytes(Path.Combine(_folder, (_shot++).ToString("00000") + ".jpg"), _page.EncodeToJPG(92));
        }

        protected void Roll()
        {
            if (_skip++ % _every != 0) return;
            Shoot();
            _seconds += 1.0 / 30.0;
        }

        protected void Note(string what) => _said.WriteLine(string.Format(CultureInfo.InvariantCulture, "{0:0.000}\tNOTE\t{1}", _seconds, what));

        protected static IEnumerable<FactoryButtons> Chain(params Func<IEnumerable<FactoryButtons>>[] parts)
        {
            foreach (Func<IEnumerable<FactoryButtons>> part in parts)
                foreach (FactoryButtons b in part()) yield return b;
        }
    }
}
