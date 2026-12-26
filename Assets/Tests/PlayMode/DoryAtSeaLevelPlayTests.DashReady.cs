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
    /// <summary>He runs back to her along the wharf: her dash has begun to load soon enough to be there when he steps aboard. At St Peters, and at
    /// Nine Mile Creek, whose planks are drawn as high above their plan as they stand.</summary>
    public partial class DoryAtSeaLevelPlayTests
    {
        private static readonly string[] DashHulls = { "LobsterBoat", "CapeIslander" };
        /// <summary>Where the game lays a boat too big for the dory's place at the pier head.</summary>
        private const string BigBerthId = "player_berth.st_peters_ladder";
        /// <summary>What her dash is given to load in, at a run. Counted in the metres he covers in it, so that a slow
        /// machine changes nothing.</summary>
        private const float RunToLoadSeconds = 0.8f;
        private const float StrideMetres = 0.1f;
        private const float HangSeconds = 60f;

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
            Vector2 feet = from;
            float walked = 0f, named = -1f;
            bool boards = false;
            for (int strides = Mathf.CeilToInt(away / StrideMetres) + 1; strides > 0 && !boards; strides--)
            {
                StandAt(feet);
                yield return null;
                yield return null;                  // the switcher has looked at where he stands now
                if (named < 0f && ReferenceEquals(GameServices.Helm.BoatAtHand, boat)) named = walked;
                boards = _switcher.CanInteract();
                feet = Vector2.MoveTowards(feet, to, StrideMetres);
                walked += StrideMetres;
            }
            walked -= StrideMetres;
            float lead = named < 0f ? 0f : walked - named, owed = RunToLoadSeconds * speed;
            string told = $"{when}: planks drawn {lift:0.00} m up; her dash begins to load {lead:0.0} m before he can board, " +
                          $"{lead / speed:0.00} s at a run of {speed:0.0} m/s";
            Say(told);
            Debug.Log("[run back] " + told);
            if (!boards) failures.Add(when + ": he never comes near enough to board");
            else if (lead < owed) failures.Add($"{when}: her dash begins to load {lead:0.0} m before he can board, and a run asks {owed:0.0} m");
            for (float until = Time.realtimeSinceStartup + HangSeconds; !host.HelmReady && Time.realtimeSinceStartup < until;) yield return null;
            Assert.IsTrue(host.HelmReady, when + ": her dash never comes");            StandAt(to);
            yield return Frames(10);
            yield return Press(ControlMode.OnDeck);
            Assert.AreEqual(ControlMode.OnDeck, _switcher.Mode, $"{when}: back aboard ({WhyNotAboard()})");
            _player.GetComponent<DeckWalkController>().SnapTo((Vector2)(_switcher.HelmWorldPosition - _dory.transform.position));
            yield return Frames(5);
            if (_switcher.TakesTheHelmOnThisPress()) yield return Press(ControlMode.Aboard);
        }

        [UnityTest, Timeout(2_400_000)]
        public IEnumerator RunningBackToHerOnTheWharf_HerDashLoadsInTime()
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
                PlayerBerth slot = boat.Berths.ById(BigBerthId);
                Assert.IsNotNull(slot, "premise: the pier's berth");
                Assert.IsTrue(slot.Fits(boat.Hull), $"premise: {hull} fits it");
                foreach (float water in Waters)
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