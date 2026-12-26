using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using HiddenHarbours.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>He runs back to her along the wharf: her dash is there before he can step aboard. At St Peters, and at
    /// Nine Mile Creek, whose planks are drawn as high above their plan as they stand.</summary>
    public partial class DoryAtSeaLevelPlayTests
    {
        private static readonly string[] DashHulls = { PierHull, "CapeIslander" };
        /// <summary>The hull that lies at his own berth by the St Peters pier; the other is looked at in the creek.</summary>
        private const string PierHull = "LobsterBoat";
        private const float RunSeconds = 60f;

        private void StandAt(Vector2 at)
        {
            var body = _player.GetComponent<Rigidbody2D>();
            if (body != null) { body.position = at; body.linearVelocity = Vector2.zero; }
            _player.position = new Vector3(at.x, at.y, _player.position.z);
        }

        /// <summary>From her deck: ashore by the key, the line dropped, far enough inland that she is let go, and back
        /// at a run to where he can board her.</summary>
        private IEnumerator RunBackToHer(string when, HelmOverlayHost host, List<string> failures)
        {
            var boat = _dory.GetComponent<BoatController>();
            bool looks = LooksAshore();
            if (looks) yield return Press(ControlMode.OnFoot);
            _switcher.ConfigureDeckFacing(null);
            if (_switcher.Mode != ControlMode.OnFoot) { Assert.Fail($"{when}: no way ashore (looks {looks})"); }
            yield return new WaitForSeconds(1f);
            if (_switcher.CanToggleMooring()) _switcher.ToggleMooring();
            yield return new WaitForSeconds(1f);

            Vector2 to = _player.position;
            float lift = StandableSurfaces.DrawnLiftNow(to);
            Assert.IsTrue(_switcher.CanInteract(), $"{when}: premise: he can board from where he came out ({WhyNotAboard()})");
            float away = GameServices.Config.HelmLetGoMetres + boat.Hull.LengthMeters + lift;
            Vector2 from = to + (to - (Vector2)_dory.transform.position).normalized * away;
            StandAt(from);
            yield return Frames(10);
            Assert.IsNull(GameServices.Helm.BoatAtHand, when + ": premise: too far off for her");
            Assert.IsNull(host.Dash, when + ": premise: nothing held");

            FieldInfo sprint = typeof(PlayerWalkController).GetField("_sprintSpeed", BindingFlags.Instance | BindingFlags.NonPublic);
            float speed = (float)sprint.GetValue(_player.GetComponent<PlayerWalkController>());
            Assert.Greater(speed, 0f, "premise: he runs");
            Vector2 feet = from, namedAt = from;
            float start = Time.realtimeSinceStartup, last = start, named = -1f, ready = -1f;
            bool boards = false;
            while (!boards && Time.realtimeSinceStartup - start < RunSeconds)
            {
                yield return null;
                float now = Time.realtimeSinceStartup;
                if (named < 0f && ReferenceEquals(GameServices.Helm.BoatAtHand, boat)) { named = now; namedAt = feet; }
                if (ready < 0f && host.HelmReady) ready = now;
                // A long frame of the machine is not a long stride of his.
                feet = Vector2.MoveTowards(feet, to, speed * Mathf.Min(now - last, Time.maximumDeltaTime));
                last = now;
                StandAt(feet);
                boards = _switcher.CanInteract();
            }
            float there = Time.realtimeSinceStartup;
            string told = $"{when}: planks drawn {lift:0.00} m up; she is named {Vector2.Distance(namedAt, feet):0.0} m and {there - named:0.00} s " +
                          $"before he can board, her dash ready {(ready < 0f ? "NOT YET" : $"{there - ready:0.00} s before")}";
            Say(told);
            Debug.Log("[run back] " + told);
            if (!boards) failures.Add(when + ": he never comes near enough to board");
            else if (named < 0f) failures.Add(when + ": he can board and she was not named");
            else if (ready < 0f) failures.Add(when + ": he can board and her dash is not ready");
            StandAt(to);
            yield return Frames(10);
            yield return Press(ControlMode.OnDeck);
            Assert.AreEqual(ControlMode.OnDeck, _switcher.Mode, $"{when}: back aboard ({WhyNotAboard()})");
            _player.GetComponent<DeckWalkController>().SnapTo((Vector2)(_switcher.HelmWorldPosition - _dory.transform.position));
            yield return Frames(5);
            if (_switcher.TakesTheHelmOnThisPress()) yield return Press(ControlMode.Aboard);
        }

        [UnityTest, Timeout(2_400_000)]
        public IEnumerator RunningBackToHerOnTheWharf_HerDashIsReadyBeforeHeCanBoard()
        {
            yield return Begin();
            // One host lives through a play session, and a class that ran before may have cleared it away.
            HelmOverlayHost host = HelmOverlayHost.Instance;
            if (host == null) host = new GameObject("HelmOverlayHost(run back)").AddComponent<HelmOverlayHost>();
            var failures = new List<string>();
            yield return BoardAtThePier();
            yield return TakeTheOars();
            DeepWaterBuoy(out Vector2 mark);
            foreach (string hull in DashHulls)
            {
                PutHer(mark - Vector2.up * LineSpacingMetres);     // no berth to outgrow while she is swapped
                yield return Wear(hull);
                var boat = _dory.GetComponent<BoatController>();
                PlayerBerth slot = boat.Berths.At(StPetersId, StPetersBuilder.DoryMooredPos);
                Assert.IsNotNull(slot, "premise: the pier's berth");
                foreach (float water in hull == PierHull ? Waters : new float[0])
                {
                    _dory.transform.rotation = Quaternion.Euler(0f, 0f, -slot.Heading);
                    PutHer(slot.Centre(boat.Hull));
                    yield return Hold(water);
                    yield return Press(ControlMode.OnDeck);
                    yield return RunBackToHer($"St Peters, {hull}, {Tide(water)}", host, failures);
                }
                PutHer(mark - Vector2.up * LineSpacingMetres);
                yield return Frames(5);
                yield return TravelTo(NineMileCreekId, NineMileCreek);
                Vector2 lies = _dory.transform.position;
                Quaternion heading = _dory.transform.rotation;
                foreach (float water in Waters)
                {
                    _dory.transform.rotation = heading;
                    PutHer(lies);
                    yield return Hold(water);
                    yield return Press(ControlMode.OnDeck);
                    yield return RunBackToHer($"Nine Mile Creek, {hull}, {Tide(water)}", host, failures);
                }
                yield return TravelTo(StPetersId, StPeters);
            }
            Assert.IsEmpty(failures, string.Join("\n", failures));
        }
    }
}