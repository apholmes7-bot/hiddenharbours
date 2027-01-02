using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests
{
    /// <summary>
    /// <b>WHERE THE TAVERN'S CLIPS SET THEIR PIECES DOWN.</b> A seated drinker's mug rests ON her table between sips
    /// (the kit made the clip for a table 0.56 m ahead of the seat; the booth's top starts further off), the keeper's
    /// cloth and jug on the counter draw over the counter and under a customer standing at it, and every tavern piece
    /// takes the light of the hand that holds it. Read against the barroom's own numbers, the furniture kit's geometry
    /// and the baked skins, so moving a table, a seat or the counter without the data fails here.
    /// </summary>
    public class TavernSetDownTests
    {
        const string RoutinesFolder = "Assets/_Project/Data/Routines";
        const string SkinFolder = "Assets/_Project/Data/Characters/SkinNext";
        const string ActivityFolder = "Assets/_Project/Data/NPCs/Activities";
        const string FurnitureFile = "docs/art/rigs/tavern-flat-and-bar-kit/tavernFurniture.js";

        /// <summary>How far a piece's lowest point may sit off its table's top (a facet's rounding, not a float).</summary>
        const float TopToleranceMetres = 0.01f;

        static string Read(string repoPath) =>
            File.ReadAllText(Path.Combine(Path.GetDirectoryName(Application.dataPath), repoPath));

        /// <summary>The furniture kit's box tagged <paramref name="tag"/>: (e0, e1, n0, n1, z0, z1), plan metres
        /// from the piece's floor centre at its show-face-south facing.</summary>
        static float[] KitBox(string tag)
        {
            Match m = Regex.Match(Read(FurnitureFile),
                @"box\(C,\s*(-?[0-9.]+),\s*(-?[0-9.]+),\s*(-?[0-9.]+),\s*(-?[0-9.]+),\s*(-?[0-9.]+),\s*(-?[0-9.]+),\s*'\w+',\s*\{\s*tag:\s*'" +
                Regex.Escape(tag) + "'");
            Assert.IsTrue(m.Success, $"the furniture kit has no box '{tag}'");
            return Enumerable.Range(1, 6).Select(i => float.Parse(m.Groups[i].Value, CultureInfo.InvariantCulture)).ToArray();
        }

        /// <summary>A table top a seat sets its drink down on: its plan rectangle (e, n, metres) and its height.</summary>
        readonly struct TableTop
        {
            public readonly Rect Plan;
            public readonly float Z;
            /// <summary>For a round top: its centre and radius (plan metres); a zero radius is the rectangle.</summary>
            public readonly Vector2 Centre;
            public readonly float Radius;
            public TableTop(Rect plan, float z, Vector2 centre = default, float radius = 0f)
            {
                Plan = plan; Z = z; Centre = centre; Radius = radius;
            }
            public bool Contains(Vector2 p) => Radius > 0f ? Vector2.Distance(p, Centre) <= Radius : Plan.Contains(p);
        }

        /// <summary>The tavern drop's round table's top: its height and its diameter
        /// (docs/art/st-peters-tavern/out/InteriorProps_tavern.json, the roundTable entry).</summary>
        const float RoundTableHeight = 0.73f;

        /// <summary>The table a seat sets its drink down on: the round table whose stool the seat is (the tavern's
        /// own), or the table of the kit piece whose benches the seat is, measured off the kit.</summary>
        static bool TryTableOf(string stationId, out TableTop table)
        {
            table = default;
            StPetersTavern.Seat seat = StPetersTavern.Seats.Single(s => s.Id == stationId);
            float k0 = SpriteLightMath.GroundDepthScale;
            foreach (StPetersTavern.Piece round in StPetersTavern.Furniture.Where(p => p.Sheet.Stem == StPetersTavern.RoundTable.Stem && p.Level == 0))
            {
                // The seat is her feet; her stool is behind them (StPetersTavern.SeatBehindFeetMetres).
                Vector2 stool = StPetersTavern.StoolOf(seat) ?? seat.Offset;
                if (Mathf.Abs(Vector2.Distance(round.Offset, stool) - StPetersTavern.TableStoolAcross) > 0.01f) continue;
                var centre = new Vector2(round.Offset.x, round.Offset.y / k0);   // plan metres
                float r = StPetersTavern.RoundTable.FootW * 0.5f;
                table = new TableTop(Rect.MinMaxRect(centre.x - r, centre.y - r, centre.x + r, centre.y + r), RoundTableHeight, centre, r);
                return true;
            }
            foreach (StPetersTavernKit.KitPiece piece in StPetersTavernKit.Furniture)
            {
                if (!piece.Seats.Contains(stationId)) continue;
                Assert.AreEqual("booth", piece.Key, $"{stationId}: only a booth's benches are measured here");
                Assert.AreEqual(StPetersTavernKit.FacingCamera, piece.RigDir, "the booth stands as the kit draws it");
                float[] b = KitBox("booth.table");
                float k = SpriteLightMath.GroundDepthScale;
                var centre = new Vector2(piece.Offset.x, piece.Offset.y / k);   // plan metres
                table = new TableTop(Rect.MinMaxRect(centre.x + b[0], centre.y + b[2], centre.x + b[1], centre.y + b[3]), b[5]);
                return true;
            }
            return false;
        }

        /// <summary>Every (tavern seat, seated activity) a routine names, weekday variants included.</summary>
        static List<(string Station, NpcSeatedActivityDef Activity)> TavernSeatings()
        {
            var seats = new HashSet<string>(StPetersTavern.Seats.Select(s => s.Id));
            var found = new List<(string, NpcSeatedActivityDef)>();
            foreach (string guid in AssetDatabase.FindAssets("t:RoutineDef", new[] { RoutinesFolder }))
            {
                var routine = AssetDatabase.LoadAssetAtPath<RoutineDef>(AssetDatabase.GUIDToAssetPath(guid));
                IEnumerable<RoutineEntry> entries = routine.Entries ?? new RoutineEntry[0];
                foreach (RoutineWeeklyDay day in routine.WeeklyDays ?? new RoutineWeeklyDay[0])
                    entries = entries.Concat(day.Entries ?? new RoutineEntry[0]);
                foreach (RoutineEntry e in entries)
                    if (e.Doing is NpcSeatedActivityDef seated && seats.Contains(e.StationId)
                        && !found.Any(f => f.Item1 == e.StationId && f.Item2 == seated))
                        found.Add((e.StationId, seated));
            }
            return found;
        }

        // The bodies a player can wear carry only the cafe's bowls: none of them is ever seated with a mug.
        static IEnumerable<CharacterSkinDef> SkinsWithClipProps() =>
            AssetDatabase.FindAssets("t:CharacterSkinDef", new[] { SkinFolder })
                .Select(g => AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(s => s != null && s.ClipProps != null && s.ClipProps.Length > 0)
                .Except(CharacterBuilderDef.LoadShipped().Builds.Select(b => b.Visual.Skin));

        /// <summary>The piece's grip point and attitude onto the plan: the figure's frame (x right, y ahead, z up)
        /// turned to her heading (0 = north, clockwise) about her ground point.</summary>
        static Vector3 ToPlan(Vector3 rig, Vector2 groundPlan, float headingDegrees)
        {
            float h = headingDegrees * Mathf.Deg2Rad;
            var ahead = new Vector2(Mathf.Sin(h), Mathf.Cos(h));
            var right = new Vector2(Mathf.Cos(h), -Mathf.Sin(h));
            Vector2 p = groundPlan + right * rig.x + ahead * rig.y;
            return new Vector3(p.x, p.y, rig.z);
        }

        [Test]
        public void CounterDrinkStaysThroughTheLeanAndReturnsAfterEverySip()
        {
            var bar = AssetDatabase.LoadAssetAtPath<NpcStandingActivityDef>(ActivityFolder + "/BarCustomerActivity.asset");
            var surface = bar.Surface;
            int held = 0;
            foreach (var skin in SkinsWithClipProps().Where(s => s.DrawsAsMesh(surface.SipState)))
            {
                Assert.IsTrue(surface.TryDrinkAt(skin, "leanOnBar", 0, out var drink, out var rest, out _));
                Assert.AreEqual("mug_stoneware", drink.Variant);
                Assert.AreEqual(ClipPropHand.Resting, rest.Hand);
                Assert.IsTrue(skin.TryGetClip(surface.SipState, out var sip));
                for (int f = 0; f < sip.FrameCount; f++)
                {
                    Assert.IsTrue(surface.TryDrinkAt(skin, surface.SipState, f, out var mug, out var key, out var reach));
                    Assert.AreSame(drink, mug);
                    if (reach) held++;
                    else Assert.AreEqual(rest.Position, key.Position);
                }
            }
            Assert.Positive(held);
        }

        [Test]
        public void OneVesselFollowsTheRightHandAndReturnsToItsOwnSpot()
        {
            var seat = AssetDatabase.LoadAssetAtPath<NpcSeatedActivityDef>(ActivityFolder + "/RoundTableSeatActivity.asset");
            var surface = seat.Surface;
            int lifted = 0;
            foreach (var skin in SkinsWithClipProps().Where(s => s.DrawsAsMesh(surface.SipState)))
            {
                Assert.IsTrue(surface.TryDrink(skin, out var mug, out var rest));
                var world = new Matrix4x4[skin.BoneCount];
                var arm = new RowingPoseSolver(skin.Bones);
                int tool = skin.IndexOfBone(HeldPropSockets.RightHandTool);
                foreach (string state in new[] { surface.SipState, surface.DrinkRestState, "toast", "sitTapFoot", "sitTalk" })
                {
                    if (!skin.TryGetClip(state, out var clip)) continue;
                    for (int f = 0; f < clip.FrameCount; f++)
                    {
                        Assert.IsTrue(surface.TryDrinkAt(skin, state, f, out var drink, out var key, out bool reach));
                        Assert.AreSame(mug, drink);
                        if (f == 0 || f == clip.FrameCount - 1 || !reach) Assert.AreEqual(rest.Position, key.Position);
                        if (!reach) continue;
                        CharacterSkinPose.ComposeWorld(clip, f, skin.Bones, world);
                        arm.ReachRightTool(world, key.Position);
                        float gap = Vector3.Distance(world[tool].MultiplyPoint3x4(Vector3.zero), key.Position);
                        Assert.Less(gap, 1f / skin.PxPerMetre, $"{skin.name} {state} f{f}");
                        if (key.Hand == ClipPropHand.Right && state == surface.SipState) lifted++;
                    }
                }
            }
            Assert.Positive(lifted);
        }

        [Test]
        public void DrinkScheduleRepeatsAfterSeeking_AndStaggersNeighbours()
        {
            var rotation = AssetDatabase.LoadAssetAtPath<NpcSeatedActivityDef>(ActivityFolder + "/RoundTableSeatActivity.asset").Rotation;
            var lengths = new TavernClipSchedule.SkinClipLengths(SkinsWithClipProps().First(s => s.DrawsAsMesh(rotation.SipState)));
            string State(int time, uint id) =>
                rotation.TryAt(time, id, lengths, out var state, out _, out _) ? state : "";
            var times = Enumerable.Range(0, (int)(2 * rotation.TurnSeconds * rotation.SipEveryTurns)).ToArray();
            var first = times.Where(t => State(t, FigureKeyHash.Of("npc.marguerite_leblanc")) == rotation.SipState).ToArray();
            Assert.IsNotEmpty(first);
            CollectionAssert.AreEqual(first, times.Reverse().Where(t => State(t, FigureKeyHash.Of("npc.marguerite_leblanc")) == rotation.SipState).Reverse());
            CollectionAssert.AreNotEqual(first, times.Where(t => State(t, FigureKeyHash.Of("npc.monique_landry")) == rotation.SipState));
        }

        [Test]
        public void OnlyOccupiedPlacesHaveADrink_EvenOnQuietTurns()
        {
            var seats = TavernSeatings();
            Assert.IsNotEmpty(seats);
            foreach (var skin in SkinsWithClipProps())
            foreach (var (_, activity) in seats)
            {
                if (!activity.DrawsOn(skin)) continue;
                var occupied = activity.Surface;
                Assert.IsTrue(occupied.TryDrink(skin, out var drink, out var key), skin.name);
                Assert.AreEqual(ClipPropHand.Resting, key.Hand);
                Assert.AreEqual("mug_pewter", drink.Variant);
                Assert.AreEqual(activity.SetDownAt, (Vector2)key.Position);
                Assert.IsFalse(default(ClipPropSurface).TryDrink(skin, out _, out _));
                occupied.SetDown = ClipPropSetDown.NoSurfaceInReach;
                Assert.IsFalse(occupied.TryDrink(skin, out _, out _));
            }
        }

        [Test]
        public void EveryTavernSeatWithADrink_SetsItDownOnItsTable()
        {
            List<(string Station, NpcSeatedActivityDef Activity)> seatings = TavernSeatings();
            Assert.IsNotEmpty(seatings, "no routine seats anybody in the tavern");
            CharacterSkinDef[] skins = SkinsWithClipProps().ToArray();
            Assert.IsNotEmpty(skins, "no skin carries clip prop tracks");
            float k = SpriteLightMath.GroundDepthScale;
            int checkedPieces = 0;

            foreach ((string station, NpcSeatedActivityDef activity) in seatings)
            {
                StPetersTavern.Seat seat = StPetersTavern.Seats.Single(s => s.Id == station);
                var seatPlan = new Vector2(seat.Offset.x, seat.Offset.y / k);
                ClipPropSurface surface = activity.Surface;
                string[] clips = activity.Rotation.Clips.Where(c => c.Weight > 0f && !string.IsNullOrEmpty(c.StateKey))
                                                   .Select(c => c.StateKey).ToArray();
                foreach (CharacterSkinDef skin in skins)
                foreach (string clip in clips)
                {
                    if (!skin.TryGetClipProps(clip, out ClipPropTrack track)) continue;
                    bool setsDown = track.Keys.Any(key => !key.IsEmpty && key.Hand == ClipPropHand.Resting);
                    if (!setsDown) continue;
                    if (surface.SetDown == ClipPropSetDown.NoSurfaceInReach) continue;   // not drawn set down
                    Assert.IsTrue(TryTableOf(station, out TableTop table),
                        $"{station} ({activity.name}): '{clip}' sets a piece down, but the seat has no measured table");

                    // The clip's own set-down point per piece, as the drawing reads it.
                    float liftMetres = activity.SeatLiftPx / (skin.PxPerMetre * Mathf.Cos(skin.ElevationDeg * Mathf.Deg2Rad));
                    for (int f = 0; f < track.FrameCount; f++)
                    for (int s = 0; s < ClipPropTrack.SlotsPerFrame; s++)
                    {
                        if (!track.TryGetKey(f, s, out ClipPropKey key) || key.Hand != ClipPropHand.Resting) continue;
                        Vector3 rest = FigureClipPropMeshes.Place(key, true, FirstRest(track, key.Piece), 1f, surface);
                        HeldPropMeshDef piece = track.Pieces[key.Piece];
                        Vector3[] verts = piece.Mesh.vertices;
                        Assert.IsNotEmpty(verts, piece.Id);
                        float low = float.MaxValue;
                        foreach (Vector3 v in verts)
                        {
                            Vector3 rig = rest + key.Rotation * v;
                            rig.z += liftMetres;
                            Vector3 plan = ToPlan(rig, seatPlan, seat.Heading);
                            Assert.IsTrue(table.Contains(new Vector2(plan.x, plan.y)),
                                $"{station} {skin.name} '{clip}' f{f}: {piece.Id} reaches ({plan.x:F3}, {plan.y:F3}), off the " +
                                $"table top {table.Plan} (plan metres)");
                            low = Mathf.Min(low, plan.z);
                        }
                        Assert.AreEqual(table.Z, low, TopToleranceMetres,
                            $"{station} {skin.name} '{clip}' f{f}: {piece.Id}'s foot is at {low:F3} m, the table top at {table.Z:F3} m");
                        checkedPieces++;
                    }
                }
            }
            Assert.Greater(checkedPieces, 0, "no seated clip sets a piece down: nothing was measured");
        }

        static Vector3 FirstRest(in ClipPropTrack track, int piece)
        {
            for (int f = 0; f < track.FrameCount; f++)
                for (int s = 0; s < ClipPropTrack.SlotsPerFrame; s++)
                    if (track.TryGetKey(f, s, out ClipPropKey k) && k.Piece == piece && k.Hand == ClipPropHand.Resting)
                        return k.Position;
            return default;
        }

        [Test]
        public void APieceInTheHand_TravelsFromTheTableToTheLipsWithNoJump()
        {
            var surface = new ClipPropSurface
            {
                SetDown = ClipPropSetDown.AtSetDownPoint, SetDownAt = new Vector2(0.13f, 0.34f), RiseMetres = -0.04f,
            };
            var clipRest = new Vector3(0.12f, 0.16f, 0.82f);
            var lips = new Vector3(0.05f, 0.10f, 1.30f);
            float reach = Vector3.Distance(lips, clipRest);
            ClipPropKey Key(ClipPropHand hand, Vector3 p) => new ClipPropKey { Piece = 0, Hand = hand, Position = p, Rotation = Quaternion.identity };

            Vector3 set = FigureClipPropMeshes.Place(Key(ClipPropHand.Resting, clipRest), true, clipRest, reach, surface);
            Assert.That(Vector3.Distance(new Vector3(0.13f, 0.34f, 0.78f), set), Is.LessThan(1e-5f),
                        $"set down: on the seat's own table, not {set}");
            Vector3 grip = FigureClipPropMeshes.Place(Key(ClipPropHand.Right, clipRest), true, clipRest, reach, surface);
            Assert.That(Vector3.Distance(grip, set), Is.LessThan(1e-5f), "taken up where it was set down: no jump");
            Vector3 drink = FigureClipPropMeshes.Place(Key(ClipPropHand.Right, lips), true, clipRest, reach, surface);
            Assert.That(Vector3.Distance(drink, lips), Is.LessThan(1e-5f), "at the lips where the clip drinks");
            Vector3 half = FigureClipPropMeshes.Place(Key(ClipPropHand.Right, Vector3.Lerp(clipRest, lips, 0.5f)), true,
                                                      clipRest, reach, surface);
            Assert.That(Vector3.Distance(half, Vector3.Lerp(clipRest, lips, 0.5f) + (set - clipRest) * 0.5f), Is.LessThan(1e-5f),
                        "half way up, half the shift");

            var own = new ClipPropSurface { SetDown = ClipPropSetDown.ClipsOwn };
            Assert.That(Vector3.Distance(clipRest, FigureClipPropMeshes.Place(Key(ClipPropHand.Resting, clipRest), true, clipRest, reach, own)),
                        Is.LessThan(1e-6f), "the clip's own surface: the clip's own point");
        }

        /// <summary>The keeper sorts at his station behind the counter, so the counter is drawn over him; a piece he has
        /// set down on its top must be drawn over the counter and still under a customer standing in front of it.</summary>
        [Test]
        public void TheKeepersSetDownPieces_SortOverTheCounterAndUnderACustomer()
        {
            var keeper = AssetDatabase.LoadAssetAtPath<NpcBarKeeperActivityDef>(ActivityFolder + "/BarKeeperActivity.asset");
            Assert.IsNotNull(keeper);
            Assert.AreEqual(keeper.SetDownSortRungs, keeper.Surface.SortRungs);
            static int OrderAt(float offsetY) => YSortSprite.OrderFor(StPetersTavern.Site.y + offsetY, SortingBands.DecorBase,
                SortingBands.OrdersPerMetre, SortingBands.DecorFloor, SortingBands.DecorCeiling);
            StPetersTavern.Seat post = StPetersTavern.Posts.Single(p => p.Id == StPetersRoutines.StationTavernKeeper);
            int his = OrderAt(post.Offset.y);
            int counter = OrderAt(StPetersTavern.BarCounterY);
            int setDown = his + keeper.SetDownSortRungs;
            Assert.Greater(counter, his, "the counter is drawn over the keeper behind it");
            Assert.Greater(setDown, counter, "a piece set down on the counter is drawn over it");
            foreach (string id in new[] { StPetersRoutines.StationTavernBarA, StPetersRoutines.StationTavernBarB, StPetersRoutines.StationTavernBarC })
                Assert.Less(setDown, OrderAt(StPetersTavern.Seats.Single(s => s.Id == id).Offset.y),
                            $"{id}: a customer standing at the counter is drawn over what lies on it");
        }

        /// <summary>A tavern piece on a v9-rule figure is shaded by her own key and form term: for any face, its tone
        /// index is her painter's, <c>s·gain + bias</c> with <c>s = n·key + form·(n·toward − formMid)</c>.</summary>
        [Test]
        public void ATavernPiece_TakesTheLightOfTheHandHoldingIt()
        {
            CharacterSkinDef skin = SkinsWithClipProps().First();
            Assert.AreEqual(ToneRule.V9, skin.ToneRule);
            HeldPropMeshDef piece = skin.ClipProps.First(t => t.Pieces != null && t.Pieces.Length > 0).Pieces[0];
            IsoFacetHeldPropMesh.Options options = FigureClipPropMeshes.LightOf(skin);
            Assert.IsTrue(options.FigureLight);
            IsoFacetHeldPropRenderer.ShadeOf(piece, options, out Vector3 light, out float gain, out float bias);
            Assert.AreEqual(piece.Gain, gain, "the piece's own gain: its materials' step");
            Vector3 key = skin.KeyScreen;
            foreach (Vector3 n in new[] { Vector3.forward, Vector3.up, Vector3.right, Vector3.left,
                                          new Vector3(0.7f, -0.3f, 0.65f).normalized, new Vector3(-0.5f, 0.6f, 0.62f).normalized })
            {
                float s = Vector3.Dot(n, key) + skin.Form * (n.z - skin.FormMid);
                Assert.AreEqual(s * piece.Gain + piece.Bias, Vector3.Dot(n, light) * gain + bias, 1e-5f, $"face {n}");
            }
        }
    }
}
