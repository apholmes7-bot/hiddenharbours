#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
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

        /// <summary>One frame of her walk below, as ArrivalCabinWalk takes it: the doorway steers and carries her key.</summary>
        static Vector2 Frame(BoatInteriorLevel house, BoatInteriorDoor door, Vector2 at, Vector2 held, float seconds)
        {
            Vector2 outward = Vector2.down, sill = BoatCabinThreshold.PointOf(door);
            Vector2 steered = BoatCabinThreshold.Steer(door, sill, outward, false, at, held);
            bool carried = BoatCabinThreshold.IsInThePull(door, outward, false, at, held)
                           || BoatCabinThreshold.IsInThePull(door, outward, true, at, held)
                           || (BoatCabinThreshold.IsLeaningThrough(door, outward, held)
                               && BoatCabinThreshold.IsAgainstFurnitureJustInside(door, house, at));
            return carried ? BoatCabinWalkMath.StepRound(house, at, steered, Pace, seconds)
                           : BoatCabinWalkMath.StepHeld(house, at, steered, Pace, seconds);
        }

        [Test]
        public void EveryRedrawnHouseIsWalked() =>
            CollectionAssert.IsSupersetOf(RedrawnHouses().ToArray(),
                                          new[] { "CapeIslanderIso", "LobsterInshoreHardtopNorthumberlandIso" });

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
            foreach (Vector2 from in places)
            {
                Vector2 at = from;
                float left = 8f;
                while (left > 0f && !BoatCabinThreshold.IsInBand(def.Door, at))
                {
                    at = Frame(house, def.Door, at, (sill - at).normalized, seconds);
                    left -= seconds;
                }
                if (!BoatCabinThreshold.IsInBand(def.Door, at)) held.Add($"{from} -> {at}");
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