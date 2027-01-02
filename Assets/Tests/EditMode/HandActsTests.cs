using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>A thing changes place by hand only when the hand is there: the clock of one reach, and the press
    /// that starts it, with a figure that is nobody in particular.</summary>
    public class HandActsTests
    {
        [Test]
        public void EmptyingALoad_HasItsOwnRow_AndHisArmsStayOverItWhileItRunsOut()
        {
            Assert.IsTrue(HandActDef.Shipped.TryRow(HandPlace.Ground, true, out HandActDef.Row both));
            Assert.AreEqual(0f, both.HoldSeconds, "any other load: as it was");
            Assert.IsTrue(HandActDef.Shipped.TryRow(HandPlace.Pour, true, out HandActDef.Row row));
            SupplyBagDef ice = SupplyBagDef.Of("supply.ice");
            Assert.IsNotNull(ice);
            Assert.AreEqual(ice.TipSeconds, row.HoldSeconds, 1e-4f, "they wait as long as the bag takes");
            Assert.AreEqual(8, ice.Ways);
            Assert.AreNotSame(ice.PictureAt(-1f, 2), ice.PictureAt(0f, 2));
            Assert.IsNull(ice.FallingAt(0f, 2));
            Assert.IsNotNull(ice.FallingAt(0.25f, 2));
            Assert.IsNull(ice.FallingAt(0.45f, 2));

            var run = new HandActRun();
            run.Begin(new HandReach(HandMove.Put, HandPlace.Pour, Vector2.zero, bothArms: true), in row, CarryHandSide.Both, 1f, (in InteractActor _) => { });
            run.Step(0f, true, false);
            int met = -1, was = 0, last = 0;
            float tips = 0f;
            while (run.Active)
            {
                if (run.Step(0.01f, true, false) != null) met = run.Frame(16);
                if (!run.Active) break;
                last = run.Frame(16);
                if (met < 0 || tips < ice.TipSeconds - 0.02f) Assert.GreaterOrEqual(last, was, "down to the box");
                else Assert.LessOrEqual(last, was, "and back up the way he went, never on down to the ground");
                was = last;
                if (met >= 0 && was == met) tips += 0.01f;
            }
            Assert.GreaterOrEqual(met, 0);
            Assert.GreaterOrEqual(tips, ice.TipSeconds - 0.02f, "as he was when it began to tip");
            Assert.AreEqual(0, last, "and he stands again");
        }

        /// <summary>A body with no input, no camera and no player in it.</summary>
        private sealed class Somebody : IHandFigure
        {
            public readonly HandActRun Run = new HandActRun();
            public int Kept;
            public bool Close = true, Leaving;
            public InteractActor Actor;
            public bool IsReaching => Run.Active;
            public ICarrier Hands { get; set; }

            public bool TryReach(in HandReach reach, HandDeed deed)
            {
                bool both = reach.Thing != null && HandSlots.NeedsBothHands(reach.Thing);
                if (Run.Active || !HandActDef.Shipped.TryRow(reach.Place, both, out HandActDef.Row row)) return false;
                Run.Begin(reach, row, both ? CarryHandSide.Both : CarryHandSide.Right, HandActDef.Shipped.ComeLimitSeconds, deed);
                Pass(0f);
                return true;
            }

            public void RememberPress(float arc) => Kept++;

            public void Pass(float seconds)
            {
                HandDeed deed = Run.Step(seconds, Close, Leaving);
                deed?.Invoke(Actor);
            }

            public void Finish() { for (int i = 0; i < 200 && Run.Active; i++) Pass(1f / 60f); }
        }

        private readonly List<Object> _made = new List<Object>();
        private CarryHands _hands;
        private Somebody _him;

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            InteractVerb.Reset();
            InteractionGate.Reset();
            Interactables.Clear();
            StandableSurfaces.Clear();
            HandActs.Reset();
            var player = new GameObject("Player");
            _made.Add(player);
            _hands = player.AddComponent<CarryHands>();
            GameServices.Hands = _hands;
            GameServices.CatchHands = _hands;
            _him = new Somebody { Actor = Actor };
            _him.Hands = _hands;
            HandActs.Register(InteractActor.LocalPlayerKey, _him);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (CarriableCatch c in Object.FindObjectsByType<CarriableCatch>(FindObjectsInactive.Include)) Object.DestroyImmediate(c.gameObject);
            foreach (Object o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
            HandActs.Reset();
            InteractVerb.Reset();
            InteractionGate.Reset();
            Interactables.Clear();
            GameServices.Reset();
        }

        private InteractActor Actor => new InteractActor(_hands != null ? _hands.transform.position : Vector3.zero, Vector2.up, InteractContext.OnFoot);

        private static CatchItem Cod(float kg = 1f)
            => new CatchItem("fish.atlantic_cod", "Atlantic cod", FishCategory.InshoreGroundfish, kg, 1, 0.3f, 1f, default);

        private T Stand<T>(string name) where T : Component
        {
            var go = new GameObject(name, typeof(SpriteRenderer));
            _made.Add(go);
            return go.AddComponent<T>();
        }

        private CarriableTool Tool(string defId, string id)
        {
            var def = ScriptableObject.CreateInstance<ToolDef>();
            _made.Add(def);
            def.Id = defId;
            def.DisplayName = "thing";
            var tool = Stand<CarriableTool>(id);
            tool.Configure(def, tool.GetComponent<SpriteRenderer>(), id);
            Interactables.Register(tool);
            return tool;
        }

        private CarriableBucket Bucket(int hands = 1, string id = "container.test.hand")
        {
            var bucket = Stand<CarriableBucket>(id);
            bucket.Configure(4, bucket.GetComponent<SpriteRenderer>(), id, null, hands);
            Interactables.Register(bucket);
            return bucket;
        }

        private bool Press(IInteractable on, int action = -1) => InteractVerb.Perform(on, action, Actor);

        // ---- the table -------------------------------------------------------------------------------

        [Test]
        public void TheHandsAreThoseOfWhoeverActs()
        {
            var other = new InteractActor(Vector2.zero, Vector2.up, InteractContext.OnFoot, "player.other");
            Assert.AreSame(_hands, HandActs.HandsOf(Actor));
            Assert.IsNull(HandActs.HandsOf(other), "nobody else's hands stand in for his");
        }

        [Test]
        public void Every_place_a_hand_can_go_has_its_movement_and_its_moment()
        {
            HandActDef def = HandActDef.Shipped;
            Assert.IsNotNull(def, "Resources/HandActs");
            foreach (HandPlace place in Enum.GetValues(typeof(HandPlace)))
            {
                bool load = place == HandPlace.Pour;   // what is emptied there is in both arms
                Assert.IsTrue(def.TryRow(place, load, out HandActDef.Row row), place.ToString());
                Assert.AreEqual(place == HandPlace.Pour, row.Place == HandPlace.Pour, place.ToString());
                Assert.IsNotEmpty(row.ClipRight, place.ToString());
                Assert.IsNotEmpty(row.ClipLeft, place.ToString());
                Assert.Greater(row.ContactSeconds, 0f, place + ": the hand is not there at the press");
                Assert.Less(row.ContactSeconds, row.FreeSeconds, place.ToString());
                Assert.LessOrEqual(row.FreeSeconds, row.LengthSeconds, place.ToString());
                if (!load) Assert.LessOrEqual(row.LengthSeconds, 0.6f, place + ": a small thing takes about half a second");
            }
            Assert.IsTrue(def.TryRow(HandPlace.Ground, true, out HandActDef.Row both));
            Assert.Greater(both.ContactSeconds, 0f, "he comes to a load before he lifts it");
            Assert.IsTrue(def.TryRow(HandPlace.Waist, true, out HandActDef.Row high));
            Assert.AreEqual(HandPlace.Waist, high.Place, "a load at his waist is not lifted off the ground");
            Assert.IsNotEmpty(high.ClipRight, "his arm is seen going to it");
            Assert.IsTrue(def.TryRow(HandPlace.Handle, true, out HandActDef.Row other));
            Assert.AreEqual(HandPlace.Ground, other.Place, "with no row for that place, as from the ground");
        }

        // ---- before the hand is there, nothing; then the whole of it ------------------------------------

        [Test]
        public void Every_body_a_player_can_wear_has_every_movement()
        {
            CharacterBuilderDef builder = CharacterBuilderDef.LoadShipped();
            Assert.IsNotEmpty(builder.Builds);
            foreach (CharacterBuildDef build in builder.Builds)
            foreach (HandActDef.Row row in HandActDef.Shipped.Rows)
                foreach (string clip in new[] { row.ClipRight, row.ClipLeft }.Where(c => !string.IsNullOrEmpty(c)))
                {
                    CharacterSkinDef skin = build.Visual.Skin;
                    Assert.IsTrue(skin.TryGetClip(clip, out CharacterSkinDef.SkinClip c), $"{build.Id}: {skin.Id} has no {clip}");
                    Assert.IsTrue(skin.DrawsAsMesh(clip) && c.KeysWellFormed(skin.BoneCount), $"{skin.Id} does not draw {clip}");
                    int meets = Mathf.FloorToInt(row.ContactSeconds / row.LengthSeconds * c.FrameCount + 0.05f);
                    if (row.Place == HandPlace.Pour)
                    {
                        // Over the rim of a box at his feet: not at his chest, and not down on the floor beside it.
                        CharacterCarryPoseDef.Row load = Resources.Load<CharacterCarryPoseDef>(CharacterCarryPoseDef.ResourcesPath).TwoHandItem;
                        float foot = (PalmAt(skin, clip, load.SocketLeft, meets).z + PalmAt(skin, clip, load.SocketRight, meets).z) * 0.5f - load.GripAbovePivotMeters;
                        Assert.That(foot, Is.InRange(0.2f, 0.55f), $"{skin.Id}: how high the bag is as it tips");
                        continue;
                    }
                    if (!string.IsNullOrEmpty(row.Way))
                    {
                        Assert.Contains(meets, ThingChangesAt(clip), clip + ": the hand is there on a frame the art says a thing changes hands");
                        continue;
                    }
                    Assert.AreEqual((c.FrameCount - 1) / 2, meets,
                        clip + ": the hand is there on the frame the thing changes hands");
                }
        }

        /// <summary>The frames on which a thing in one of the cafe's movements changes place, as its art says.</summary>
        private static List<int> ThingChangesAt(string clip)
        {
            string art = System.IO.File.ReadAllText("docs/art/rigs/cafe-serving-1/clips.json");
            int from = art.IndexOf("\"" + clip + "\": {", StringComparison.Ordinal);
            Assert.That(from, Is.GreaterThanOrEqualTo(0), clip + " is not in the art");
            int things = art.IndexOf("\"things\"", from, StringComparison.Ordinal), to = art.IndexOf("\n }", things, StringComparison.Ordinal);
            return System.Text.RegularExpressions.Regex.Matches(art.Substring(things, to - things), @"\[(\d+), ")
                .Cast<System.Text.RegularExpressions.Match>().Select(m => int.Parse(m.Groups[1].Value)).Where(f => f > 0).ToList();
        }

        /// <summary>Whoever he is: standing where his own two hands say, they are on the bowl.</summary>
        [Test]
        public void Every_body_s_hands_come_to_the_same_bowl()
        {
            CharacterBuilderDef builder = CharacterBuilderDef.LoadShipped();
            CharacterSkinDef first = builder.Build(builder.PlayerDefaultBuildId).Visual.Skin;
            var far = new List<string>();
            foreach (HandActDef.Row row in HandActDef.Shipped.Rows)
            {
                if (string.IsNullOrEmpty(row.Way) || row.ClipShowsIt) continue;   // there the clip itself holds the bowl
                foreach (CharacterBuildDef build in builder.Builds)
                {
                    Assert.IsTrue(CarryHands.TryPalmAtContact(build.Visual.Skin, row, CarryHandSide.Both, ref _world, out float metres, out float turn));
                    Assert.AreEqual(0f, turn);
                    float off = Vector3.Distance(Hands(build.Visual.Skin, row), new Vector3(0f, metres, Hands(first, row).z));
                    string line = $"{row.Way} {build.Id}: {Hands(build.Visual.Skin, row)}, off by {off:0.000}";
                    Debug.Log("[bowl] " + line);
                    if (off > PalmApartMeters) far.Add(line);
                }
            }
            Assert.IsEmpty(far, string.Join("\n", far));
        }

        private static Vector3 Hands(CharacterSkinDef skin, in HandActDef.Row row)
        {
            Assert.IsTrue(skin.TryGetClip(row.ClipRight, out CharacterSkinDef.SkinClip clip), skin.Id + " " + row.ClipRight);
            int at = HandActRun.FrameAt(row.ContactSeconds, row.LengthSeconds, clip.FrameCount);
            return (PalmAt(skin, row.ClipRight, HeldPropSockets.LeftHandTool, at) + PalmAt(skin, row.ClipRight, HeldPropSockets.RightHandTool, at)) * 0.5f;
        }

        // The farthest a hand goes between two pictures of its way round to his back (the longest is a little over 0.6 m).
        private const float FarthestBetweenPictures = 0.12f;

        /// <summary>Either hand goes round to his back and home again in even steps, on every body: no picture is missing.</summary>
        [Test]
        public void The_hand_goes_round_to_his_back_in_small_steps()
        {
            Assert.IsTrue(HandActDef.Shipped.TryRow(HandPlace.Back, false, out HandActDef.Row row));
            foreach (CharacterBuildDef build in CharacterBuilderDef.LoadShipped().Builds)
                foreach (string clip in new[] { row.ClipRight, row.ClipLeft })
                {
                    CharacterSkinDef skin = build.Visual.Skin;
                    Assert.IsTrue(skin.TryGetClip(clip, out CharacterSkinDef.SkinClip c));
                    string bone = clip == row.ClipLeft ? HeldPropSockets.LeftHandTool : HeldPropSockets.RightHandTool;
                    Vector3 was = PalmAt(skin, clip, bone, 0);
                    for (int f = 1; f < c.FrameCount; f++)
                    {
                        Vector3 now = PalmAt(skin, clip, bone, f);
                        Assert.LessOrEqual(Vector3.Distance(was, now), FarthestBetweenPictures, $"{skin.Id} {clip}, picture {f}");
                        was = now;
                    }
                    Assert.Less(Vector3.Distance(was, PalmAt(skin, clip, bone, 0)), 0.02f, $"{skin.Id} {clip} ends where it began");
                }
        }

        /// <summary>Whoever he is: standing where his own reach says, turned as it says, his palm is on the thing.</summary>
        [Test]
        public void Every_body_s_palm_comes_down_where_the_thing_is()
        {
            CharacterBuilderDef builder = CharacterBuilderDef.LoadShipped();
            CharacterSkinDef first = builder.Build(builder.PlayerDefaultBuildId).Visual.Skin;
            var far = new List<string>();
            foreach (HandActDef.Row row in HandActDef.Shipped.Rows)
                foreach (string clip in new[] { row.ClipRight, row.ClipLeft }.Where(c => !string.IsNullOrEmpty(c)))
                {
                    if (!row.ComesToIt) continue;   // he only turns to those
                    if (!string.IsNullOrEmpty(row.Way)) continue;   // his feet go to a marked place, see the test of the bowl
                    if (row.Place == HandPlace.Pour) continue;   // no palm on it: both arms hold what is emptied
                    bool left = clip == row.ClipLeft;
                    string bone = left ? HeldPropSockets.LeftHandTool : HeldPropSockets.RightHandTool;
                    float height = PalmAtContact(first, clip, bone).z;
                    foreach (CharacterBuildDef build in builder.Builds)
                    {
                        CharacterSkinDef skin = build.Visual.Skin;
                        Assert.IsTrue(CarryHands.TryPalmAtContact(skin, row, left ? CarryHandSide.Left : CarryHandSide.Right,
                                                                  ref _world, out float metres, out float turn), clip + " " + build.Id);
                        // The thing is due north of him, that far; he faces it less the turn of that hand.
                        float heading = (left ? turn : -turn) * Mathf.Deg2Rad;
                        Vector3 p = PalmAtContact(skin, clip, bone);
                        var palm = new Vector3(p.x * Mathf.Cos(heading) + p.y * Mathf.Sin(heading),
                                               p.y * Mathf.Cos(heading) - p.x * Mathf.Sin(heading), p.z);
                        float off = Vector3.Distance(palm, new Vector3(0f, metres, height));
                        string line = $"{clip} {build.Id}: {palm} for {metres:0.000} at {height:0.000}, turned {turn:0.0}, off by {off:0.000}";
                        Debug.Log("[palm] " + line);
                        if (off > PalmApartMeters) far.Add(line);
                    }
                }
            Assert.IsEmpty(far, string.Join("\n", far));
        }

        private const float PalmApartMeters = 0.04f;   // how much higher or lower a hand may hang
        private Matrix4x4[] _world;

        private static Vector3 PalmAtContact(CharacterSkinDef skin, string clipKey, string boneId) => PalmAt(skin, clipKey, boneId, 3);

        private static Vector3 PalmAt(CharacterSkinDef skin, string clipKey, string boneId, int frame)
        {
            Assert.IsTrue(skin.TryGetClip(clipKey, out CharacterSkinDef.SkinClip clip), skin.Id + " " + clipKey);
            var world = new Matrix4x4[skin.BoneCount];
            CharacterSkinPose.ComposeWorld(clip, frame, skin.Bones, world);
            return world[skin.IndexOfBone(boneId)].MultiplyPoint3x4(Vector3.zero);
        }

        [Test]
        public void A_tool_leaves_the_ground_when_the_hand_meets_it_not_at_the_press()
        {
            CarriableTool shovel = Tool(ToolDef.ShovelId, "tool.test.shovel");
            Assert.IsTrue(Press(shovel));
            Assert.IsTrue(_him.IsReaching);
            Assert.IsFalse(shovel.IsCarried, "only bending");
            _him.Pass(_him.Run.Row.ContactSeconds - 0.01f);
            Assert.IsFalse(shovel.IsCarried, "not quite there");
            _him.Pass(0.02f);
            Assert.IsTrue(shovel.IsCarried, "his hand is on it");
            _him.Finish();
            Assert.IsFalse(_him.IsReaching);
        }

        [Test]
        public void Walking_away_before_contact_leaves_it_and_after_contact_keeps_it()
        {
            CarriableTool shovel = Tool(ToolDef.ShovelId, "tool.test.shovel");
            Press(shovel);
            _him.Pass(0.1f);
            _him.Leaving = true;
            _him.Pass(0.02f);
            Assert.IsFalse(_him.IsReaching);
            Assert.IsFalse(shovel.IsCarried);

            _him.Leaving = false;
            Press(shovel);
            _him.Pass(_him.Run.Row.ContactSeconds + 0.01f);
            _him.Leaving = true;
            _him.Finish();
            Assert.IsTrue(shovel.IsCarried, "after contact it is his");
        }

        [Test]
        public void He_waits_to_bend_until_he_has_come_up_to_it_and_does_not_walk_on_the_spot()
        {
            CarriableTool shovel = Tool(ToolDef.ShovelId, "tool.test.shovel");
            _him.Close = false;
            Press(shovel);
            _him.Pass(0.5f);
            Assert.AreEqual(HandActRun.Stage.Coming, _him.Run.Now);
            Assert.IsFalse(shovel.IsCarried);
            _him.Pass(HandActDef.Shipped.ComeLimitSeconds);
            Assert.AreEqual(HandActRun.Stage.Reaching, _him.Run.Now, "something in the way: he reaches from there");
            _him.Finish();
            Assert.IsTrue(shovel.IsCarried);
        }

        [Test]
        public void A_second_press_is_kept_and_does_nothing_yet()
        {
            CarriableTool shovel = Tool(ToolDef.ShovelId, "tool.test.shovel");
            Press(shovel);
            Assert.IsTrue(InteractVerb.TryPress(Actor, 360f), "the press is his, not somebody else's");
            Assert.AreEqual(1, _him.Kept);
            Assert.IsFalse(shovel.IsCarried);
        }

        [Test]
        public void A_thing_gone_before_the_hand_is_there_is_not_taken()
        {
            CarriableTool shovel = Tool(ToolDef.ShovelId, "tool.test.shovel");
            Press(shovel);
            Object.DestroyImmediate(shovel.gameObject);
            Assert.DoesNotThrow(() => _him.Finish());
            Assert.IsFalse(_hands.IsCarrying);
        }

        // ---- every kind he can carry, both ways -----------------------------------------------------

        [Test]
        public void A_fish_goes_down_and_comes_up_at_the_hand()
        {
            Assert.IsTrue(_hands.TryPutInHand(Cod()));
            var cod = (CarriableCatch)_hands.Slots.FirstOf(HandLoad.Catch);
            Interactables.Register(cod);
            int down = Enumerable.Range(0, cod.ActionCount).First(i => cod.ActionLabel(i).StartsWith("Set"));
            Press(cod, down);
            Assert.IsTrue(_hands.TryPeekHand(out _), "still in his hand");
            _him.Finish();
            Assert.IsFalse(_hands.TryPeekHand(out _));
            Assert.IsTrue(cod.HasItem, "it lies there");

            Press(cod);
            Assert.IsFalse(_hands.TryPeekHand(out _), "still on the ground");
            _him.Finish();
            Assert.IsTrue(_hands.TryPeekHand(out _));
        }

        [Test]
        public void A_fish_goes_in_the_bucket_when_the_hand_is_over_it_and_is_never_in_two_places()
        {
            CarriableBucket bucket = Bucket();
            Assert.IsTrue(_hands.TryPutInHand(Cod()));
            Press(bucket);
            for (int i = 0; i < 100 && _him.IsReaching; i++)
            {
                int places = bucket.UsedUnits + (_hands.TryPeekHand(out _) ? 1 : 0);
                Assert.AreEqual(1, places, "one fish, one place, at every step");
                _him.Pass(1f / 60f);
            }
            Assert.AreEqual(1, bucket.UsedUnits);
        }

        [Test]
        public void A_bucket_and_a_load_for_both_hands_wait_for_the_hands()
        {
            foreach (int hands in new[] { 1, 2 })
            {
                CarriableBucket bucket = Bucket(hands, "container.test." + hands);
                Press(bucket);
                Assert.IsFalse(bucket.IsCarried, hands + " hands");
                _him.Finish();
                Assert.IsTrue(bucket.IsCarried, hands + " hands");
                Press(bucket);
                Assert.IsTrue(bucket.IsCarried, "still held as he bends");
                _him.Finish();
                Assert.IsFalse(bucket.IsCarried);
                Object.DestroyImmediate(bucket.gameObject);
            }
        }

        [Test]
        public void With_nobody_to_show_it_a_press_acts_at_once()
        {
            HandActs.Reset();
            CarriableTool shovel = Tool(ToolDef.ShovelId, "tool.test.shovel");
            Assert.IsTrue(Press(shovel));
            Assert.IsTrue(shovel.IsCarried);
        }

        [Test]
        public void TheToolIsTurnedByTheHand_UpToTheContactGoing_AndFromItComing()
        {
            Assert.IsTrue(HandActDef.Shipped.TryRow(HandPlace.Back, false, out HandActDef.Row row));
            Assert.Greater(row.TurnSeconds, 0f);
            foreach (HandMove move in new[] { HandMove.Put, HandMove.Take })
            {
                bool put = move == HandMove.Put;
                var run = new HandActRun();
                run.Begin(new HandReach(move, HandPlace.Back, Vector2.zero), in row, CarryHandSide.Right, 1f, (in InteractActor _) => { });
                Assert.IsNull(run.Step(0f, true, false));
                Assert.AreEqual(put ? 0f : 1f, run.OnBack01, 1e-4f, $"{move}: it starts where it is");
                float was = run.OnBack01, most = 0f;
                int frame = 0;
                bool met = false;
                while (run.Active)
                {
                    met |= run.Step(0.01f, true, false) != null;
                    if (!run.Active) break;
                    Assert.IsTrue(put ? run.OnBack01 >= was - 1e-4f : run.OnBack01 <= was + 1e-4f, $"{move}: one way only");
                    if (put && met || !put && !met) Assert.AreEqual(1f, run.OnBack01, 1e-4f, $"{move}: on his back it does not turn");
                    most = Mathf.Max(most, Mathf.Abs(run.OnBack01 - was));
                    Assert.GreaterOrEqual(run.Frame(7), frame, "the clip runs forward");
                    frame = run.Frame(7);
                    was = run.OnBack01;
                }
                Assert.IsTrue(met);
                Assert.AreEqual(6, frame, "to its last frame");
                Assert.Less(most, 0.05f, $"{move}: evenly");
                Assert.AreEqual(put ? 1f : 0f, was, 0.05f);
                Assert.AreEqual(row.LengthSeconds + row.TurnSeconds, run.Seconds, 0.02f);
            }
        }

        [Test]
        public void ATurnedTool_StartsAndEndsAsItIsHeld_AndGoesRoundBehindHim()
        {
            var tip = new Vector3(0.05f, 0.6f, 0f);
            Quaternion held = Quaternion.FromToRotation(tip, new Vector3(0f, 0.3f, -0.95f)) * Quaternion.AngleAxis(30f, tip);
            Quaternion slung = Quaternion.FromToRotation(tip, new Vector3(-0.5f, 0f, 0.87f)) * Quaternion.AngleAxis(200f, tip);
            Assert.Less(Quaternion.Angle(held, HiddenHarbours.Player.HeldRodMesh.Between(held, slung, tip, Vector3.down, 0f)), 0.2f);
            Assert.Less(Quaternion.Angle(slung, HiddenHarbours.Player.HeldRodMesh.Between(held, slung, tip, Vector3.down, 1f)), 0.2f);
            Vector3 was = held * tip;
            for (int i = 1; i <= 40; i++)
            {
                Vector3 now = HiddenHarbours.Player.HeldRodMesh.Between(held, slung, tip, Vector3.down, i / 40f) * tip;
                Assert.Less(Vector3.Angle(was, now), 6.5f, "at an even pace");
                if (i > 14 && i < 28) Assert.Less(now.y, 0f, "behind him, not through him");
                was = now;
            }
        }
    }
}
