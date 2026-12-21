using System.Collections;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HiddenHarbours.Tests.PlayMode
{
    public class RegionWalkerSortingPlayTests
    {
        [UnityTest]
        public IEnumerator DirectRegionWalkerCrossesTheQuayLampInBothDirections()
        {
            const float lampY = 87f;
            int lamp = EffectSorting.BandOrderAt(lampY);
            var go = new GameObject("region walker");
            go.SetActive(false);
            try
            {
                var sprite = go.AddComponent<SpriteRenderer>();
                go.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
                go.AddComponent<CircleCollider2D>();
                go.AddComponent<IsoCharacterSprite>();
                var walk = go.AddComponent<PlayerWalkController>();
                go.transform.position = Vector3.up * (lampY + 0.5f);
                go.SetActive(true);
                walk.enabled = false;
                yield return null;
                Assert.Less(sprite.sortingOrder, lamp);
                go.transform.position = Vector3.up * (lampY - 0.5f);
                yield return null;
                Assert.Greater(sprite.sortingOrder, lamp);
                go.transform.position = Vector3.up * (lampY + 0.5f);
                yield return null;
                Assert.Less(sprite.sortingOrder, lamp);
                Assert.AreEqual(1, go.GetComponents<YSortSprite>().Length);
            }
            finally { Object.Destroy(go); }
        }
    }
}
