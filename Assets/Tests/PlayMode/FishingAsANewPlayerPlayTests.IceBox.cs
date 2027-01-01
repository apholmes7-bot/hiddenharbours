using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.Boats;

namespace HiddenHarbours.Tests.PlayMode
{
    public sealed partial class FishingAsANewPlayerPlayTests
    {
        /// <summary>The ice box in his dory whichever way she lies: open and empty, with a cod on ice, and shut.</summary>
        [UnityTest, Timeout(900_000)]
        public IEnumerator Seen_TheIceBoxWhicheverWaySheLies()
        {
            yield return Begin(onTheSlip: false);
            _close = CloseMeters;
            yield return BoardHer();
            var box = _player.GetComponentInParent<DeckIceBox>();
            _player.GetComponent<HiddenHarbours.Player.DeckWalkController>().SnapToDeckLocal(new Vector2(0f, -1.15f));
            var body = box.GetComponent<Rigidbody2D>();
            var drawn = box.transform.Find("DeckContainer").GetComponent<SpriteRenderer>();
            foreach (string what in new[] { "empty", "cod-on-ice", "shut" })
            {
                if (what == "cod-on-ice") { Assert.IsTrue(box.GetComponent<ShipHold>().TryAdd(ACod(1.6f))); Assert.IsTrue(box.TryAddIce(1)); }
                if (what == "shut") box.SetLid(true);
                FilmClose("ice-box-" + what);
                for (int k = 0; k < 8; k++)
                    for (int i = 0; i < 6; i++)
                    {
                        if (body != null) { body.angularVelocity = 0f; body.rotation = -45f * k; }
                        box.transform.rotation = Quaternion.Euler(0f, 0f, -45f * k);
                        yield return null;
                        if (i < 5 || (k != 0 && k != 4)) continue;
                        // Bow away he stands this side of the box and hides it; bow toward us it hides him.
                        var hull = box.GetComponentInChildren<HiddenHarbours.Art.IsoFacetHullRenderer>();
                        Transform figure = _player.GetComponent<HiddenHarbours.Player.DeckRiderMeshPresenter>().Figure.FacetTransform;
                        var block = new MaterialPropertyBlock();
                        drawn.GetPropertyBlock(block);
                        float low = block.GetFloat("_HHDeckOccluderId"), his = hull.FigureId(figure.position.z);
                        Assert.Greater(low, 0f, "the box has no place on her deck");
                        Assert.AreEqual(k == 0, his > low - 0.5f / 255f && his <= hull.DeckOccupants.OccluderIdTop + 0.5f / 255f, $"{what}, way {k}: he hides the box");
                    }
                StopFilm();
                Assert.IsTrue(drawn.enabled && drawn.sprite != null, what);
            }
        }
    }
}
