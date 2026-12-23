using System.Collections.Generic;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using HiddenHarbours.Tests.Support;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// Two cases a deckhouse hull with a bridge forward of an open foredeck turned up, on hulls built
    /// here by hand:
    /// <list type="number">
    /// <item><see cref="BoatHelmRoom"/>: an open deck higher than the bridge sole, lying forward of the
    /// wheel, must not stand her on it at a wheel aft of it. With her deck def, only a walk area under
    /// the station in plan counts.</item>
    /// <item><see cref="BoatCabinWalkMath.ClampToSole"/> (through <see cref="DeckWalkController.SeatOnLevel"/>):
    /// a station in a notch of the room's outline must be seated on floor at least one walk-grid cell
    /// wide, never in a sliver beside the notch.</item>
    /// </list>
    /// </summary>
    public sealed class HelmRoomAndSeatClampTests
    {
        private readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = _made.Count - 1; i >= 0; i--) if (_made[i] != null) Object.DestroyImmediate(_made[i]);
            _made.Clear();
        }

        // =====================================================================================
        //  THE ROOM AT THE WHEEL — a higher open deck vetoes only where it lies under her
        // =====================================================================================

        private const int BridgeTag = 6, ForedeckTag = 2;
        private const float BridgeSole = 2.55f, BridgeCeiling = 4.6f, ForedeckSole = 2.757f;
        private const float ForedeckAft = 2.39f, ForedeckForward = 6.70f;
        private static readonly Vector3 Station = new Vector3(0.30f, 0.42f, 3.06f);

        [Test]
        public void AForedeckForwardOfTheBridge_DoesNotVetoTheBridge_AtAWheelAftOfIt()
        {
            HullMeshDef mesh = BridgeBoat();
            BoatInteriorDef def = BridgeDef();
            Assert.AreEqual(0.1f, def.FloorTolerance, 1e-6f, "premise: the default floor tolerance");
            Assert.IsFalse(BoatHelmRoom.CutAt(def, mesh, Station).Opens,
                "premise: by heights alone the foredeck vetoes the bridge");

            HullMeshDef.Cut cut = BoatHelmRoom.CutAt(def, mesh, BridgeDeck(), Station, out string room);

            Assert.AreEqual("bridge_sole", room, "the foredeck lies forward of y 2.39; the wheel is at y 0.42");
            Assert.AreEqual(BridgeTag, cut.Level);
        }

        [Test]
        public void AStationOverThatForedeck_StandsOnIt_AndNoRoomIsCut()
        {
            var overTheForedeck = new Vector3(0.30f, 3.0f, Station.z);

            HullMeshDef.Cut cut = BoatHelmRoom.CutAt(BridgeDef(), BridgeBoat(), BridgeDeck(), overTheForedeck,
                                                     out string room);

            Assert.IsFalse(cut.Opens, "a walk area of the foredeck holds her in plan: she stands on it");
            Assert.IsNull(room);
        }

        [Test]
        public void ADeckWithNoWalkArea_KeepsTheHeightsOnlyAnswer()
        {
            var bare = ScriptableObject.CreateInstance<BoatDeckDef>();
            _made.Add(bare);

            Assert.IsFalse(BoatHelmRoom.CutAt(BridgeDef(), BridgeBoat(), bare, Station, out _).Opens,
                "nothing measured to say where the foredeck lies: it vetoes as before");
        }

        private HullMeshDef BridgeBoat()
        {
            var mesh = ScriptableObject.CreateInstance<HullMeshDef>();
            _made.Add(mesh);
            mesh.LevelTags = new[]
            {
                new HullMeshDef.LevelTag
                {
                    LevelId = "bridge", DeckId = "bridge_sole", Tag = BridgeTag, Enclosed = true,
                    SoleZMeters = BridgeSole, CeilingZMeters = BridgeCeiling,
                },
                new HullMeshDef.LevelTag
                {
                    LevelId = "foredeck", DeckId = "foredeck", Tag = ForedeckTag, Enclosed = false,
                    SoleZMeters = ForedeckSole,
                },
            };
            return mesh;
        }

        private BoatInteriorDef BridgeDef()
        {
            var def = ScriptableObject.CreateInstance<BoatInteriorDef>();
            _made.Add(def);
            def.PixelsPerMetre = 32;
            def.Levels = new[]
            {
                new BoatInteriorLevel
                {
                    Id = "bridge_sole", SoleZMeters = BridgeSole,
                    Outline = new[]
                    {
                        new Vector2(-1.2f, -1.5f), new Vector2(1.2f, -1.5f), new Vector2(1.2f, 2.2f), new Vector2(-1.2f, 2.2f),
                    },
                },
            };
            return def;
        }

        /// <summary>Her deck: the foredeck forward at its own height, and the bridge sole aft.</summary>
        private BoatDeckDef BridgeDeck()
        {
            var deck = ScriptableObject.CreateInstance<BoatDeckDef>();
            _made.Add(deck);
            deck.Areas = new[]
            {
                DeckArea.From("foredeck", DeckAreaKind.Deck, new[]
                {
                    new Vector3(-1.2f, ForedeckAft, ForedeckSole), new Vector3(1.2f, ForedeckAft, ForedeckSole),
                    new Vector3(1.2f, ForedeckForward, ForedeckSole), new Vector3(-1.2f, ForedeckForward, ForedeckSole),
                }),
                DeckArea.From("bridge", DeckAreaKind.Deck, new[]
                {
                    new Vector3(-1.2f, -1.5f, BridgeSole), new Vector3(1.2f, -1.5f, BridgeSole),
                    new Vector3(1.2f, 2.2f, BridgeSole), new Vector3(-1.2f, 2.2f, BridgeSole),
                }),
            };
            return deck;
        }

        // =====================================================================================
        //  THE SEAT — never in a strip of sole narrower than the walk grid
        // =====================================================================================

        private static readonly Vector2 InTheNotch = new Vector2(0.30f, 0.42f);

        /// <summary>A sole with a seat hole turned into a notch open forward: the notch spans x
        /// −0.18..<paramref name="notchRight"/>, y −0.11..0.79, and a strip of sole runs up its right side
        /// to x 0.79.</summary>
        private static BoatInteriorLevel NotchedSole(float notchRight) => new BoatInteriorLevel
        {
            Id = "bridge_sole",
            SoleZMeters = BridgeSole,
            Outline = new[]
            {
                new Vector2(-0.60f, -0.60f), new Vector2(0.79f, -0.60f), new Vector2(0.79f, 0.79f),
                new Vector2(notchRight, 0.79f), new Vector2(notchRight, -0.11f), new Vector2(-0.18f, -0.11f),
                new Vector2(-0.18f, 1.20f), new Vector2(-0.60f, 1.20f),
            },
        };

        [TestCase(0.78f, TestName = "TheReportedOutline_TwoEdgesEquallyNear")]
        [TestCase(0.775f, TestName = "TheStripsEdgeStrictlyNearer")]
        public void ASeatInANotch_LandsOnFloorWithStandingRoom_NotInTheSliverBesideIt(float notchRight)
        {
            BoatInteriorLevel level = NotchedSole(notchRight);
            Assert.IsFalse(DeckAreaMath.Contains(level.Outline, InTheNotch), "premise: the station is in the notch");
            Assert.Less(0.79f - notchRight, (float)BoatCabinWalkMath.WalkGridCellMetres,
                "premise: the strip beside the notch is narrower than one walk-grid cell");

            Vector2 seat = DeckWalkController.SeatOnLevel(level, InTheNotch);

            Assert.IsTrue(BoatCabinWalkMath.IsStandable(level, seat), $"seat {Show(seat)} is not on the sole");
            Assert.Less(seat.x, -0.18f, $"seat {Show(seat)} is in the strip x {notchRight}..0.79, not on the floor west of the notch");
            Assert.GreaterOrEqual(new CabinLevelGrid(level).ComponentAt(seat), 0,
                $"seat {Show(seat)} stands on no cell of the walk grid");
        }

        [Test]
        public void EveryPointInTheNotch_IsClampedOntoTheWalkGrid()
        {
            BoatInteriorLevel level = NotchedSole(0.78f);
            var grid = new CabinLevelGrid(level);
            int asked = 0;
            for (float y = -0.10f; y < 0.79f; y += 0.03f)
            {
                for (float x = -0.17f; x < 0.78f; x += 0.03f)
                {
                    var wanted = new Vector2(x, y);
                    if (DeckAreaMath.Contains(level.Outline, wanted)) continue;
                    asked++;
                    Vector2 got = BoatCabinWalkMath.ClampToSole(level, wanted, wanted);
                    Assert.IsTrue(BoatCabinWalkMath.IsStandable(level, got), $"{Show(wanted)} -> {Show(got)} off the sole");
                    Assert.GreaterOrEqual(grid.ComponentAt(got), 0, $"{Show(wanted)} -> {Show(got)} on no walk-grid cell");
                    Assert.IsFalse(got.x > 0.78f && got.y > -0.11f && got.y < 0.79f,
                        $"{Show(wanted)} -> {Show(got)} in the 1 cm strip beside the notch");
                }
            }
            Assert.Greater(asked, 100, "premise: the sweep asked about the notch");
        }

        [Test]
        public void AWalkerPressedIntoAnOrdinaryWall_IsStillClampedToItsNearestPoint()
        {
            var room = new BoatInteriorLevel
            {
                Id = "room", SoleZMeters = 0f,
                Outline = new[] { new Vector2(-1f, -1f), new Vector2(1f, -1f), new Vector2(1f, 1f), new Vector2(-1f, 1f) },
            };

            Vector2 got = BoatCabinWalkMath.ClampToSole(room, new Vector2(1.2f, 0.3f), Vector2.zero);

            Assert.AreEqual(1f - BoatCabinWalkMath.ClearEpsilonMetres, got.x, 1e-5f);
            Assert.AreEqual(0.3f, got.y, 1e-5f);
        }

        private static string Show(Vector2 p) => $"({p.x:0.000}, {p.y:0.000})";
    }
}
