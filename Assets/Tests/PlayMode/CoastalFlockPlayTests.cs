using System.Linq;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.PlayMode
{
    public class CoastalFlockPlayTests
    {
        static CoastalBirdLibrary Library => Resources.Load<CoastalBirdLibrary>("CoastalBirdLibrary");

        [Test]
        public void RealPoolHasOneShadowPerBirdNoInteractionAndDoesNotOwnGullCalls()
        {
            var flock = Resources.FindObjectsOfTypeAll<CoastalFlock>().Single(f => f.gameObject.scene.IsValid());
            Assert.IsFalse(ReferenceEquals(GameServices.BirdPresence,flock));
            Assert.AreEqual(1+Library.Places.Sum(p => p.Site.cap),flock.PoolSize);
            Assert.IsEmpty(flock.GetComponentsInChildren<Collider2D>(true));
            Assert.IsEmpty(flock.GetComponentsInChildren<Collider>(true));
            Assert.IsFalse(flock.GetComponentsInChildren<MonoBehaviour>(true).Any(c => c is IInteractable));
            for (int i = 0; i < flock.PoolSize; i++)
            {
                Transform body = flock.BirdTransform(i);
                Assert.AreEqual(1,body.GetComponents<SpriteShadow>().Length);
                Assert.AreEqual(Vector3.one,body.localScale);
                Assert.IsNotNull(body.GetComponent<SpriteRenderer>().sprite);
            }
        }

        [TestCase(true,3,false),TestCase(false,3,true),TestCase(true,5,true)]
        public void WalkAlongPathIsQuietButRunningIsNot(bool path, float speed, bool flees)
        {
            var lib = Library;
            var k = lib.Species.Single(s => s.Id == "bird.great_blue_heron").Profile.react;
            var fright = new BirdFright();
            for (int i = 0; i <= 16; i++)
            {
                Vector2 now = Vector2.right*Mathf.Max(9,19-i*speed*.25f);
                Vector2 before = Vector2.right*Mathf.Max(9,19-(i-8)*speed*.25f);
                double closing = CoastalFlock.ClosingSpeed(before,now,Vector2.zero,path && speed <= lib.MaxWalkingSpeed,k.slow_ms);
                fright.Step(k,now.x,closing,0,.25);
            }
            Assert.AreEqual(flees,fright.Mode == BirdFright.Phase.Away);
        }

        [Test]
        public void ShortStepsAndStopsLeaveHeronFeedingAtSevenMetres()
        {
            var k = Library.Species.Single(s => s.Id == "bird.great_blue_heron").Profile.react;
            var fright = new BirdFright();
            // One quarter-second step at walking speed and seven ticks at rest per two seconds.
            for (int step = 1; step <= 20; step++)
            for (int tick = 0; tick < 8; tick++)
            {
                float distance = 22-step*.75f;
                double closing = CoastalFlock.ClosingSpeed(Vector2.right*(distance+.75f),
                    Vector2.right*distance,Vector2.zero,false,k.slow_ms);
                fright.Step(k,distance,closing,0,.25);
                Assert.AreNotEqual(BirdFright.Phase.Away,fright.Mode);
            }
            for (int i = 0; i < 28; i++) fright.Step(k,7,0,0,.25);
            Assert.AreEqual(BirdFright.Phase.Calm,fright.Mode);
            Assert.AreEqual(6.5,k.flee_radius_m);
            Assert.AreEqual(16,k.flee_hasty_m);
        }

        [Test]
        public void FullDownwindReachesNineAndThreeQuarters()
        {
            var k = Library.Species.Single(s => s.Id == "bird.great_blue_heron").Profile.react;
            var fright = new BirdFright();
            for (int i = 0; i < 12; i++) fright.Step(k,9.74,0,BirdFright.WindAlong(1,-1,6,-6,Library.FullWindSpeed),.25);
            Assert.AreEqual(BirdFright.Phase.Away,fright.Mode);
        }
    }
}
