#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using HiddenHarbours.App;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>In the real St Peters: somebody in the lupins has them on both sides, and a rose bush is in the way.</summary>
    public class PlantGivePlayTests
    {
        WharfNightStage _stage;

        [UnityTearDown]
        public IEnumerator TearDown() { if (_stage != null) yield return _stage.TearDown(); _stage = null; }

        [UnityTest, Timeout(600000)]
        public IEnumerator ThePlayerStandsInAPatch_AndNotInABush()
        {
            _stage = new WharfNightStage("StPeters", "PlantGive");
            yield return _stage.Load();
            foreach (var opening in Object.FindObjectsByType<ArrivalOpening>(FindObjectsSortMode.None)) opening.enabled = false;
            GameServices.OpeningCinematicRunning = false;
            var field = Object.FindFirstObjectByType<PlantField>();
            Transform player = GameServices.PlayerTransform;
            var body = player.GetComponent<Rigidbody2D>();
            var sites = field.GiveSites().ToList();

            Vector2 lupins = sites.First(s => s.species.SpeciesKey == "Lupin" && s.group != null && s.size == Vector2.zero &&
                Physics2D.OverlapCircle(s.root, 1f) == null).root;
            yield return Stand(player, body, lupins + Vector2.up * .3f);
            Assert.That(field.PartDrawCount, Is.GreaterThan(0), "the patch is drawn in two parts");
            int order = player.GetComponent<SpriteRenderer>().sortingOrder;
            var parts = field.GetComponentsInChildren<SortingGroup>().Where(g => g.name == "Behind" || g.name == "InFront")
                .Where(g => Mathf.Abs(g.sortingOrder - order) == 1).ToList();
            Assert.That(parts.Any(g => g.name == "Behind" && g.sortingOrder == order - 1), Is.True);
            Assert.That(parts.Any(g => g.name == "InFront" && g.sortingOrder == order + 1), Is.True);

            var bush = sites.First(s => s.size.x > 1f && s.species.SpeciesKey == "WildRose" &&
                Physics2D.OverlapCircle(s.middle + Vector2.down * 2f, .8f) == null);
            yield return Stand(player, body, bush.middle + Vector2.down * 2f);
            Assert.That(field.SolidBushCount, Is.GreaterThan(0));
            // The player's collider hangs below his drawn feet, and the bush is moved by as much.
            var feet = player.GetComponent<CircleCollider2D>();
            Vector2 seen = bush.middle + (feet != null ? feet.offset : Vector2.zero);
            var solid = Physics2D.OverlapPointAll(seen).FirstOrDefault(c => c.name == "SolidBush");
            Assert.That(solid, Is.Not.Null); Assert.That(solid.name, Is.EqualTo("SolidBush"));
        }

        static IEnumerator Stand(Transform player, Rigidbody2D body, Vector2 at)
        {
            player.position = new Vector3(at.x, at.y, player.position.z);
            body.position = at; body.linearVelocity = Vector2.zero; Physics2D.SyncTransforms();
            for (int i = 0; i < 60; i++) yield return null;   // the camera comes along, and the field looks again
        }
    }
}
#endif
