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

        /// <summary>What was brought to the front in this very frame is in front in the player's photograph too: the
        /// engine sorts the groups only after LateUpdate, so the photograph has to ask for it.</summary>
        [UnityTest, Timeout(600_000)]
        public IEnumerator APhotograph_ShowsWhatWasBroughtToTheFrontInThisFrame()
        {
            yield return Begin(onTheSlip: true);
            if (_rt == null) Assert.Ignore("no graphics here");
            PhotoCameraDef camera = PhotoCameraDef.Load();
            Vector2 at = _player.position;
            var paint = new Texture2D(4, 4);
            paint.SetPixels32(Enumerable.Repeat(new Color32(255, 255, 255, 255), 16).ToArray());
            paint.Apply();
            var square = Sprite.Create(paint, new Rect(0, 0, 4, 4), new Vector2(.5f, .5f), 1f);
            const int Front = 32000, Back = 31000;
            UnityEngine.Rendering.SortingGroup Card(Color colour, int order)
            {
                var go = new GameObject("card");
                go.transform.position = at;
                var group = go.AddComponent<UnityEngine.Rendering.SortingGroup>();
                group.sortingOrder = order;
                var picture = new GameObject("picture").AddComponent<SpriteRenderer>();
                picture.transform.SetParent(go.transform, false);
                picture.sprite = square;
                picture.color = colour;
                return group;
            }
            var red = Card(Color.red, Front);
            var blue = Card(Color.blue, Back);
            yield return Frames(3);
            Color32 Middle()
            {
                var size = new Vector2(camera.FrameWidthMetres, camera.FrameHeightMetres) * .1f;
                Color32[] print = PhotoThumbnail.Decode(PhotoThumbnailCapture.Take(camera, new Rect(at - size * .5f, size)), out int wide, out int high);
                return print[high / 2 * wide + wide / 2];
            }
            if (_runner == null) _runner = new GameObject("FilmRunner").AddComponent<FilmRunner>();
            Color32 before = default, after = default;
            _runner.EachFrame = () =>
            {
                _runner.EachFrame = null;
                before = Middle();
                red.sortingOrder = Back;
                blue.sortingOrder = Front;
                after = Middle();
            };
            yield return Frames(2);
            Object.Destroy(red.gameObject);
            Object.Destroy(blue.gameObject);
            Say($"in front: {before}, then {after}");
            Assert.Greater(before.r, before.b, "red was in front");
            Assert.Greater(after.b, after.r, "blue was brought to the front in this frame");
        }

        /// <summary>
        /// From the stack to his arms and back again each pot is in the picture in every frame, once. Not
        /// measured here: the first drawing of a frame in which the pot passes from behind him to before him still has
        /// it behind, and the next has it right, so the film is compared from its second drawing on.
        /// </summary>
        [UnityTest, Timeout(1_800_000)]
        public IEnumerator Seen_ThePotIsInEveryPictureOnce()
        {
            yield return Begin(onTheSlip: true);
            if (_rt == null) Assert.Ignore("no graphics here");
            _close = CloseMeters;
            const int Pots = 2;
            // A pot covers thousands of the points of the film; what moves by the clock may differ by a few.
            const int FilmMayDiffer = 300;
            IPotStackSpot spot = PotStackSpots.ById("spot.stp_wharf_player");
            var stacks = _hands.GetComponent<PotStackHands>();
            var acts = _hands.GetComponent<PlayerHandActs>();
            PlayerPotStacks.State.Seed(new[] { new PotStackRecord(spot.SpotId, Lobster, Pots) });
            PlayerPotStacks.NotifyChanged();
            Assert.IsTrue(spot.TryPlace(Pots - 1, out Vector2 column, out Vector2 place, out _));
            yield return StandAt(column + (spot.WorldPosition - column).normalized * 0.9f);
            yield return Frames(6);
            Color32[] film = null;
            int frame = 0, filmWrong = 0, missing = 0, miscounted = 0;
            if (_runner == null) _runner = new GameObject("FilmRunner").AddComponent<FilmRunner>();
            _runner.EachFrame = () => { Shot(); film = Shot(); };
            WhereTheGameDraws(() =>
            {
                if (film == null) return;
                Color32[] shown = Shot();
                int filmOff = Unlike(film, shown);
                if (filmOff > FilmMayDiffer) filmWrong++;
                var line = $"  {frame} {acts.Run.Now}: film {filmOff} points off;";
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
            Say($"{frame} frames: a pot missing in {missing}, not {Pots} of them in {miscounted}; the film wrong in {filmWrong}");
            Assert.Greater(frame, 50);
            Assert.AreEqual(0, missing, "a pot is not in the picture");
            Assert.AreEqual(0, miscounted, "a pot is there twice or not at all");
            Assert.AreEqual(0, filmWrong, "the film does not show what the game draws");
        }
    }
}
