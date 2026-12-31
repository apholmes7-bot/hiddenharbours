using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.LowLevel;
using UnityEngine.PlayerLoop;
using UnityEngine.TestTools;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using Key = UnityEngine.InputSystem.Key;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    public partial class FishingAsANewPlayerPlayTests
    {
        private struct AsTheGameDraws { }

        // Run where the game's own cameras draw: after all of PostLateUpdate's bookkeeping. Null takes it out again.
        private static void WhereTheGameDraws(System.Action act)
        {
            PlayerLoopSystem loop = PlayerLoop.GetCurrentPlayerLoop();
            int late = System.Array.FindIndex(loop.subSystemList, s => s.type == typeof(PostLateUpdate));
            var steps = loop.subSystemList[late].subSystemList.ToList();
            steps.RemoveAll(s => s.type == typeof(AsTheGameDraws));
            int at = steps.FindIndex(s => s.type == typeof(PostLateUpdate.FinishFrameRendering));
            if (act != null) steps.Insert(at, new PlayerLoopSystem { type = typeof(AsTheGameDraws), updateDelegate = () => act() });
            loop.subSystemList[late].subSystemList = steps.ToArray();
            PlayerLoop.SetPlayerLoop(loop);
        }

        private static int Unlike(Color32[] a, Color32[] b)
        {
            int n = 0;
            for (int i = 0; i < a.Length; i++)
                if (Mathf.Abs(a[i].r - b[i].r) + Mathf.Abs(a[i].g - b[i].g) + Mathf.Abs(a[i].b - b[i].b) > 24) n++;
            return n;
        }

        /// <summary>
        /// From the stack to his arms and back again each pot is in the picture in every frame, once. The film and the
        /// player's own photograph are taken before the engine has brought the sorting groups up to date, so they must
        /// do it themselves: without that a pot is missing from about one of their pictures in ten.
        /// </summary>
        [UnityTest, Timeout(1_800_000)]
        public IEnumerator Seen_ThePotIsInEveryPictureOnce()
        {
            yield return Begin(onTheSlip: true);
            if (_rt == null) Assert.Ignore("no graphics here");
            _close = CloseMeters;
            const int Pots = 2;
            // A pot covers thousands of the points of the film; what moves by the clock may differ by a few.
            const int FilmMayDiffer = 300, PhotoMayDiffer = 100;
            IPotStackSpot spot = PotStackSpots.ById("spot.stp_wharf_player");
            var stacks = _hands.GetComponent<PotStackHands>();
            var acts = _hands.GetComponent<PlayerHandActs>();
            PhotoCameraDef camera = PhotoCameraDef.Load();
            PlayerPotStacks.State.Seed(new[] { new PotStackRecord(spot.SpotId, Lobster, Pots) });
            PlayerPotStacks.NotifyChanged();
            Assert.IsTrue(spot.TryPlace(Pots - 1, out Vector2 column, out Vector2 place, out _));
            yield return StandAt(column + (spot.WorldPosition - column).normalized * 0.9f);
            yield return Frames(6);
            Color32[] film = null, photo = null;
            int frame = 0, filmWrong = 0, photoWrong = 0, missing = 0, miscounted = 0;
            Color32[] Photograph()
            {
                Vector2 at = _player.position;
                var frameOf = new Rect(at.x - camera.FrameWidthMetres * .5f, at.y - camera.FrameHeightMetres * .5f, camera.FrameWidthMetres, camera.FrameHeightMetres);
                return PhotoThumbnail.Decode(PhotoThumbnailCapture.Take(camera, frameOf), out _, out _);
            }
            if (_runner == null) _runner = new GameObject("FilmRunner").AddComponent<FilmRunner>();
            _runner.EachFrame = () => { photo = Photograph(); film = Shot(); };
            WhereTheGameDraws(() =>
            {
                if (film == null) return;
                Color32[] shown = Shot();
                int filmOff = Unlike(film, shown), photoOff = Unlike(photo, Photograph());
                if (filmOff > FilmMayDiffer) filmWrong++;
                if (photoOff > PhotoMayDiffer) photoWrong++;
                var line = $"  {frame} {acts.Run.Now}: film {filmOff}, photograph {photoOff} points off;";
                int left = PlayerPotStacks.State.CountAt(spot.SpotId), held = 0;
                foreach (IsoFacetHullRenderer pot in Object.FindObjectsByType<IsoFacetHullRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                {
                    bool his = pot.GetComponentInParent<CarriableTrap>() != null;
                    if (!his && !pot.name.Contains(spot.SpotId)) continue;
                    if (his) held++;
                    Renderer[] parts = pot.GetComponentsInChildren<Renderer>();
                    foreach (Renderer part in parts) part.forceRenderingOff = true;
                    int points = Unlike(shown, Shot());
                    foreach (Renderer part in parts) part.forceRenderingOff = false;
                    if (points < 2000) missing++;
                    line += $" {(his ? "in his arms" : "the stack of " + left)} {points}";
                }
                if (left + held != Pots || held != (stacks.Carried != null ? 1 : 0)) miscounted++;
                Say(line);
                film = null;
                frame++;
            });
            try
            {
                foreach (bool taking in new[] { true, false })
                {
                    yield return Tap(Key.E);
                    Assert.IsTrue(acts.IsReaching);
                    for (int i = 0; i < 90 && acts.IsReaching; i++) yield return null;
                    Assert.AreEqual(taking, stacks.Carried != null);
                    yield return Frames(15);
                }
            }
            finally
            {
                WhereTheGameDraws(null);
                _runner.EachFrame = null;
            }
            Say($"{frame} frames: a pot missing in {missing}, not {Pots} of them in {miscounted}; the film wrong in {filmWrong}, the photograph in {photoWrong}");
            Assert.Greater(frame, 50);
            Assert.AreEqual(0, missing, "a pot is not in the picture");
            Assert.AreEqual(0, miscounted, "a pot is there twice or not at all");
            Assert.AreEqual(0, filmWrong, "the film does not show what the game draws");
            Assert.AreEqual(0, photoWrong, "the photograph does not show what the game draws");
        }
    }
}
