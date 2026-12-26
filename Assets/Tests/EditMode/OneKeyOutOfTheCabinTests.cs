#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HiddenHarbours.App;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// Out of a redrawn wheelhouse on one held key, from every place in it, at every length of frame. The opening of the
    /// game walks the player out of one: a long frame's step once carried her through the console into a corner of floor
    /// before it, and the key to the door held her there.
    /// </summary>
    public class OneKeyOutOfTheCabinTests
    {
        const float Pace = 1.4f;              // the arrival's cabin walk (ArrivalOpening)
        const float NetMetres = 0.04f;
        static readonly float[] Frames = { 1f / 60f, 0.1f, 0.2f, 1f / 3f };   // the last is the longest tick the project allows

        /// <summary>The drawings whose boats have one wheelhouse and one door out of it.</summary>
        static readonly string[] Drawings = { "capeIslanderIsoRig.js", "lobsterBoatVariantsIsoRig.js" };

        /// <summary>Every such boat on her redrawn hull, whichever is redrawn next.</summary>
        static IEnumerable<string> RedrawnHouses() =>
            AssetDatabase.FindAssets("t:BoatInteriorDef", new[] { "Assets/_Project/Data/Boats/Interiors" })
                .Select(g => AssetDatabase.LoadAssetAtPath<BoatInteriorDef>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(d => d != null && d.SourceSidecar.EndsWith(".walk.json") && Drawings.Any(r => d.SourceHullRig.EndsWith(r)) && d.Levels.Any(l => l.Id == "house_sole"))
                .Select(d => d.name).OrderBy(n => n, System.StringComparer.Ordinal);

        static BoatInteriorDef Load(string name) =>
            AssetDatabase.LoadAssetAtPath<BoatInteriorDef>($"Assets/_Project/Data/Boats/Interiors/{name}.asset");

        static BoatInteriorLevel House(BoatInteriorDef def) => def.Levels.Single(l => l.Id == "house_sole");

        static List<Vector2> Places(BoatInteriorLevel house)
        {
            Vector4 b = DeckAreaMath.BoundsOf(house.Outline);
            var all = new List<Vector2>();
            for (float x = b.x + 0.5f * NetMetres; x < b.z; x += NetMetres)
                for (float y = b.y + 0.5f * NetMetres; y < b.w; y += NetMetres)
                    if (BoatCabinWalkMath.IsStandable(house, new Vector2(x, y))) all.Add(new Vector2(x, y));
            return all;
        }

        /// <summary>Her walk below as the arrival runs it: the game's own ArrivalCabinWalk and the game's own door, on a
        /// boat of nothing else, drawn bow up from straight above so that a key on the screen is that key on the floor.
        /// ArrivalCabinWalk.TryOpen wants a whole boat; its constructor is taken instead, as IntroCabinDoorwayReplayTests does.</summary>
        sealed class HerWalk : System.IDisposable
        {
            const float BowUp = 0f, FromAbove = 90f;
            readonly GameObject _boat = new GameObject("OneKeyBoat");
            readonly ArrivalCabinWalk _walk;

            public HerWalk(BoatInteriorDef def)
            {
                SpriteRenderer outside = Part<SpriteRenderer>(), room = Part<SpriteRenderer>();
                var interior = _boat.AddComponent<BoatInterior>();
                interior.Configure(def, outside, room, null, room.transform, _boat.transform, new Sprite[1], 1, false, 0f, 0f, 0f, 0f);
                var door = Part<BoatCabinDoor>();
                door.Configure(interior, "test.one_key.cabin_door", -1, 1f, "", "");
                door.SetOpen(true);
                Assert.GreaterOrEqual(door.RoomLevelIndex, 0, "her door opens into no room");
                ConstructorInfo made = typeof(ArrivalCabinWalk).GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic).Single();
                _walk = (ArrivalCabinWalk)made.Invoke(new object[] { interior, door, null, door.RoomLevelIndex,
                                                                     def.Levels[door.RoomLevelIndex], FromAbove, false, Pace });
                Assert.IsTrue(_walk.GoBelow(), "her cabin refused the entry");
            }

            public Vector2 At => _walk.LocalPosition;
            public void StandAt(Vector2 place) => _walk.SeedFromWorld(_boat.transform, place, BowUp);
            public void Frame(Vector2 key, float seconds) => _walk.Step(key, seconds, BowUp, 0f);
            public void Dispose() => Object.DestroyImmediate(_boat);

            T Part<T>() where T : Component
            {
                var part = new GameObject(typeof(T).Name).AddComponent<T>();
                part.transform.SetParent(_boat.transform, false);
                return part;
            }
        }

        [Test]
        public void EveryRedrawnHouseIsWalked() =>
            CollectionAssert.IsSupersetOf(RedrawnHouses().ToArray(),
                                          new[] { "CapeIslanderIso", "LobsterInshoreHardtopNorthumberlandIso", "LobsterInshoreOpenNorthumberlandIso" });

        [Test]
        public void FromEveryPlaceBelow_TheKeyToTheDoor_TakesHerToIt([ValueSource(nameof(RedrawnHouses))] string name,
                                                                     [ValueSource(nameof(Frames))] float seconds)
        {
            BoatInteriorDef def = Load(name);
            BoatInteriorLevel house = House(def);
            Vector2 sill = BoatCabinThreshold.PointOf(def.Door);
            List<Vector2> places = Places(house);
            Assert.Greater(places.Count, 100, "her sole is hardly there");
            var held = new List<string>();
            using (var her = new HerWalk(def))
                foreach (Vector2 from in places)
                {
                    her.StandAt(from);
                    Assert.Less(Vector2.Distance(from, her.At), 0.001f, "she was not stood where the walk begins");
                    for (float left = 8f; left > 0f && !BoatCabinThreshold.IsInBand(def.Door, her.At); left -= seconds)
                        her.Frame((sill - her.At).normalized, seconds);
                    if (!BoatCabinThreshold.IsInBand(def.Door, her.At)) held.Add($"{from} -> {her.At}");
                }
            Assert.IsEmpty(held, $"{name} at {1f / seconds:0} frames a second: {held.Count} of {places.Count} places hold her: " +
                                 string.Join("; ", held.Take(6)));
        }

        /// <summary>The wheel stands on the floor of the house and the chair is a thing on that floor: were it cut out of
        /// the floor's edge, the wheel would stand in no room and the doorway could not carry her past the chair.</summary>
        [Test]
        public void TheWheelStandsInTheHouse_AndTheChairOnItsFloor([ValueSource(nameof(RedrawnHouses))] string name)
        {
            BoatInteriorDef def = Load(name);
            BoatInteriorLevel house = House(def);
            var deck = AssetDatabase.LoadAssetAtPath<BoatDeckDef>($"Assets/_Project/Data/Boats/Decks/{name}.asset");
            Assert.IsTrue(DeckAreaMath.Contains(house.Outline, deck.HelmStationLocalMeters), "the wheel");
            BoatInteriorAnchor chair = def.Anchors.Single(a => a.Action == "sit");
            Assert.IsTrue(DeckAreaMath.Contains(house.Outline, chair.FurniturePoint), "the chair");
            Assert.IsTrue(house.Obstructions.Any(o => o.Treatment == "wall" && DeckAreaMath.Contains(o.Footprint, chair.FurniturePoint)));
        }

        /// <summary>Whatever place she gets down to, on any boat, she is on the floor: a step aside from a place that
        /// furniture holds, or in the middle of the floor when the place is not on it.</summary>
        [Test]
        public void NobodyIsStoodNowhere()
        {
            int asked = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:BoatInteriorDef", new[] { "Assets/_Project/Data/Boats/Interiors" }))
            {
                var def = AssetDatabase.LoadAssetAtPath<BoatInteriorDef>(AssetDatabase.GUIDToAssetPath(guid));
                foreach (BoatInteriorLevel level in def.Levels.Where(l => l != null && l.IsUsable() && l.Obstructions != null))
                {
                    Vector2 middle = BoatCabinWalkMath.CentroidOf(level.Outline);
                    IEnumerable<Vector2> places = level.Obstructions.Where(BoatCabinWalkMath.Blocks)
                        .SelectMany(o => o.Footprint.Append(BoatCabinWalkMath.CentroidOf(o.Footprint)));
                    foreach (Vector2 place in places)
                        foreach (Vector2 far in new[] { Vector2.zero, new Vector2(30f, 0f), new Vector2(0f, -30f) })
                        {
                            Vector2 got = BoatCabinWalkMath.ClampToSole(level, place + far, place + far);
                            Assert.IsTrue(BoatCabinWalkMath.IsStandable(level, got), $"{def.name} {level.Id}: from {place + far} she is stood at {got}");
                            asked++;
                        }
                }
            }
            Assert.Greater(asked, 100);
        }

        /// <summary>Furniture from wall to wall across a long floor: a step from its end she is stood beside it, but not
        /// two and a half metres away. There she is stood in the middle of the floor.</summary>
        [Test]
        public void SheIsStoodBesideFurniture_NoFartherThanAStep([Values(0.4f, 2.5f)] float toTheEnd)
        {
            const float End = 3f, Across = 0.5f;
            var floor = new BoatInteriorLevel
            {
                Id = "floor",
                Outline = new[] { new Vector2(0f, 0f), new Vector2(20f, 0f), new Vector2(20f, 1f), new Vector2(0f, 1f) },
                Obstructions = new[] { new BoatInteriorObstruction { Id = "wall_to_wall", Treatment = "wall",
                    Footprint = new[] { new Vector2(-3f, -1f), new Vector2(End, -1f), new Vector2(End, 2f), new Vector2(-3f, 2f) } } },
            };
            var place = new Vector2(End - toTheEnd, Across);
            Vector2 got = BoatCabinWalkMath.ClampToSole(floor, place, place);
            Vector2 meant = toTheEnd <= BoatCabinWalkMath.FarthestAsideMetres ? new Vector2(End, Across) : BoatCabinWalkMath.CentroidOf(floor.Outline);
            Assert.Less(Vector2.Distance(got, meant), 0.01f, $"she is stood at {got}");
        }

        /// <summary>A long frame may not carry her through furniture: wherever a slow frame's step ends, short frames
        /// walking the same key as long end within a stride of it.</summary>
        [Test]
        public void ALongFrame_WalksHerWhereShortFramesDo([ValueSource(nameof(RedrawnHouses))] string name)
        {
            BoatInteriorLevel house = House(Load(name));
            const int shortFrames = 10;
            foreach (Vector2 from in Places(house))
                for (int k = 0; k < 8; k++)
                {
                    float turn = (k + 0.3f) * Mathf.PI / 4f;
                    var key = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn));
                    float tick = Frames[Frames.Length - 1];
                    Vector2 slow = BoatCabinWalkMath.StepHeld(house, from, key, Pace, tick), quick = from, hers = from;
                    for (int i = 0; i < shortFrames; i++)
                    {
                        quick = BoatCabinWalkMath.StepHeld(house, quick, key, Pace, tick / shortFrames);
                        hers = DeckWalkController.StepOnInteriorLevel(hers, key, Pace, tick / shortFrames, 0f, 90f, house);
                    }
                    if (Vector2.Distance(slow, quick) > 2f * BoatCabinWalkMath.LongestStrideMetres)
                        Assert.Fail($"{name}: from {from} along {key} the long frame ends at {slow}, short ones at {quick}");
                    Vector2 slowHers = DeckWalkController.StepOnInteriorLevel(from, key, Pace, tick, 0f, 90f, house);
                    if (Vector2.Distance(slowHers, hers) > 2f * BoatCabinWalkMath.LongestStrideMetres)
                        Assert.Fail($"{name}, her own boat: from {from} along {key} the long frame ends at {slowHers}, short ones at {hers}");
                }
        }
    }
}
#endif