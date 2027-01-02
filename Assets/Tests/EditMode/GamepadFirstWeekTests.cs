using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;
using HiddenHarbours.Player;
using HiddenHarbours.UI;
using HiddenHarbours.World;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// The first week on a gamepad: every action has a button (named here, so a missing one fails by name), no
    /// button means two things where he stands, and the small rules behind the pad (the cast from a stick, the
    /// left trigger, the press that closed a menu, the words) hold.
    /// </summary>
    public class GamepadFirstWeekTests
    {
        private const string Pad = "<Gamepad>/";

        // Where a press can be made. Two rows sharing a button may not share a place.
        [Flags]
        private enum At
        {
            Foot = 1, FootByABoat = 2, FootAtAHomeDoor = 4, Deck = 8, Oars = 16, Engine = 32, Riding = 64,
            Talking = 128, List = 256, CameraUp = 512,
            AnyFoot = Foot | FootByABoat | FootAtAHomeDoor,
            Out = AnyFoot | Deck | Oars | Engine | Riding,
        }

        private readonly struct Row
        {
            public readonly string Says, Map, Action;
            public readonly At Where;
            public Row(string says, string map, string action, At where) { Says = says; Map = map; Action = action; Where = where; }
        }

        private static readonly Row[] Rows =
        {
            new Row("walk ashore", "Walk", "Move", At.AnyFoot),
            new Row("hurry", "Walk", "Sprint", At.AnyFoot),
            new Row("walk on a deck", "Deck", "Move", At.Deck),
            new Row("interact", "Pad", "Interact", At.Out),
            new Row("next line, or choose, in a talk", "Pad", "Interact", At.Talking),
            new Row("the working hold: rod, pots", "Pad", "Work", At.AnyFoot | At.Deck | At.Oars),
            new Row("the hand on the rod", "Pad", "Aim", At.AnyFoot | At.Deck),
            new Row("row", "Pad", "Row", At.Oars),
            new Row("tie up ashore", "Pad", "Rope", At.FootByABoat),
            new Row("anchor", "Pad", "Rope", At.Deck | At.Oars | At.Engine),
            new Row("buy a home at its door", "Pad", "BuyHome", At.FootAtAHomeDoor),
            new Row("headlamp or searchlight", "Pad", "Lamp", At.AnyFoot | At.Deck | At.Oars | At.Engine),
            new Row("notebook", "Pad", "Notebook", At.Out),
            new Row("hide the readouts", "Hud", "HideAll", At.Out),
            new Row("tide table", "Pad", "TideTable", At.Out),
            new Row("fold the tasks note", "Hud", "ToggleTasks", At.Out),
            new Row("set a pot", "Pad", "SetPot", At.Deck),
            new Row("haul a pot", "Pad", "HaulPot", At.Deck),
            new Row("throw out spoiled catch", "Pad", "ThrowOutSpoiled", At.AnyFoot | At.Deck),
            new Row("raise the camera", "Camera", "Raise", At.AnyFoot | At.Deck | At.CameraUp),
            new Row("take the picture", "Camera", "Shutter", At.CameraUp),
            new Row("aim the camera", "Camera", "Aim", At.CameraUp),
            new Row("autopilot", "Helm", "Autopilot", At.Engine),
            new Row("ride: go", "Drive", "PadGo", At.Riding),
            new Row("race again", "Pad", "RaceAgain", At.Riding),
            new Row("ride: brake and reverse", "Drive", "PadBrakeAndReverse", At.Riding),
            new Row("ride: steer", "Drive", "PadSteer", At.Riding),
            new Row("forks up", "Drive", "PadForksUp", At.Riding),
            new Row("forks down", "Drive", "PadForksDown", At.Riding),
            new Row("move in a list", "Chooser", "PadNavigate", At.List | At.Talking),
        };

        // Read off the pad by name where they are used, so not in the asset: the places they are live.
        private static readonly (string says, string path, At where)[] Raw =
        {
            ("throttle ahead", "dpad/up", At.Engine), ("throttle astern", "dpad/down", At.Engine),
            ("neutral", "buttonEast", At.Engine), ("steer", "leftStick", At.Engine),
            ("zoom out", "leftShoulder", At.Out), ("zoom in", "rightShoulder", At.Out),
            ("pause", "start", At.Out | At.Talking | At.CameraUp),
        };

        private static InputAction Find(in Row row)
        {
            InputAction action = InputSystem.actions.FindActionMap(row.Map, false)?.FindAction(row.Action, false);
            Assert.IsNotNull(action, $"'{row.Says}': the bindings have no {row.Map}/{row.Action}.");
            return action;
        }

        private static string[] PadPaths(InputAction action)
            => action.bindings.Where(b => (b.groups ?? "").Split(';').Contains(InputBindings.GamepadScheme))
                     .Select(b => b.path).ToArray();

        [Test]
        public void EveryActionOfTheFirstWeek_HasAPadButton()
        {
            var missing = new List<string>();
            foreach (Row row in Rows)
                if (PadPaths(Find(in row)).Length == 0) missing.Add(row.Says);
            foreach (PadAct act in Enum.GetValues(typeof(PadAct)))
            {
                (string map, string action) = DevicePadInput.BindingOf(act);
                if (!Rows.Any(r => r.Map == map && r.Action == action)) missing.Add(act + " (no row in this table)");
            }
            Assert.IsEmpty(missing, "no gamepad button for: " + string.Join(", ", missing));
        }

        /// <summary>The camera, the walk and the rest that keep a key beside the pad: the key is still there.</summary>
        [Test]
        public void EveryPadRowInTheAsset_IsKnownToThisTable()
        {
            var unknown = InputSystem.actions.actionMaps.SelectMany(m => m.actions)
                .Where(a => PadPaths(a).Length > 0)
                .Where(a => !Rows.Any(r => r.Map == a.actionMap.name && r.Action == a.name))
                .Select(a => a.actionMap.name + "/" + a.name)
                // the same button and meaning as Pad/Interact, kept on the maps their own readers poll
                .Except(new[] { "Walk/Interact", "Deck/Interact" }).ToArray();
            Assert.IsEmpty(unknown, "a pad button nobody listed, so nobody checked it for clashes: " + string.Join(", ", unknown));
        }

        [Test]
        public void NoButton_MeansTwoThings_WhereHeStands()
        {
            var uses = new List<(string says, string path, string how, At where)>();
            foreach (Row row in Rows)
                foreach (InputBinding b in Find(in row).bindings.Where(b => b.groups == InputBindings.GamepadScheme))
                    uses.Add((row.Says, b.path.Replace(Pad, ""), Kind(b.interactions), row.Where));
            foreach ((string says, string path, At where) in Raw) uses.Add((says, path, "press", where));

            var clashes = new List<string>();
            for (int i = 0; i < uses.Count; i++)
                for (int j = i + 1; j < uses.Count; j++)
                {
                    var (a, b) = (uses[i], uses[j]);
                    if ((a.where & b.where) == 0 || !SameButton(a.path, b.path)) continue;
                    if ((a.how == "tap" && b.how == "hold") || (a.how == "hold" && b.how == "tap")) continue;
                    clashes.Add($"{a.path}: '{a.says}' and '{b.says}' ({a.where & b.where})");
                }
            Assert.IsEmpty(clashes, string.Join("\n", clashes));
        }

        private static string Kind(string interactions)
            => string.IsNullOrEmpty(interactions) ? "press" : interactions.StartsWith("Tap") ? "tap" : "hold";

        private static bool SameButton(string a, string b)
            => a == b || a.StartsWith(b + "/", StringComparison.Ordinal) || b.StartsWith(a + "/", StringComparison.Ordinal);

        /// <summary>A tap and a hold on one button meet: no press is too long for the one and too short for the
        /// other.</summary>
        [Test]
        public void ATapEndsWhereItsHoldBegins()
        {
            foreach (string path in new[] { Pad + "select", Pad + "dpad/left" })
            {
                InputBinding[] both = InputSystem.actions.actionMaps.SelectMany(m => m.bindings)
                    .Where(b => b.path == path).ToArray();
                Assert.AreEqual(2, both.Length, path);
                string tap = both.Single(b => b.interactions.StartsWith("Tap")).interactions.Substring(3);
                string hold = both.Single(b => b.interactions.StartsWith("Hold")).interactions.Substring(4);
                Assert.AreEqual(tap, hold, path + ": the tap's longest is the hold's shortest");
            }
        }

        // ---- the press that closed something ------------------------------------------------------------

        [Test]
        public void APressThatBeganInAMenuOrATalk_DoesNothingInTheWorld()
        {
            foreach (PadAct act in Enum.GetValues(typeof(PadAct)))
            {
                Assert.IsFalse(DevicePadInput.SpentBy(act, false, false), act + " with nothing open");
                Assert.IsTrue(DevicePadInput.SpentBy(act, true, true), act + " in a menu");
            }
            Assert.IsTrue(DevicePadInput.SpentBy(PadAct.ThrowOutSpoiled, false, true), "B closed the talk");
            Assert.IsTrue(DevicePadInput.SpentBy(PadAct.Interact, false, true), "A closed the book");
            Assert.IsFalse(DevicePadInput.SpentBy(PadAct.Advance, false, true), "and A still turns a talk's line");
        }

        // The live half, a held B through a virtual pad, is GamepadHeldPressPlayTests: actions run only in play.

        // ---- the words ------------------------------------------------------------------------------------

        /// <summary>A line that names a key has a twin that names the button. Found by reading every string
        /// constant the game's own assemblies hold, so a new line is caught by name.</summary>
        [Test]
        public void EveryLineThatNamesAKey_HasAPadTwin()
        {
            var namesAKey = new System.Text.RegularExpressions.Regex(
                @"\b(Space|Esc|Backspace|Tab|[Ll]eft mouse|([Pp]ress|[Hh]old|[Tt]ap|with) [A-Z])\b|— [A-Z] (to|sets)\b|\b[A-Z]: ");
            var owed = new List<string>();
            int read = 0;
            foreach (Type type in new[] { typeof(KeyNames), typeof(FishingStrings), typeof(DevicePadInput), typeof(WorldStrings),
                                          typeof(HudStrings), typeof(HiddenHarbours.Economy.HomeDoor), typeof(DevBoatInput) }
                                  .SelectMany(t => t.Assembly.GetTypes()))
            {
                if (type == typeof(KeyNames)) continue;
                var lines = type.GetFields(System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public |
                                           System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly)
                                .Where(x => x.IsLiteral && x.FieldType == typeof(string)).ToDictionary(x => x.Name, x => (string)x.GetRawConstantValue());
                foreach (KeyValuePair<string, string> line in lines)
                {
                    if (line.Value == null || !line.Value.Contains(" ") || line.Key.StartsWith("Pad", StringComparison.Ordinal)) continue;
                    read++;
                    if (!namesAKey.IsMatch(line.Value)) continue;
                    if (line.Value.Contains("/" + KeyNames.PadBack) || line.Value.Contains("/" + KeyNames.PadStart)) continue;
                    if (line.Value.Contains(KeyNames.PadConfirm + KeyNames.Says) && line.Value.Contains(KeyNames.PadBack + KeyNames.Says)) continue;   // the pad's own   // says both
                    if (!lines.ContainsKey("Pad" + line.Key)) owed.Add(type.Name + "." + line.Key + ": " + line.Value);
                }
            }
            Assert.Greater(read, 100, "the game's lines were read");
            Assert.IsEmpty(owed, string.Join("\n", owed));
        }

        /// <summary>The same of the words kept in assets: a line says {act}, {tide} or {cast}, or has a pad's twin beside it.</summary>
        [Test]
        public void EveryLineInTheData_ThatNamesAKey_HasAPadTwin()
        {
            var namesAKey = new System.Text.RegularExpressions.Regex(
                @"\b(Space|Esc|Backspace|Tab|[Ll]eft mouse|([Pp]ress|[Hh]old|[Tt]ap) (the )?[A-Z])\b|— [A-Z] (to|sets)\b");
            var line = new System.Text.RegularExpressions.Regex(@"^\s*(?:- )?(\w+): (.*)$");
            var owed = new List<string>();
            int read = 0;
            foreach (string path in System.IO.Directory.GetFiles("Assets/_Project/Data", "*.asset", System.IO.SearchOption.AllDirectories))
            {
                string at = path.Replace('\\', '/');
                if (at.Contains("/KeyScenes/") || at.Contains("/SetPieces/")) continue;   // notes for builders, never said
                read++;
                string text = System.IO.File.ReadAllText(path);
                if (!namesAKey.IsMatch(text)) continue;
                foreach (string row in text.Split('\n'))
                {
                    var said = line.Match(row.TrimEnd('\r'));
                    if (!namesAKey.IsMatch(row) || (said.Success && said.Groups[1].Value.StartsWith("Pad", StringComparison.Ordinal))) continue;
                    if (!said.Success || !text.Contains("\n  Pad" + said.Groups[1].Value + ": ")) owed.Add(at + ": " + row.Trim());
                }
            }
            Assert.Greater(read, 500, "the data was read");
            Assert.IsEmpty(owed, string.Join("\n", owed));
            foreach (string token in new[] { "{act}", "{tide}", "{cast}" })
                Assert.AreNotEqual(token, KeyNames.Fill(token), "the token is filled");
        }

        // ---- the rod --------------------------------------------------------------------------------------

        private const float Dt = 1f / 60f, Reach = 4f, Swing = 0.14f, Least = 0.3f;

        private static FlickCastResult Cast(Func<int, (Vector2 stick, bool held)> hand, int frames, out int heldFrames)
        {
            var rod = new PadRodPointer();
            var samples = new List<FlickSample>();
            var angler = new Vector2(10f, 5f);
            bool winding = false;
            heldFrames = 0;
            for (int i = 0; i < frames; i++)
            {
                (Vector2 stick, bool held) = hand(i);
                Vector2 at = rod.Tick(Dt, stick, winding, angler, Reach, Swing, Least, ref held);
                if (winding && !held) break;
                if (!held) continue;
                winding = true;
                heldFrames++;
                samples.Add(new FlickSample(at, i * Dt));
            }
            return FlickCastMath.Evaluate(samples.ToArray(), samples.Count, angler, FlickCastSettings.Default, 12f);
        }

        [Test]
        public void DrawnBackAndLetGo_CastsAwayFromTheDraw_AsFarAsItWasDrawn()
        {
            FlickCastResult full = Cast(i => (Vector2.left, i < 20), 60, out _);
            Assert.IsTrue(full.IsCast);
            Assert.Greater(full.Direction.x, 0.99f, "drawn west, it flies east");
            Assert.AreEqual(12f, full.DistanceMetres, 0.6f, "a full draw is a full cast");

            FlickCastResult half = Cast(i => (Vector2.left * 0.5f, i < 20), 60, out _);
            Assert.IsTrue(half.IsCast);
            Assert.Less(half.DistanceMetres, full.DistanceMetres * 0.7f, "half a draw is a shorter one");
        }

        [Test]
        public void DrawnBackFlickedForwardAndLetGo_CastsAsTheMouseDoes()
        {
            // Drawn down for a third of a second, flicked up over four frames, let go at the top.
            FlickCastResult cast = Cast(i => (i < 20 ? Vector2.down : new Vector2(0f, Mathf.Min(1f, -1f + (i - 19) * 0.5f)), i < 25),
                                        60, out int held);
            Assert.IsTrue(cast.IsCast);
            Assert.Greater(cast.Direction.y, 0.99f);
            Assert.AreEqual(25, held, "no swing is added to a flick already made");
        }

        [Test]
        public void ThePressWithTheStickAtRest_IsNoCast_AndAFightsReleaseIsAtOnce()
        {
            Assert.IsFalse(Cast(i => (Vector2.zero, i < 20), 60, out _).IsCast);

            var rod = new PadRodPointer();
            bool held = true;
            rod.Tick(Dt, Vector2.left, false, Vector2.zero, Reach, Swing, Least, ref held);
            held = false;
            Vector2 lean = rod.Tick(Dt, Vector2.left, false, Vector2.zero, Reach, Swing, Least, ref held);
            Assert.IsFalse(held, "the line rests the moment he lets go");
            Assert.AreEqual(Vector2.left * Reach, lean, "and he still leans where the stick is");
        }

        // ---- rowing and riding -----------------------------------------------------------------------------

        [Test]
        public void TheStickTurnsHerTheWayItIsPushed_AndTheKeysStillPullTheirOwnOar()
        {
            Assert.AreEqual((0f, 0f), DevBoatInput.OarStateFor(Vector2.zero));
            Assert.AreEqual(DevBoatInput.OarStateFor(true, false, false, false), DevBoatInput.OarStateFor(Vector2.up));
            Assert.AreEqual(DevBoatInput.OarStateFor(false, true, false, false), DevBoatInput.OarStateFor(Vector2.down));
            // The port oar pulling ahead brings her bow right, the starboard one brings it left.
            Assert.AreEqual((-1f, 1f), DevBoatInput.OarStateFor(Vector2.left), "left: she turns left where she lies");
            Assert.AreEqual((1f, -1f), DevBoatInput.OarStateFor(Vector2.right), "right: she turns right where she lies");
            Assert.AreEqual((0f, 1f), DevBoatInput.OarStateFor(new Vector2(-0.7f, 0.7f)), "ahead and left");
            Assert.AreEqual((1f, 0f), DevBoatInput.OarStateFor(new Vector2(0.7f, 0.7f)), "ahead and right");
            Assert.AreEqual((0f, -1f), DevBoatInput.OarStateFor(new Vector2(-0.7f, -0.7f)), "astern, her stern going left");
            Assert.AreEqual((-1f, 0f), DevBoatInput.OarStateFor(new Vector2(0.7f, -0.7f)), "astern, her stern going right");
            Assert.AreEqual((1f, -1f), DevBoatInput.OarStateFor(false, false, portKey: true, stbdKey: false), "A is the port oar");
            Assert.AreEqual((-1f, 1f), DevBoatInput.OarStateFor(false, false, portKey: false, stbdKey: true), "D is the starboard oar");
            Assert.AreEqual(DevBoatInput.OarStateFor(true, false, false, false), DevBoatInput.OarStateFor(new Vector2(0.2f, 0.9f)),
                            "a thumb a little off straight still rows both oars");
        }

        [Test]
        public void TheLeftTrigger_StopsHerThenBacksUp_AndTheRightGoesByHowFarItIsPulled()
        {
            DriveDemand Ride(float go, float stop, float speed) => DeviceDriveInputSource.MapPad(go, stop, 0f, 0f, speed, 0.5f, 0.3f);
            Assert.AreEqual(0.4f, Ride(0.4f, 0f, 2f).Throttle, 1e-5f);
            Assert.IsTrue(Ride(0f, 1f, 5f).Brake, "rolling ahead it brakes");
            Assert.IsTrue(Ride(1f, 1f, 5f).Brake, "and wins over the other");
            Assert.IsFalse(Ride(0f, 0.2f, 5f).Brake, "a light pull only eases her");
            Assert.Less(Ride(0f, 0.2f, 5f).Throttle, 0f);
            Assert.IsFalse(Ride(0f, 1f, 0f).Brake, "stopped, it backs her up");
            Assert.AreEqual(-1f, Ride(0f, 1f, 0f).Throttle, 1e-5f);
            Assert.AreEqual(-1f, Ride(0f, 1f, -2f).Throttle, 1e-5f, "and goes on backing");
            Assert.AreEqual(1f, DeviceDriveInputSource.MapPad(0f, 0f, -1f, 0f, 0f, 0.5f, 0.3f).Steer, "left is +1, as A is");
        }

        [Test]
        public void KeysAndPadTogether_NeitherSilencesTheOther()
        {
            DriveDemand both = DeviceDriveInputSource.Together(new DriveDemand(1f, 0f, false), new DriveDemand(0f, -0.5f, false));
            Assert.AreEqual(1f, both.Throttle);
            Assert.AreEqual(-0.5f, both.Steer);
        }

        // ---- the words -------------------------------------------------------------------------------------

        /// <summary>The first dig's hint, as the note shows it: the keys' words as they were, and the pad's own.</summary>
        [Test]
        public void TheDigHint_KeepsItsWordsOnTheKeys_AndHasItsOwnOnThePad()
        {
            StoryGateDef gate = Resources.LoadAll<StoryGateDef>("StoryGates").First(g => !string.IsNullOrEmpty(g.Opening?.DigLine));
            var save = SaveMigration.NewGame();
            save.OwnedLicenses.Add(gate.Opening.ShellfishLicenceId);
            var facts = new OnboardingFacts(metGinny: true, landedCatch: false, hasCodLicence: false, hasRod: false,
                                            boughtDory: false, doryRepaired: false, onboarded: false);
            string Hint() => WorldStrings.ForDevice(gate.Opening.Next(in facts, save, new InMemoryFlagStore(), carryingShellfish: false));
            try
            {
                ActiveControlDevice.Reset();
                Assert.AreEqual("Check Tab for low tide. Dig at two squirts on the flats with the shovel from the mailbox.", Hint());
                ActiveControlDevice.Report(ControlDevice.Gamepad);
                Assert.AreEqual("D-pad left: tide table. Look for low tide. Dig at two squirts on the flats with the shovel from the mailbox.", Hint());
                Assert.AreEqual(Hint(), string.Join(" ", QuestPanelLayout.Rows(Hint())), "all of it fits the note");
            }
            finally { ActiveControlDevice.Reset(); }
        }

        [Test]
        public void ThePromptsNameTheDeviceInUse()
        {
            try
            {
                ActiveControlDevice.Reset();
                Assert.AreEqual("Hold E, Tab, Space", KeyNames.Fill("Hold {act}, {tide}, {cast}"));
                Assert.AreEqual(WorldStrings.OnboardTalkGinny, WorldStrings.ForDevice(WorldStrings.OnboardTalkGinny));
                ActiveControlDevice.Report(ControlDevice.Gamepad);
                Assert.AreEqual("Hold A, d-pad left, RT", KeyNames.Fill("Hold {act}, {tide}, {cast}"));
                Assert.AreEqual(WorldStrings.PadOnboardTalkGinny, WorldStrings.ForDevice(WorldStrings.OnboardTalkGinny));
                Assert.AreEqual(WorldStrings.PadOnboardDigClams, WorldStrings.ForDevice(WorldStrings.OnboardDigClams));
                Assert.IsNull(KeyNames.Fill(null));
            }
            finally { ActiveControlDevice.Reset(); }
        }

        [Test]
        public void ThePadLines_NameNoKeyAndNoMouse()
        {
            var lines = new List<string>
            {
                DevFishingInput.PadNoticeCastAtHelm, DevFishingInput.PadNoticeCastNeedsRod,
                HudStrings.PadFishingAtHelm, HudStrings.PadTideTableCloseHint, WardrobeStrings.PadHint,
                ShellStrings.PadPauseHint, ShellStrings.PadSettingsHint,
                WorldStrings.PadContinueHint, WorldStrings.PadOnboardTalkGinny, WorldStrings.PadOnboardDigClams,
            };
            var sea = UnityEditor.AssetDatabase.LoadAssetAtPath<HiddenHarbours.App.ArrivalSeaDef>("Assets/_Project/Data/Intro/ArrivalSea.asset");
            string[] lesson = { sea.PadTakeRod, sea.PadCast, sea.PadWindBack, sea.PadStrike, sea.PadPull, sea.PadRest, sea.PadStow };
            Assert.IsFalse(lesson.Any(string.IsNullOrEmpty), "every lesson line that names a key has its pad line");
            lines.AddRange(lesson);
            foreach (string line in lines)
                Assert.IsFalse(System.Text.RegularExpressions.Regex.IsMatch(line, @"\b(E|Q|Esc|Tab|Space|Enter|Shift|W/S|mouse)\b"), line);
        }
    }
}
