using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>One press at a cleat, one line on or off, from her deck or from the dock.</summary>
    public class DockLineHandTests
    {
        private sealed class Ashore : IMooringCleat
        {
            public string Id => $"at{WorldPosition.x}";
            public CleatSide Side => CleatSide.Shore;
            public Vector2 WorldPosition { get; set; }
            public float ElevationMeters => 5.35f;
        }

        // She lies bow north with the dock to starboard.
        private static readonly Vector2[] Fittings =
            { new Vector2(0f, 5f), new Vector2(-1.3f, -6f), new Vector2(1.3f, -6f) };
        private readonly Ashore _ahead = new Ashore { WorldPosition = new Vector2(3f, 7f) };
        private readonly Ashore _astern = new Ashore { WorldPosition = new Vector2(3f, -7f) };
        private readonly List<DockLine> _on = new List<DockLine>();

        [SetUp] public void SetUp() => _on.Clear();

        private DockLineOffer Deck(int fitting) => DockLineHand.AtHerFitting(fitting, Fittings, Vector2.zero, 0f,
            new IMooringCleat[] { _ahead, _astern }, _on, DockLineSettings.Default);
        private DockLineOffer Dock(IMooringCleat cleat) => DockLineHand.AtTheDock(cleat, Fittings, Vector2.zero, 0f,
            _on, DockLineSettings.Default);

        [Test]
        public void FromHerDeck_APressThrowsToTheCleatAhead_AndTheNextPressLetsItGo()
        {
            DockLineOffer o = Deck(0);
            Assert.AreEqual(DockLinePress.Throw, o.Press);
            Assert.AreSame(_ahead, o.Line.Ashore);
            Assert.AreEqual(DockLineKind.Bow, o.Line.Kind);
            _on.Add(o.Line);
            Assert.AreEqual(DockLinePress.LetGo, Deck(0).Press);
            Assert.AreEqual(DockLinePress.Throw, Deck(2).Press, "her other line is still to do");
            Assert.AreSame(_astern, Deck(2).Line.Ashore);
        }

        [Test]
        public void TheFittingOnHerFarSide_OffersNothing()
            => Assert.AreEqual(DockLinePress.Nothing, Deck(1).Press, "its line would lie across her");

        [Test]
        public void FromTheDock_TheNearestBareFitting_AndThenItLetsGo()
        {
            DockLineOffer o = Dock(_astern);
            Assert.AreEqual(DockLinePress.Throw, o.Press);
            Assert.AreEqual(2, o.Line.Fitting);
            _on.Add(o.Line);
            Assert.AreEqual(DockLinePress.LetGo, Dock(_astern).Press);
            Assert.AreEqual(0, Dock(_ahead).Line.Fitting);
        }

        [Test]
        public void EveryLineThatCanBePutOn_CanBeLetGoFromEitherEnd()
        {
            _on.Add(Deck(0).Line);
            _on.Add(Deck(2).Line);
            foreach (DockLine line in _on)
            {
                Assert.AreEqual(DockLinePress.LetGo, Deck(line.Fitting).Press);
                Assert.AreEqual(DockLinePress.LetGo, Dock(line.Ashore).Press);
            }
        }

        [Test]
        public void ACleatOutOfReach_OffersNothing()
            => Assert.AreEqual(DockLinePress.Nothing, Dock(new Ashore { WorldPosition = new Vector2(3f, 40f) }).Press);
    }
}
