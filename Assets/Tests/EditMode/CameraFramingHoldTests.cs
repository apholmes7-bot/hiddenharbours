using System.Collections.Generic;
using System.Reflection;
using HiddenHarbours.App;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>A set shot can hold its framing</b> (recording fault, 2026-12-13: the follow camera re-framed
    /// when the player stood up from the oars). In play that re-frame is the designed eased deck zoom and
    /// is left alone; what a recording needs is a way to keep a framing it placed. These pin the hook,
    /// <see cref="CameraFollow.FramingHeld"/>: held, a control change neither swaps the target nor
    /// commits a framing; let go, the camera follows whoever is in control and the policy frames them.
    /// </summary>
    public class CameraFramingHoldTests
    {
        private const float PuntHeight = 9f;
        private readonly List<Object> _objects = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = _objects.Count - 1; i >= 0; i--)
                if (_objects[i] != null) Object.DestroyImmediate(_objects[i]);
            _objects.Clear();
        }

        [Test]
        public void ByDefault_StandingUpRetargetsAndReframes()
        {
            Rig(out CameraFollow follow, out Transform player, out _, out _);
            follow.OnControlModeChanged(new ControlModeChanged(ControlMode.OnDeck));
            follow.TickZoom(200.0);

            Assert.IsFalse(follow.FramingHeld, "nothing in the game holds the framing");
            Assert.AreSame(player, follow.Target, "on deck the camera follows the walking fisher");
            Assert.AreEqual(CameraFraming.Deck, follow.Framing, "and the deck framing commits");
        }

        [Test]
        public void Held_StandingUpKeepsTheShotsTargetAndFraming()
        {
            Rig(out CameraFollow follow, out _, out _, out Transform anchor);
            CameraFraming before = follow.Framing;
            follow.Target = anchor;
            follow.FramingHeld = true;

            follow.OnControlModeChanged(new ControlModeChanged(ControlMode.OnDeck));
            follow.TickZoom(200.0);
            follow.TickZoom(300.0);

            Assert.AreSame(anchor, follow.Target, "the shot's anchor is kept");
            Assert.AreEqual(before, follow.Framing, "no framing is committed while held");
        }

        [Test]
        public void LettingGo_FollowsWhoeverIsInControlAndFramesThem()
        {
            Rig(out CameraFollow follow, out Transform player, out _, out Transform anchor);
            follow.Target = anchor;
            follow.FramingHeld = true;
            follow.OnControlModeChanged(new ControlModeChanged(ControlMode.OnDeck));
            follow.TickZoom(200.0);

            follow.FramingHeld = false;
            Assert.AreSame(player, follow.Target, "letting go hands the camera to the fisher on deck");
            follow.TickZoom(300.0);
            follow.TickZoom(400.0);
            Assert.AreEqual(CameraFraming.Deck, follow.Framing, "and the policy frames the deck again");
        }

        private void Rig(out CameraFollow follow, out Transform player, out Transform boat, out Transform anchor)
        {
            var camGo = New("Camera");
            camGo.AddComponent<Camera>().orthographic = true;
            follow = camGo.AddComponent<CameraFollow>();
            follow.enabled = false;
            player = New("Player").transform;
            boat = New("Boat").transform;
            anchor = New("ShotAnchor").transform;
            typeof(CameraFollow).GetField("_onFootTarget", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(follow, player);
            typeof(CameraFollow).GetField("_boatTarget", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(follow, boat);
            follow.OnActiveBoatChanged(new ActiveBoatChanged("boat.punt", PuntHeight));
            follow.OnControlModeChanged(new ControlModeChanged(ControlMode.Aboard));
            follow.TickZoom(100.0);
            Assert.AreSame(boat, follow.Target, "premise: at the oars the camera follows the boat");
            Assert.AreEqual(CameraFraming.Boat, follow.Framing, "premise: the boat framing is committed");
        }

        private GameObject New(string name)
        {
            var go = new GameObject(name);
            _objects.Add(go);
            return go;
        }
    }
}
