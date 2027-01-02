using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Tools.RigBaking;
using HiddenHarbours.World;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// Basil Samson wears his own outfit (owner, 2026-11-25: outfit A, a cream knit jumper, charcoal
    /// trousers and a navy peaked cap) as a skin of his own, and Hector Bernard wears his own (owner, 2026-12-05). Both ends of the chain are held: the data (NpcDef, build, visual, skin) and the one
    /// reference the St Peters scene draws Basil with, since a scene placed before the outfit existed
    /// would otherwise keep drawing the skipper.
    /// </summary>
    public class BasilOutfitTests
    {
        const string Npcs = "Assets/_Project/Data/NPCs";
        const string BasilVisualPath = "Assets/_Project/Data/Characters/BasilIso.asset";
        const string SkipperVisualPath = "Assets/_Project/Data/Characters/SkipperIso.asset";
        const string StPetersScene = "Assets/_Project/Scenes/StPeters.unity";
        const string BasilRig10SkinPath = "Assets/_Project/Data/Characters/Skin/basil.asset";
        static string Rig13SkinId => CharacterSkinAssetBaker.VariantIdFor(CharacterRigKit.Rig13, "basil");

        // The five player boat clips remain separate while Basil skippers no boat.
        static readonly string[] PlayerBoatStates =
        {
            "drive_helm_bowrider", "drive_helm_express_cruiser", "drive_helm_go_fast", "astride_helm_jet_ski", "row_oars",
        };

        // Only the player reaches for things this way: what villagers lift and set down they do in movements of their own.
        // Held to it by NoVillagerReachesAsThePlayerDoes.
        static readonly string[] PlayerReachStates =
        {
            "pickAcross_L", "pickAcross_R", "pickGround_L", "pickGround_R",
            "pickHandle_L", "pickHandle_R", "pickWaist_L", "pickWaist_R",
        };

        // Only the player puts a tool on their back. Held to it by NoVillagerPutsAToolOnTheirBack.
        static readonly string[] PlayerBackStates = { "pickBack_L", "pickBack_R" };

        // Only the player sits astride a machine. Held to it by NoVillagerRidesAMachine.
        static readonly string[] PlayerRideStates =
        {
            "ride_bike_air", "ride_bike_back", "ride_bike_bend", "ride_bike_on", "ride_bike_pace", "ride_bike_sit", "ride_bike_slide",
            "ride_quad_air", "ride_quad_back", "ride_quad_bend", "ride_quad_on", "ride_quad_pace", "ride_quad_sit", "ride_quad_slide",
            "ride_trike_air", "ride_trike_back", "ride_trike_bend", "ride_trike_on", "ride_trike_pace", "ride_trike_sit", "ride_trike_slide",
        };

        // Serving at a cafe, and eating a bowl on his feet, is done by the player and by whoever keeps the cafe.
        // Held to it by NobodyElseServesAtACafe.
        static readonly string[] CafeServingStates =
        {
            "bowlTake", "dishSet", "dishSetCounter", "dishTake", "eatStanding", "ladleBowl", "washBowl",
        };

        // Only the player works with a long tool in both hands. Held to it by NoVillagerWorksWithThePlayersTools.
        static readonly string[] PlayerWorkStates =
        {
            "axeReady", "axeSwing", "barLoose", "barReady", "scytheMow", "scytheReady", "shoveOn", "shoveSquare",
        };

        static NpcDef Npc(string asset)
        {
            var npc = AssetDatabase.LoadAssetAtPath<NpcDef>($"{Npcs}/{asset}.asset");
            Assert.IsNotNull(npc, $"no NpcDef at {Npcs}/{asset}.asset");
            return npc;
        }

        static IEnumerable<string> ActivityClips(NpcActivityDef activity)
        {
            NpcClipRotation rotation;
            switch (activity)
            {
                case NpcAnglingActivityDef angling:
                    yield return angling.Script.LandClipKey;
                    var show = angling.Script.ShowCatch;
                    yield return show.TurnClipKey;
                    yield return show.ClipKey;
                    yield return show.StowClipKey;
                    foreach (var key in show.StowClipKeysByFacing ?? Array.Empty<string>()) yield return key;
                    yield break;
                case NpcChoreographyActivityDef job:
                    yield return job.CarryWalkState;
                    foreach (var step in job.Opening.Concat(job.Loop).Concat(job.Closing)) yield return step.State;
                    yield break;
                case NpcBeatLoopActivityDef part:
                    yield return part.StateKey;
                    yield break;
                case NpcStoreBoardActivityDef board:
                    yield return board.ReachState;
                    yield break;
                case NpcBarKeeperActivityDef bar:
                    foreach (var task in bar.Tasks)
                    {
                        yield return task.PickUp;
                        yield return task.Loop;
                        yield return task.PutDown;
                    }
                    yield break;
                case NpcSeatedActivityDef seat:
                    yield return seat.PoseState;
                    yield return seat.SitDownState;
                    yield return seat.StandUpState;
                    yield return seat.DrinkRestState;
                    rotation = seat.Rotation;
                    break;
                case NpcStandingActivityDef standing:
                    yield return standing.DrinkRestState;
                    rotation = standing.Rotation;
                    break;
                default:
                    throw new NotSupportedException(activity.GetType().Name);
            }
            if (rotation == null) yield break;
            yield return rotation.SipState;
            foreach (var choice in rotation.Clips) yield return choice.StateKey;
        }

        [Test]
        public void EveryVillagerDrawsTheClipsNamedByTheirActivities()
        {
            int checkedClips = 0;
            foreach (var (npc, activity) in CharacterSkinAssetBaker.RoutineActivities())
            {
                var skin = npc.Build.Visual.Skin;
                foreach (string key in ActivityClips(activity).Where(k => !string.IsNullOrEmpty(k)))
                {
                    // The counter rotation skips unavailable fidgets. Marguerite has her own pair.
                    if (npc.Id == "npc.marguerite_leblanc" && activity.Id == "npc_activity.store_counter_tending"
                        && key == "idleScratch") continue;
                    Assert.IsTrue(skin.TryGetClip(key, out _) && skin.DrawsAsMesh(key),
                        $"{npc.Id} / {activity.Id} needs {key} on {skin.Id}");
                    checkedClips++;
                }
            }
            Assert.Positive(checkedClips);
        }

        [Test]
        public void BasilsFigure_ResolvesToHisOwnSkin()
        {
            NpcDef basil = Npc("BasilSamson");
            Assert.IsNotNull(basil.Build, "Basil has no build");
            Assert.AreEqual("char_build.basil", basil.Build.Id);
            Assert.AreEqual("basil", basil.Build.Preset);
            Assert.IsNotNull(basil.Build.Visual, "Basil's build has no visual def");
            Assert.AreEqual("visual.basil_iso", basil.Build.Visual.Id);
            Assert.IsNotNull(basil.Build.Visual.Skin, "Basil's visual def links no skin, so he would draw as sprites");
            Assert.AreEqual(Rig13SkinId, basil.Build.Visual.Skin.Id);
            Assert.AreEqual("basil", basil.Build.Visual.Skin.Preset);
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(BasilRig10SkinPath), "Basil's rig 10 skin is gone");
            Assert.IsTrue(basil.Build.Visual.Skin.IsUsable(), "Basil's skin does not read as usable");
            Assert.IsTrue(basil.HasBakedBody, "Basil's build reads as no baked body");
        }

        // Owner, 2026-12-05: Hector leaves the skipper's oilskins for his own outfit (olive drab oilskins,
        // a cream collar, a charcoal flat cap), so neither he nor Basil wears the bare skipper skin.
        [Test]
        public void HectorsFigure_WearsHisOwnOutfit_NotTheSkippersNorBasils()
        {
            NpcDef hector = Npc("HectorBernard");
            Assert.IsNotNull(hector.Build, "Hector has no build");
            Assert.AreEqual("char_build.hector_bernard", hector.Build.Id);
            Assert.AreEqual("hector_bernard", hector.Build.Preset);
            Assert.IsNotNull(hector.Build.Visual?.Skin, "Hector's visual def links no skin");
            Assert.AreEqual(CharacterSkinAssetBaker.VariantIdFor(CharacterRigKit.Rig13, "hector_bernard"), hector.Build.Visual.Skin.Id);
            Assert.AreEqual("hector_bernard", hector.Build.Visual.Skin.Preset);
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<CharacterSkinDef>("Assets/_Project/Data/Characters/Skin/hector_bernard.asset"),
                "Hector's rig 10 skin is gone");
            foreach (string path in new[] { SkipperVisualPath, BasilVisualPath })
                Assert.AreNotSame(AssetDatabase.LoadAssetAtPath<CharacterVisualDef>(path).Skin, hector.Build.Visual.Skin);
            Assert.AreNotEqual("charskin.skipper", hector.Build.Visual.Skin.Id);
            Assert.AreNotEqual("charskin.basil", hector.Build.Visual.Skin.Id);
        }

        /// <summary>The two movements a villager's skin may lack for good: no villager's work asks for them, and nobody but
        /// the player has the hands that do. When either changes, the skins need them and the list goes.</summary>
        [Test]
        public void NoVillagerPutsAToolOnTheirBack()
        {
            CollectionAssert.AreEqual(new[] { "pickBack_L", "pickBack_R" }, PlayerBackStates);
            AssertOnlyThePlayerDoes(PlayerBackStates);
        }

        /// <summary>As above, for the eight reaches to a thing.</summary>
        [Test]
        public void NoVillagerReachesAsThePlayerDoes()
        {
            CollectionAssert.AreEqual(new[]
            {
                "pickAcross_L", "pickAcross_R", "pickGround_L", "pickGround_R",
                "pickHandle_L", "pickHandle_R", "pickWaist_L", "pickWaist_R",
            }, PlayerReachStates);
            AssertOnlyThePlayerDoes(PlayerReachStates);
        }

        /// <summary>As above, for the clips of a rider on a quad, a trike or a bike. Their names are put together as she
        /// is ridden, so the one body that does it is held to as well.</summary>
        [Test]
        public void NoVillagerRidesAMachine()
        {
            CharacterSkinDef player = AssetDatabase.LoadAssetAtPath<CharacterVisualDef>(SkipperVisualPath).Skin;
            CollectionAssert.AreEquivalent(player.MeshStates.Where(RiderPose.IsRide), PlayerRideStates, "the rider's clips have changed");
            CollectionAssert.AreEqual(new[] { "HiddenHarbours.Player.PlayerDrivePresenter" },
                AppDomain.CurrentDomain.GetAssemblies().Where(a => a.GetName().Name.StartsWith("HiddenHarbours.") && !a.GetName().Name.Contains("Tests"))
                    .SelectMany(a => a.GetTypes()).Where(t => t.GetFields(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public
                        | BindingFlags.NonPublic | BindingFlags.DeclaredOnly).Any(f => f.FieldType == typeof(RiderPose))).Select(t => t.FullName).ToArray(),
                "another body rides: its skin may need the rider's clips");
            AssertOnlyThePlayerDoes(PlayerRideStates, "PlayerDrivePresenter");
        }

        /// <summary>As above, for the work with the axe, the bar, the scythe and the shoulder.</summary>
        [Test]
        public void NoVillagerWorksWithThePlayersTools()
        {
            WorkMoveDef[] moves = AssetDatabase.FindAssets("t:WorkMoveDef").Select(g => AssetDatabase.LoadAssetAtPath<WorkMoveDef>(AssetDatabase.GUIDToAssetPath(g))).ToArray();
            CollectionAssert.AreEquivalent(PlayerWorkStates, moves.SelectMany(m => new[] { m.ReadyClip, m.LoopClip }).Distinct(), "the work movements have changed");
            CollectionAssert.AreEqual(new[] { "HiddenHarbours.Player.PlayerWorkActs" },
                TypeCache.GetTypesDerivedFrom<IWorkFigure>().Where(t => !t.FullName.Contains(".Tests.")).Select(t => t.FullName).ToArray(),
                "another body works with the long tools: its skin may need the movements");
            foreach (var (npc, activity) in CharacterSkinAssetBaker.RoutineActivities())
                CollectionAssert.IsEmpty(ActivityClips(activity).Intersect(PlayerWorkStates), $"{npc.Id} / {activity.Id} works with the player's tools");
        }

        /// <summary>As above, for serving at a cafe. Its service moves two bodies, the player's and the one who stands at its
        /// counter: she needs every movement but his eating, each guest who sits there needs the movements of a meal, and
        /// Basil is neither. When he becomes one, his skin needs the movements and this says so.</summary>
        [Test]
        public void NobodyElseServesAtACafe()
        {
            RoutineDef[] days = AssetDatabase.FindAssets("t:RoutineDef", new[] { "Assets/_Project/Data" })
                .Select(g => AssetDatabase.LoadAssetAtPath<RoutineDef>(AssetDatabase.GUIDToAssetPath(g))).ToArray();
            NpcDef[] Who(Func<string, bool> station) => days.Where(d => d.Npc != null && d.Entries
                .Concat((d.WeeklyDays ?? Array.Empty<RoutineWeeklyDay>()).SelectMany(w => w.Entries)).Any(e => station(e.StationId)))
                .Select(d => d.Npc).Distinct().ToArray();
            CafeDef[] cafes = AssetDatabase.FindAssets("t:CafeDef").Select(g => AssetDatabase.LoadAssetAtPath<CafeDef>(AssetDatabase.GUIDToAssetPath(g))).ToArray();
            Assert.IsNotEmpty(cafes, "the cafe was not found");
            foreach (CafeDef cafe in cafes)
            {
                NpcDef[] keepers = Who(s => s == cafe.ServingStations.Keeper), guests = Who(s => cafe.ServingStations.Seats.Contains(s));
                Assert.IsNotEmpty(keepers, cafe.Id + " has nobody at its counter");
                Assert.IsNotEmpty(guests, cafe.Id + " has no guests");
                void Draws(NpcDef npc, IEnumerable<string> states)
                {
                    CharacterSkinDef skin = npc.Build.Visual.Skin;
                    CollectionAssert.IsEmpty(states.Where(s => !skin.TryGetClip(s, out _) || !skin.DrawsAsMesh(s)), $"{npc.Id} at {cafe.Id}");
                }
                foreach (NpcDef keeper in keepers) Draws(keeper, CafeServingStates.Where(s => s != "eatStanding"));
                foreach (NpcDef guest in guests) Draws(guest, new[] { "spoonUp", "eatSeated", "soupRest", "spoonDown", "coinsSeated" });
                CollectionAssert.DoesNotContain(keepers.Concat(guests), Npc("BasilSamson"), "Basil serves or eats at " + cafe.Id);
            }
            foreach (var (npc, activity) in CharacterSkinAssetBaker.RoutineActivities())
                CollectionAssert.IsEmpty(ActivityClips(activity).Intersect(CafeServingStates), $"{npc.Id} / {activity.Id} serves as at a cafe");
            CollectionAssert.AreEqual(new[] { "HiddenHarbours.Player.PlayerHandActs" },
                TypeCache.GetTypesDerivedFrom<IHandFigure>().Where(t => !t.FullName.Contains(".Tests.")).Select(t => t.FullName).ToArray(),
                "another body reaches by the hand acts: its skin may need the player's movements");
        }

        /// <summary>The checks above see a villager's act that is spoilt, and say which act and whose.</summary>
        [TestCase("pickHandle_R")]
        [TestCase("ride_quad_sit")]
        public void ASpoiltVillagerAct_IsFound_WithItsNameAndThePersons(string state)
        {
            string[] states = PlayerReachStates.Concat(PlayerRideStates).ToArray();
            var act = AssetDatabase.LoadAssetAtPath<NpcChoreographyActivityDef>("Assets/_Project/Data/NPCs/Activities/FlatsDigBesideActivity.asset");
            Assert.IsNotNull(act);
            Assert.IsNull(Asks("whole", EditorJsonUtility.ToJson(act), states, () => WhoDoes(act)));
            NpcChoreographyActivityDef spoilt = UnityEngine.Object.Instantiate(act);
            RoutineDef day = UnityEngine.ScriptableObject.CreateInstance<RoutineDef>();
            try
            {
                string json = EditorJsonUtility.ToJson(act);
                Assert.IsTrue(json.Contains("\"lift\""), "the act to spoil has changed");
                EditorJsonUtility.FromJsonOverwrite(json.Replace("\"lift\"", $"\"{state}\""), spoilt);
                day.Npc = Npc("BasilSamson");
                day.Entries = new[] { new RoutineEntry { Doing = spoilt } };
                string said = Asks(spoilt.Id, EditorJsonUtility.ToJson(spoilt), states, () => WhoDoes(spoilt, day));
                Assert.IsNotNull(said, "a spoilt act goes by unseen");
                StringAssert.Contains(state, said);
                StringAssert.Contains("npc_activity.flats_dig_beside", said);
                StringAssert.Contains(day.Npc.Id, said);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(spoilt);
                UnityEngine.Object.DestroyImmediate(day);
            }
        }

        // Every asset, prefab and scene of the game and its code. Only the skins that hold these movements and the table of
        // the player's own hand acts may name them.
        static void AssertOnlyThePlayerDoes(string[] states, string body = "CarryHands")
        {
            CollectionAssert.AreEqual(new[] { "HiddenHarbours.Player.PlayerHandActs" },
                TypeCache.GetTypesDerivedFrom<IHandFigure>().Where(t => !t.FullName.Contains(".Tests.")).Select(t => t.FullName).ToArray(),
                "another body reaches by the hand acts: its skin may need the player's movements");

            string his = ScriptGuid(body), villager = ScriptGuid("VillagerRoutine");
            var wrong = new List<string>();
            int acts = 0, scenes = 0;
            foreach (string path in Directory.EnumerateFiles("Assets/_Project", "*.*", SearchOption.AllDirectories).Select(f => f.Replace('\\', '/')))
            {
                string kind = Path.GetExtension(path);
                if (kind != ".asset" && kind != ".prefab" && kind != ".unity" && kind != ".cs") continue;
                if (kind == ".asset")
                {
                    Type type = AssetDatabase.GetMainAssetTypeAtPath(path);
                    if (type == typeof(CharacterSkinDef) || type == typeof(HandActDef)) continue;
                    if (type != null && typeof(NpcActivityDef).IsAssignableFrom(type)) acts++;
                }
                string text = File.ReadAllText(path);
                string asks = Asks(path, text, states, () => WhoDoes(AssetDatabase.LoadMainAssetAtPath(path)));
                if (asks != null) wrong.Add(asks);
                if (kind != ".prefab" && kind != ".unity") continue;
                if (kind == ".unity") scenes++;
                var theirs = new HashSet<string>(Carriers(text, villager));
                if (theirs.Count > 0 && Carriers(text, his).Any(theirs.Contains)) wrong.Add($"{path}: a villager has the player's {body}");
            }
            Assert.Greater(acts, 20, "the villagers' work was not found");
            Assert.Greater(scenes, 5, "the places were not found");
            CollectionAssert.IsEmpty(wrong, "a villager is asked for a movement their skin lacks");
        }

        // Null when none of the states is named in it; otherwise which, in what, and whose it is.
        static string Asks(string what, string text, string[] states, Func<string> who)
        {
            string[] named = text.Contains("pick") || text.Contains("ride_") ? states.Where(s => Regex.IsMatch(text, $@"\b{s}\b")).ToArray() : Array.Empty<string>();
            return named.Length == 0 ? null : $"{what}, {who()}: {string.Join(", ", named)}";
        }

        static string WhoDoes(UnityEngine.Object act, params RoutineDef[] more)
        {
            if (act == null) return "code";
            string path = AssetDatabase.GetAssetPath(act);
            string[] people = AssetDatabase.FindAssets("t:RoutineDef").Select(AssetDatabase.GUIDToAssetPath)
                .Where(r => path != "" && AssetDatabase.GetDependencies(r, true).Contains(path))
                .Select(AssetDatabase.LoadAssetAtPath<RoutineDef>)
                .Concat(more.Where(r => r.Entries.Any(e => e.Doing == act)))
                .Select(r => r.Npc != null ? r.Npc.Id : r.Id).Distinct().ToArray();
            string id = act is NpcActivityDef its ? its.Id : act.name;
            return $"{id}, done by {(people.Length > 0 ? string.Join(" and ", people) : "nobody's day")}";
        }

        static string ScriptGuid(string type)
        {
            string guid = AssetDatabase.FindAssets($"t:MonoScript {type}")
                .FirstOrDefault(g => Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(g)) == type);
            Assert.IsNotNull(guid, type);
            return guid;
        }

        // The objects in a scene or prefab that have this component.
        static IEnumerable<string> Carriers(string yaml, string scriptGuid)
        {
            for (int at = yaml.IndexOf(scriptGuid, StringComparison.Ordinal); at >= 0; at = yaml.IndexOf(scriptGuid, at + 1, StringComparison.Ordinal))
            {
                int line = yaml.LastIndexOf('\n', at), its = yaml.LastIndexOf("m_GameObject: {fileID: ", at, StringComparison.Ordinal);
                if (its < 0 || yaml.IndexOf("m_Script:", line + 1, StringComparison.Ordinal) > at) continue;
                its += "m_GameObject: {fileID: ".Length;
                yield return yaml.Substring(its, yaml.IndexOf('}', its) - its);
            }
        }

        // Compare working states separately from personal fidgets and player-only boat poses.
        [Test]
        public void BasilsSkin_IsNotTheSkippersAndDrawsTheSameStates()
        {
            CharacterSkinDef basil = Npc("BasilSamson").Build.Visual.Skin;
            CharacterSkinDef skipper = AssetDatabase.LoadAssetAtPath<CharacterVisualDef>(SkipperVisualPath)?.Skin;
            CharacterSkinDef rig10 = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(BasilRig10SkinPath);
            Assert.IsNotNull(skipper, "the skipper's visual links no skin");
            Assert.IsNotNull(rig10, "Basil's rig 10 skin is gone");
            Assert.AreNotSame(skipper, basil);
            Assert.AreNotEqual(skipper.Id, basil.Id);

            var idles = IdleFidgetLibraryDef.Shipped.Fidgets
                .Where(f => f != null && f.Kind == IdleFidgetDef.Channel.Clip).Select(f => f.ClipKey).ToHashSet();
            foreach (string key in new[] { "idleSky", "idleCap" })
                Assert.IsTrue(basil.DrawsAsMesh(key) && basil.TryGetClip(key, out _), key);
            foreach (var (name, other) in new[] { ("the skipper", skipper), ("his rig 10 skin", rig10) })
            {
                var missing = other.MeshStates.Except(basil.MeshStates).OrderBy(s => s, StringComparer.Ordinal).ToList();
                var unexpected = missing.Where(s => Array.IndexOf(PlayerBoatStates, s) < 0
                                                       && Array.IndexOf(PlayerReachStates, s) < 0
                                                       && Array.IndexOf(PlayerBackStates, s) < 0
                                                       && Array.IndexOf(CafeServingStates, s) < 0
                                                       && Array.IndexOf(PlayerWorkStates, s) < 0
                                                       && Array.IndexOf(PlayerRideStates, s) < 0 && !idles.Contains(s)).ToList();
                CollectionAssert.IsEmpty(unexpected,
                    $"Basil's skin drops states {name} draws: {string.Join(", ", unexpected)}");
            }

            string basilVisual = AssetDatabase.GetAssetPath(Npc("BasilSamson").Build.Visual);
            foreach (string guid in AssetDatabase.FindAssets("t:BoatOwnerDef"))
            {
                var owner = AssetDatabase.LoadAssetAtPath<BoatOwnerDef>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.IsFalse(owner != null && owner.Skipper != null && AssetDatabase.GetAssetPath(owner.Skipper) == basilVisual,
                    $"{owner?.name} has Basil skipper a boat, but his skin has no seated helm or oars states");
            }
        }

        [Test]
        public void StPetersScene_DrawsBasilWithHisOwnVisual()
        {
            string basilGuid = AssetDatabase.AssetPathToGUID(BasilVisualPath);
            string skipperGuid = AssetDatabase.AssetPathToGUID(SkipperVisualPath);
            Assert.IsNotEmpty(basilGuid, $"{BasilVisualPath} is not in the asset database");

            string scene = File.ReadAllText(StPetersScene);
            // The BasilSamson GameObject's id, then the IsoCharacterSprite on that GameObject.
            Match go = Regex.Match(scene, @"--- !u!1 &(\d+)\r?\nGameObject:(?:(?!\n--- ).)*?m_Name: BasilSamson\r?\n",
                                   RegexOptions.Singleline);
            Assert.IsTrue(go.Success, "St Peters has no BasilSamson GameObject");
            string id = go.Groups[1].Value;
            Match sprite = Regex.Match(scene,
                @"m_GameObject: \{fileID: " + id + @"\}(?:(?!\n--- ).)*?IsoCharacterSprite\r?\n\s*_visual: \{fileID: \d+, guid: ([0-9a-f]{32})",
                RegexOptions.Singleline);
            Assert.IsTrue(sprite.Success, "Basil's GameObject in St Peters carries no IsoCharacterSprite");
            Assert.AreEqual(basilGuid, sprite.Groups[1].Value,
                sprite.Groups[1].Value == skipperGuid
                    ? "St Peters still draws Basil with the skipper's visual def (oilskins)"
                    : "St Peters draws Basil with a visual def that is not his");
        }
    }
}
