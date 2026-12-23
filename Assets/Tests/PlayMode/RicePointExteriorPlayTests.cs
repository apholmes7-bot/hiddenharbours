#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using HiddenHarbours.App;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HiddenHarbours.Tests.PlayMode
{
    public sealed class RicePointExteriorPlayTests : RicePointSceneFixture
    {
        [UnityTest]
        public IEnumerator BothDecksRegisterForFootfallsAndTheWreckHasALowWaterCircuit()
        {
            yield return LoadDirect();
            var land = RegionScene.GetRootGameObjects().Single(o => o.name == "LandRegion");
            var decks = land.GetComponentsInChildren<NmcWharfWalkSurface>();
            Assert.That(decks.Length, Is.EqualTo(2));
            foreach (var deck in decks)
                foreach (Transform tile in deck.transform)
                    Assert.That(StandableSurfaces.TryGetDeckElevationNow(tile.position, out float z) &&
                        z > Plan.Region.TideAmplitude, deck.name + " " + tile.name);

            SetHour(8 + 18 / 60d + 44 / 3600d);
            for (int i = 0; i < 3; i++) yield return null;
            Physics2D.SyncTransforms();
            var wreck = land.GetComponentInChildren<BeachedWreck>().Wreck;
            var outline = wreck.SolidOutline;
            Assert.That(outline.Length, Is.GreaterThan(4));
            // Offset the convex outline by half the clear strip, meeting successive
            // parallel edges at their intersection. Sample the whole closed path.
            Vector2 Point(int i)
            {
                int n = outline.Length;
                Vector2 a = outline[(i + n - 1) % n], b = outline[i % n], c = outline[(i + 1) % n];
                Vector2 left = Vector2.Perpendicular(b - a).normalized;
                Vector2 next = Vector2.Perpendicular(c - b).normalized;
                return wreck.Position + b - .7f * (left + next) / (1 + Vector2.Dot(left, next));
            }
            var obstacles = land.GetComponentsInChildren<PolygonCollider2D>();
            for (int i = 0; i < outline.Length; i++)
            {
                Vector2 a = Point(i), b = Point(i + 1);
                int steps = Mathf.CeilToInt(Vector2.Distance(a, b) * 4);
                for (int j = 0; j < steps; j++)
                {
                    Vector2 p = Vector2.Lerp(a, b, (float)j / steps);
                    Assert.That(TidalWalkability.IsWalkableNow(p), Is.True, "No footing at " + p);
                    foreach (var obstacle in obstacles)
                        if (Vector2.Distance(p, obstacle.ClosestPoint(p)) < .35f)
                            Assert.Fail(obstacle.name + " narrows the walk at " + p);
                }
            }
        }
    }
}
#endif
