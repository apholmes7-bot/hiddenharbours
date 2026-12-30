using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;
using HiddenHarbours.Player;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>A cast from somebody else's boat is refused in words also when his own boat is not there to say
    /// them: once a press, only with the rod in hand, and never while something else owns the key.</summary>
    public class AnothersDeckCastRefusalTests
    {
        private readonly List<Object> _spawned = new();
        private readonly List<string> _said = new();
        private AnothersDeckCastRefusal _refusal;

        private void OnNotice(DevNotice n) => _said.Add(n.Text);

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            InteractionGate.Reset();
            CastActionClaim.Reset();
            EventBus.Clear<DevNotice>();
            ToolInHand.Holding(ToolDef.RodId, _spawned);
            EventBus.Subscribe<DevNotice>(OnNotice);
            var go = new GameObject("refusal"); _spawned.Add(go);
            _refusal = go.AddComponent<AnothersDeckCastRefusal>();
            _refusal.OnCarriedAboardChanged(new CarriedAboardChanged(true));
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.Clear<DevNotice>();
            CastActionClaim.Reset();
            GameServices.Reset();
            _said.Clear();
            foreach (Object o in _spawned) if (o != null) Object.DestroyImmediate(o);
            _spawned.Clear();
        }

        [Test]
        public void HeIsToldOncePerPress()
        {
            _refusal.Tick(true);
            Assert.IsEmpty(_said, "a key already down as he steps aboard is not a cast");
            _refusal.Tick(false);
            _refusal.Tick(true);
            _refusal.Tick(true);
            CollectionAssert.AreEqual(new[] { DevFishingInput.NoticeCastOnAnothersDeck }, _said);
        }

        [Test]
        public void ItIsSilent_WithoutTheRod_OrWhenAnotherThingHasTheKey_OrBackAshore()
        {
            _refusal.Tick(false);
            CastActionClaim.IsClaimed = true;
            _refusal.Tick(true);
            CastActionClaim.Reset();
            _refusal.Tick(false);
            ToolInHand.Empty(_spawned);
            _refusal.Tick(true);
            _refusal.OnCarriedAboardChanged(new CarriedAboardChanged(false));
            _refusal.Tick(false);
            _refusal.Tick(true);
            Assert.IsEmpty(_said);
        }
    }
}
