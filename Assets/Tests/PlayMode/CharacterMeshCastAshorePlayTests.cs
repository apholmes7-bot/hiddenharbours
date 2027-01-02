using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif
using HiddenHarbours.Art;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.World;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>A villager ashore on St Peters draws as her mesh while both cast switches are on, and as her sprite,
    /// exactly as before, while <see cref="GameConfig.MeshCastAshore"/> is off</b> (ADR 0044, amendment
    /// 2026-09-27, which supersedes option (b)'s "Villagers stay sprites ashore" for villagers).
    ///
    /// <para>The island loads as it ships, with Art's figure service registered. Each villager's
    /// <see cref="Interactable"/> gives her an <see cref="NpcFigureStand"/> at Awake, and the stand asks for her
    /// figure. The switches are then set on a runtime COPY of the loaded config, never on the asset, so these
    /// cases hold whatever the asset ships. The presenter hides a sprite through <c>forceRenderingOff</c> and
    /// never touches <c>enabled</c>. The routine's shelter owns <c>enabled</c>, so a villager indoors is
    /// asserted as sheltered, not skipped.</para>
    ///
    /// <para><b>Retired by name, with the production behaviour that died with them:</b>
    /// <c>EveryVillagerAshore_DrawsTheirSpriteExactlyAsToday_WithTheCastSwitchOn</c> held option (b)'s
    /// "villagers are not wired" (no villager carried a presenter or a figure), and
    /// <c>TheSameSkinnedDef_IsAMeshAboard_AndTheSpriteAshore_InOneWorld</c> held a villager's
    /// <c>Refusal.Ashore</c>. Each is replaced by an ON case and an OFF case.</para>
    ///
    /// <para>The adder's cases build their hosts in code, with a recording service in the locator.</para>
    /// </summary>
    public class CharacterMeshCastAshorePlayTests
    {
        private const string SceneName = "StPeters";
        private const string CleanupSceneName = "CastAshoreCleanup";
        private const string SkipperOwnerPath = "Assets/_Project/Data/Boats/Owners/MacdonaldRoss.asset";

        /// <summary>The St Peters villager whose own art def is also put aboard a boat as its skipper, so one
        /// skinned def is drawn in two places in one world. Until 2026-11-25 this was Basil in Leo Arsenault's
        /// skipper's def, then Junior in Ross MacDonald's (both the deckhand). Since every villager wears an
        /// outfit of their own, no committed boat owner shares a St Peters villager's def any more, so the test
        /// puts the villager's own def aboard a clone of a committed owner (<see cref="TheSharedDefVillager"/>).</summary>
        private const string SharedDefVillagerName = "JuniorPoirier";

        /// <summary>St Peters stands six routines today. Fewer means the scene lost villagers, and a check
        /// over the rest is no longer the island the owner asked about.</summary>
        private const int VillagersOnTheIsland = 6;

        /// <summary>The plates' hour, on the second day: most of the island is out of doors.</summary>
        private const double NoonHour = 12d;

        /// <summary>Far from the island, its colliders, its triggers and its people.</summary>
        private static readonly Vector2 OffshoreBerth = new Vector2(-2000f, -2000f);

        private const float SkipperHeadingDegrees = 135f;
        private const int SettleFrames = 3;

        /// <summary>How many of the villagers' shelter checks to let pass, in real time, after the clock
        /// jumps. <see cref="VillagerRoutine"/> re-decides shelter every
        /// <see cref="VillagerRoutine.ShelterCheckSeconds"/> of unscaled time, so a fast runner's three
        /// frames could read a villager before her routine had stood her out of doors (the 09-30 and 10-31
        /// reds, the same three villagers each time). Two checks: one boundary is certain, the second is
        /// slack.</summary>
        private const float ShelterChecksToWait = 2f;
        private const float YawToleranceDegrees = 0.01f;
        private const float WalkBandMiddle = 0.5f;
        private const float RunPastThreshold = 1.5f;

        /// <summary>How far into her walk off a station a villager is read: one game minute, or half way where the walk
        /// is shorter than two (from the cafe's counter to its sink).</summary>
        private const float WalkedOffHours = 1f / 60f;

        private readonly HashSet<GameObject> _residentBefore = new HashSet<GameObject>();
        private readonly List<Object> _spawned = new();
        private bool _serviceSwapped;
        private ICharacterFigurePresentationService _serviceBefore;

        private static Scene PersistentScene()
        {
            var probe = new GameObject("__ddolProbe");
            Object.DontDestroyOnLoad(probe);
            Scene s = probe.scene;
            Object.DestroyImmediate(probe);
            return s;
        }

        private static List<GameObject> PersistentRoots()
        {
            Scene s = PersistentScene();
            return s.IsValid() ? s.GetRootGameObjects().ToList() : new List<GameObject>();
        }

        [UnitySetUp]
        public IEnumerator SetUpRegion()
        {
            _residentBefore.Clear();
            foreach (GameObject go in PersistentRoots()) _residentBefore.Add(go);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDownRegion()
        {
            LogAssert.ignoreFailingMessages = false;
            GameServices.PendingArrivalKey = null;
            if (_serviceSwapped) CharacterFigurePresentation.Service = _serviceBefore;
            _serviceSwapped = false;
            _serviceBefore = null;

            foreach (var o in _spawned)
                if (o != null) Object.Destroy(o);
            _spawned.Clear();

            // A case that loads no region (the adder's) leaves the last teardown's scene standing: use it again.
            Scene clean = SceneManager.GetSceneByName(CleanupSceneName);
            if (!clean.IsValid()) clean = SceneManager.CreateScene(CleanupSceneName);
            SceneManager.SetActiveScene(clean);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                Scene s = SceneManager.GetSceneAt(i);
                if (s.IsValid() && s != clean && s.name == SceneName)
                    yield return HiddenHarbours.Tests.Support.SceneSettle.Unload(s);
            }

            foreach (GameObject go in PersistentRoots())
                if (go != null && !_residentBefore.Contains(go)) Object.DestroyImmediate(go);

            GameServices.Reset();
            yield return null;
        }

        // ------------------------------------------------------------------ every villager

        [UnityTest]
        public IEnumerator Marguerite_WalksOffTheCounterForLunchAndAfterClosing()
        {
            yield return LoadTheIsland();
            yield return AtNoon();
            var person = Villagers().Single(v => v.name == "MargueriteLeBlanc");
            var routine = person.GetComponent<VillagerRoutine>();
            foreach (float scheduled in new[] { 13f, 17.7f })
            {
                int next = routine.Pose.BlockIndex + 1;
                Assert.AreEqual(scheduled, routine.Routine.Entries[next].StartHour);
                Debug.Log($"[counter] scheduled {scheduled:F3}, leaves {routine.Today.DepartureHours[next]:F3}, " +
                          $"route {routine.Today.RouteLengthMetres[next]:F2} m");
                yield return WalkHerOffHerStation(person);
                if (scheduled == 13f)
                {
                    GameServices.Clock.SeekTo((1d + 17d / 24d) * GameServices.Config.SecondsPerDay);
                    yield return Settle();
                }
            }
        }

        [UnityTest]
        public IEnumerator EveryVillagerAshore_IsTheirMesh_WithMeshCastAndMeshCastAshoreOn()
        {
            yield return LoadTheIsland();
            AssertTheCastIsInstalled();
            UseSwitches(meshCast: true, ashore: true);
            yield return AtNoon();

            List<IsoCharacterSprite> villagers = Villagers();
            int outOfDoors = villagers.Count(Shows);
            Assert.Greater(outOfDoors, 0,
                "harness: every villager on St Peters is indoors at noon, so nothing here would be a mesh ashore");

            List<string> problems = villagers.SelectMany(MeshProblemsOf)
                                             .Concat(DuplicateFigureIds(villagers))
                                             .Concat(PresentersNobodyAskedFor()).ToList();
            Assert.IsEmpty(problems,
                $"{problems.Count} problem(s) across {villagers.Count} villagers on St Peters with MeshCast and " +
                "MeshCastAshore ON. A villager out of doors draws as her mesh with her sprite forced off, sorted " +
                "and turned as her sprite (ADR 0044, amendment 2026-09-27):\n  " + string.Join("\n  ", problems));

            TestContext.WriteLine(
                $"{villagers.Count} villagers; {outOfDoors} out of doors drew as their meshes, " +
                $"{villagers.Count - outOfDoors} sheltered drew neither picture; facet registry: " +
                $"{IsoFacetHullRegistry.Count} hull(s), {IsoFacetHullRegistry.FigureCount} figure id(s).");
        }

        /// <summary>
        /// ⭐ <b>In every state her day uses.</b> Each of the six, brought out of doors, is held at an idling, a
        /// walking and a running speed inside her own art def's bands. Her sprite draws the gait its own sheets
        /// have at that speed (run, else walk, else idle), and her skin's state map turns that gait into her
        /// mesh's state. At each speed she draws as her mesh, sprite forced off, in exactly the state the map
        /// names. A gait her skin has no clip for draws the map's fallback, and this case names it; a state her
        /// skin does not mesh would refuse her to her sprite, and fails.
        /// </summary>
        [UnityTest]
        public IEnumerator EveryVillagerAshore_IsTheirMesh_IdlingWalkingAndRunning()
        {
            yield return LoadTheIsland();
            AssertTheCastIsInstalled();
            UseSwitches(meshCast: true, ashore: true);
            yield return AtNoon();

            List<IsoCharacterSprite> villagers = Villagers();
            // A villager the clock has standing at a station that plays its own clip (Junior digging on the flats)
            // shows that clip at any held speed, by design: standing there is the only speed her routine gives her.
            // She alone is first walked off it on her own day, so her gaits can be read; the rest stay at noon.
            List<IsoCharacterSprite> atAStationClip = villagers.Where(AtAStationClip).ToList();
            foreach (IsoCharacterSprite villager in villagers.Except(atAStationClip)) BringHerOut(villager);
            foreach (IsoCharacterSprite villager in atAStationClip)
            {
                yield return AtNoon();
                yield return WalkHerOffHerStation(villager);
                BringHerOut(villager);
            }
            var problems = new List<string>();
            var drawn = new List<string>();
            try
            {
                foreach (CharacterGait gait in new[] { CharacterGait.Idle, CharacterGait.Walk, CharacterGait.Run })
                {
                    foreach (IsoCharacterSprite villager in villagers) villager.HoldSpeed(SpeedFor(villager.Visual, gait));
                    yield return Settle();

                    foreach (IsoCharacterSprite villager in villagers)
                    {
                        List<string> mine = MeshProblemsOf(villager).ToList();
                        problems.AddRange(mine.Select(p => $"held at a {gait} speed: {p}"));
                        if (mine.Count > 0) continue;

                        CharacterSkinDef skin = villager.Visual.Skin;
                        CharacterFigurePresenter presenter = villager.GetComponent<CharacterFigurePresenter>();
                        IsoCharacterFigureRenderer figure = presenter.AshoreFigure;
                        bool resolves = CharacterSkinStateMap.Resolve(skin, villager.Stance, villager.Gait,
                                                                      out string wanted, out bool fellBack);
                        // Standing at the plain idle she may be part way through an idle fidget one-shot: her
                        // mesh then shows that fidget's clip in place of the idle, by design.
                        IdleFidgetMoment fidget = presenter.FigureLife.Fidget;
                        bool fidgeting = resolves && IdleFidgetSchedule.IsStandingIdle(wanted) && fidget.Active
                                         && fidget.Def.Kind == IdleFidgetDef.Channel.Clip
                                         && figure.DrawnStateKey == fidget.Def.ClipKey;
                        if (!resolves)
                            problems.Add($"{Who(villager)} held at a {gait} speed: her sprite draws {villager.Gait}, " +
                                         $"'{skin.Id}' resolves no state for it, and she still drew as her mesh");
                        else if (figure.DrawnStateKey != wanted && !fidgeting)
                            problems.Add($"{Who(villager)} held at a {gait} speed: her sprite draws {villager.Gait}, " +
                                         $"'{skin.Id}' maps it to '{wanted}', and her mesh shows '{figure.DrawnStateKey}'");
                        drawn.Add($"{villager.name} at a {gait} speed: sprite {villager.Gait}, mesh " +
                                  $"'{figure.DrawnStateKey}'{(fellBack ? " (the map's fallback: the skin has no clip for it)" : "")}" +
                                  $"{(fidgeting ? " (an idle fidget over '" + wanted + "')" : "")}");
                    }
                }
            }
            finally
            {
                foreach (IsoCharacterSprite villager in villagers)
                    if (villager != null) villager.ReleaseSpeed();
            }

            Assert.IsEmpty(problems,
                $"{problems.Count} problem(s) across {villagers.Count} villagers held idling, walking and running on " +
                "St Peters with both switches ON:\n  " + string.Join("\n  ", problems));
            TestContext.WriteLine(string.Join("\n", drawn));
        }

        [UnityTest]
        public IEnumerator EveryVillagerAshore_DrawsTheirSpriteExactlyAsToday_WithMeshCastAshoreOff()
        {
            yield return LoadTheIsland();
            AssertTheCastIsInstalled();
            UseSwitches(meshCast: true, ashore: true);
            yield return AtNoon();
            int figuresOn = IsoFacetHullRegistry.FigureCount;

            // OFF with the figures already built: each gives her id back and goes, and her sprite is hers.
            UseSwitches(meshCast: true, ashore: false);
            yield return Settle();

            List<IsoCharacterSprite> villagers = Villagers();
            List<string> problems = villagers.SelectMany(SpriteProblemsOf).Concat(PresentersNobodyAskedFor()).ToList();
            Assert.IsEmpty(problems,
                $"{problems.Count} problem(s) across {villagers.Count} villagers on St Peters with MeshCastAshore " +
                "OFF. Every villager draws her sprite exactly as before the amendment, with no figure and no " +
                "facet id:\n  " + string.Join("\n  ", problems));

            TestContext.WriteLine(
                $"{villagers.Count} villagers drew as their sprites; {villagers.Count(Shows)} were out of doors; " +
                $"figure ids {figuresOn} with the switch ON -> {IsoFacetHullRegistry.FigureCount} OFF.");
        }

        // ------------------------------------------------------------------ one def, two places

        [UnityTest]
        public IEnumerator TheSameSkinnedDef_IsAMeshAboard_AndAMeshAshore_InOneWorld()
        {
            yield return LoadTheIsland();
            AssertTheCastIsInstalled();
            UseSwitches(meshCast: true, ashore: true);

            IsoCharacterSprite villager = TheSharedDefVillager(out BoatOwnerDef owner, out CharacterSkinDef skin);
            BringHerOut(villager);
            MooredBoat moored = Moor(owner, OffshoreBerth);
            yield return Settle();

            AssertTheSkipperAboardIsTheirMesh(moored, owner, skin);

            List<string> problems = MeshProblemsOf(villager).ToList();
            Assert.IsEmpty(problems,
                $"'{skin.Id}' draws as a mesh aboard, and {problems.Count} problem(s) say the same def did not draw " +
                $"as a mesh on {SharedDefVillagerName} ashore, in the same world:\n  " + string.Join("\n  ", problems));
        }

        [UnityTest]
        public IEnumerator TheSameSkinnedDef_IsAMeshAboard_AndTheSpriteAshore_WithMeshCastAshoreOff()
        {
            yield return LoadTheIsland();
            AssertTheCastIsInstalled();
            UseSwitches(meshCast: true, ashore: false);

            IsoCharacterSprite villager = TheSharedDefVillager(out BoatOwnerDef owner, out CharacterSkinDef skin);
            BringHerOut(villager);
            MooredBoat moored = Moor(owner, OffshoreBerth);
            yield return Settle();

            AssertTheSkipperAboardIsTheirMesh(moored, owner, skin);

            List<string> problems = SpriteProblemsOf(villager).ToList();
            Assert.IsEmpty(problems,
                $"'{skin.Id}' draws as a mesh aboard, as MeshCast says, and {problems.Count} problem(s) say " +
                $"{SharedDefVillagerName} did not keep her sprite ashore with MeshCastAshore OFF:\n  " +
                string.Join("\n  ", problems));
        }

        // ------------------------------------------------------------------ the adder

        [UnityTest]
        public IEnumerator TheAdder_StandsAVillagerOnAwake_WithHerInteractableSwitchedOff()
        {
            RecordingService service = SwapInARecordingService();
            GameObject host = MakeHost("TestVillager", withBody: true, MakeNpc("npc.test_villager"), out Interactable talk);
            // She begins the day sheltered: her routine has switched her Interactable off, and Start would
            // never run. Awake runs on every component of an active GameObject, enabled or not.
            talk.enabled = false;
            host.SetActive(true);
            yield return null;

            Assert.IsTrue(host.TryGetComponent(out NpcFigureStand stand),
                "a villager (an NpcDef and an IsoCharacterSprite) whose Interactable is switched off was given no stand");
            Assert.AreEqual(1, host.GetComponents<NpcFigureStand>().Length, "the adder stood her twice");
            Assert.AreEqual(1, service.Asked.Count, "the stand did not ask Core for her figure exactly once");
            Assert.AreSame(host, service.Asked[0].Host, "the stand asked for a figure on another host");
            Assert.AreSame(stand, service.Asked[0].Stand, "the stand asked for a figure posed from another stand");
            Assert.AreSame(host.GetComponent<IsoCharacterSprite>(), stand.FigureCharacter,
                "the stand does not publish her own IsoCharacterSprite");
            Assert.AreEqual("npc.test_villager", stand.FigureKey, "the stand's key is not her NpcDef's id");
            Assert.IsNull(stand.FigureHull, "a villager on her own feet publishes a hull");
            Assert.IsFalse(talk.enabled,
                "the adder switched her Interactable on: whether she can be talked to is her routine's");
        }

        [UnityTest]
        public IEnumerator TheAdder_GivesAThingWithNoBody_Nothing()
        {
            RecordingService service = SwapInARecordingService();
            NpcDef letter = MakeNpc("npc.test_letter");
            letter.Kind = InteractKind.Read;
            // NedsLetter's shape: an NpcDef and no IsoCharacterSprite.
            GameObject host = MakeHost("TestLetter", withBody: false, letter, out _);
            host.SetActive(true);
            yield return null;

            Assert.IsFalse(host.TryGetComponent(out NpcFigureStand _), "a thing with no body was given a stand");
            Assert.IsEmpty(service.Asked, "a thing with no body asked Core for a figure");
        }

        [UnityTest]
        public IEnumerator TheAdder_LeavesAHostThatAlreadyCarriesAFigure_Alone()
        {
            RecordingService service = SwapInARecordingService();
            GameObject host = MakeHost("TestFigured", withBody: true, MakeNpc("npc.test_figured"), out _);
            host.AddComponent<HeldFigure>();
            host.SetActive(true);
            yield return null;

            Assert.IsFalse(host.TryGetComponent(out NpcFigureStand _), "a host that already carries a figure was given a stand");
            Assert.IsEmpty(service.Asked, "a host that already carries a figure asked Core for another");
            Assert.AreEqual(1, host.GetComponents<ICharacterFigure>().Length, "the host carries a second figure");
        }

        // ------------------------------------------------------------------ the harness

        private IEnumerator LoadTheIsland()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return HiddenHarbours.Tests.Support.SceneSettle.Load(SceneName, LoadSceneMode.Single);
            for (int i = 0; i < 4; i++) yield return null;
            LogAssert.ignoreFailingMessages = false;
        }

        private static IEnumerator Settle()
        {
            for (int i = 0; i < SettleFrames; i++) yield return null;
        }

        /// <summary>Noon on the second day, the plates' hour. A villager still indoors is asserted as
        /// sheltered.</summary>
        private static IEnumerator AtNoon()
        {
            Assert.IsNotNull(GameServices.Clock, "harness: St Peters loaded and published no clock");
            double spd = GameServices.Config.SecondsPerDay;
            GameServices.Clock.SeekTo((1d + NoonHour / 24d) * spd);
            // The routines decide by real time, not by frames: let their shelter check run before the frames settle.
            yield return new WaitForSecondsRealtime(VillagerRoutine.ShelterCheckSeconds * ShelterChecksToWait);
            yield return Settle();
        }

        /// <summary>The island must be running Art's figure service and publish a config, or every claim
        /// below would be about a figure nobody could have asked for.</summary>
        private static void AssertTheCastIsInstalled()
        {
            Assert.IsNotNull(GameServices.Config, "harness: St Peters loaded and published no GameConfig");
            Assert.IsInstanceOf<CharacterFigurePresentationService>(CharacterFigurePresentation.Service,
                "harness: Art's figure service is not registered on the loaded island, so no stand could ask for a figure");
        }

        /// <summary>The switches, on a runtime copy of the loaded config. The asset is never written.</summary>
        private void UseSwitches(bool meshCast, bool ashore)
        {
            GameConfig copy = Object.Instantiate(GameServices.Config);
            copy.name = $"(test: MeshCast {meshCast}, MeshCastAshore {ashore})";
            copy.MeshCast = meshCast;
            copy.MeshCastAshore = ashore;
            _spawned.Add(copy);
            GameServices.Config = copy;
        }

        private static List<IsoCharacterSprite> Villagers()
        {
            var routines = Object.FindObjectsByType<VillagerRoutine>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var villagers = new List<IsoCharacterSprite>();
            foreach (VillagerRoutine routine in routines.OrderBy(r => r.name, System.StringComparer.Ordinal))
            {
                var iso = routine.GetComponent<IsoCharacterSprite>();
                Assert.IsNotNull(iso, $"harness: villager '{routine.name}' has no IsoCharacterSprite beside their routine");
                villagers.Add(iso);
            }
            Assert.GreaterOrEqual(villagers.Count, VillagersOnTheIsland,
                $"harness: St Peters stands {villagers.Count} villagers ([{string.Join(", ", villagers.Select(v => v.name))}])");
            return villagers;
        }

        private static bool Shows(IsoCharacterSprite villager)
        {
            var sprite = villager.GetComponent<SpriteRenderer>();
            return sprite != null && sprite.enabled && villager.gameObject.activeInHierarchy;
        }

        private static string Who(IsoCharacterSprite villager) =>
            $"'{villager.name}' ({(villager.Visual != null ? villager.Visual.name : "no def")})";

        /// <summary>
        /// Everything that would make a villager draw other than as her mesh with both switches on, by name:
        /// out of doors, the mesh with her sprite forced off (never disabled), her overlay sorted exactly as
        /// her sprite and her figure turned as her sprite faces; sheltered, neither picture, and her figure
        /// hidden.
        /// </summary>
        private static IEnumerable<string> MeshProblemsOf(IsoCharacterSprite villager)
        {
            string who = Who(villager);
            var sprite = villager.GetComponent<SpriteRenderer>();
            if (sprite == null)
            {
                yield return $"{who}: has no SpriteRenderer";
                yield break;
            }
            CharacterSkinDef skin = villager.Visual != null ? villager.Visual.Skin : null;
            if (skin == null)
            {
                yield return $"{who}: her art def links no CharacterSkinDef, so she can only ever be a sprite";
                yield break;
            }
            if (!villager.TryGetComponent(out NpcFigureStand stand))
            {
                yield return $"{who}: was given no NpcFigureStand";
                yield break;
            }
            var presenter = villager.GetComponent<CharacterFigurePresenter>();
            if (presenter == null)
            {
                yield return $"{who}: wears '{skin.Id}' and was given no figure presenter";
                yield break;
            }
            if (!ReferenceEquals(presenter.Stand, stand))
                yield return $"{who}: her presenter is not posed from her own stand";

            IsoCharacterFigureRenderer figure = presenter.AshoreFigure;
            if (!Shows(villager))
            {
                if (presenter.WhyNot != CharacterFigurePresenter.Refusal.SpriteDisabled)
                    yield return $"{who}: sheltered, and her presenter says '{presenter.NotDrawingReason}'";
                if (sprite.forceRenderingOff)
                    yield return $"{who}: sheltered, with her sprite forced off as well";
                if (figure != null && figure.Visible)
                    yield return $"{who}: sheltered, and her figure is still visible";
                yield break;
            }

            if (presenter.WhyNot != CharacterFigurePresenter.Refusal.None)
            {
                yield return $"{who}: out of doors and not drawing as her mesh: {presenter.NotDrawingReason}";
                yield break;
            }
            if (figure == null || !figure.IsAshore || !figure.Visible)
                yield return $"{who}: drawing, and her ashore figure is " +
                             (figure == null ? "missing" : !figure.IsAshore ? "holding no facet id" : "hidden");
            if (!sprite.forceRenderingOff)
                yield return $"{who}: draws her mesh and her sprite both";
            if (figure != null && figure.AshoreOverlay != null &&
                (figure.AshoreOverlay.sortingLayerID != sprite.sortingLayerID ||
                 figure.AshoreOverlay.sortingOrder != sprite.sortingOrder))
                yield return $"{who}: her overlay sorts at layer {figure.AshoreOverlay.sortingLayerID}, order " +
                             $"{figure.AshoreOverlay.sortingOrder}; her sprite at layer {sprite.sortingLayerID}, order " +
                             $"{sprite.sortingOrder}";
            float heading = villager.HeadingDegrees;
            float yaw = skin.AzimuthCounterClockwise ? -heading : heading;
            if (Mathf.Abs(Mathf.DeltaAngle(yaw, presenter.AshoreYawDegrees)) > YawToleranceDegrees)
                yield return $"{who}: her figure is turned {presenter.AshoreYawDegrees:0.00}°, and her sprite's " +
                             $"heading {heading:0.00}° asks for {yaw:0.00}°";
        }

        /// <summary>Everything that would make a villager draw other than as today's sprite, by name.</summary>
        private static IEnumerable<string> SpriteProblemsOf(IsoCharacterSprite villager)
        {
            string who = Who(villager);

            if (villager.GetComponentsInChildren<IsoCharacterFigureRenderer>(true).Length > 0)
                yield return $"{who}: carries a figure renderer, so a figure is built or a facet id is held";
            if (villager.GetComponentsInChildren<Transform>(true).Any(t =>
                    t.name == CharacterFigurePresenter.AshoreFigureObjectName ||
                    t.name == CharacterFigurePresenter.FigureObjectName))
                yield return $"{who}: has a figure object";
            var presenter = villager.GetComponent<CharacterFigurePresenter>();
            if (presenter != null && presenter.WhyNot != CharacterFigurePresenter.Refusal.SwitchOff)
                yield return $"{who}: her presenter says '{presenter.NotDrawingReason ?? "drawing"}', not that " +
                             "a switch is off";

            var sprite = villager.GetComponent<SpriteRenderer>();
            if (sprite == null)
            {
                yield return $"{who}: has no SpriteRenderer";
                yield break;
            }
            if (sprite.forceRenderingOff)
                yield return $"{who}: the sprite is forced off, so they draw as nothing";
            if (Shows(villager) && sprite.sprite == null)
                yield return $"{who}: out of doors with an empty sprite";
        }

        /// <summary>Two villagers drawn under one facet id would be read as one figure by the pass.</summary>
        private static IEnumerable<string> DuplicateFigureIds(List<IsoCharacterSprite> villagers) =>
            villagers.Select(v => (v, p: v.GetComponent<CharacterFigurePresenter>()))
                     .Where(x => x.p != null && x.p.AshoreFigure != null && x.p.AshoreFigure.IsAshore)
                     .GroupBy(x => x.p.AshoreFigure.FigureId)
                     .Where(g => g.Count() > 1)
                     .Select(g => $"facet id {g.Key} is held by {string.Join(" and ", g.Select(x => Who(x.v)))}");

        /// <summary>A moored boat's skipper and a villager's stand are the only two that ask for a figure. A
        /// presenter anywhere else on the island is a figure nobody should have asked for.</summary>
        private static IEnumerable<string> PresentersNobodyAskedFor() =>
            Object.FindObjectsByType<CharacterFigurePresenter>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(p => p.GetComponentInParent<MooredBoat>(true) == null && !p.TryGetComponent(out NpcFigureStand _))
                .Select(p => $"a figure presenter on '{PathOf(p.transform)}', which is neither aboard a moored boat " +
                             "nor a villager's");

        private static string PathOf(Transform t) =>
            t.parent == null ? t.name : $"{PathOf(t.parent)}/{t.name}";

        /// <summary>Junior as the scene places him, and his own art def's skin, with that SAME def put aboard a
        /// clone of Ross MacDonald's committed boat as its skipper: one skinned def in two places in one world.
        /// The committed owner asset is never written; only its clone names Junior's def.</summary>
        private IsoCharacterSprite TheSharedDefVillager(out BoatOwnerDef owner, out CharacterSkinDef skin)
        {
            IsoCharacterSprite villager = Villagers().SingleOrDefault(v => v.name == SharedDefVillagerName);
            Assert.IsNotNull(villager, $"harness: St Peters has no villager named '{SharedDefVillagerName}'");
            CharacterVisualDef sharedDef = villager.Visual;
            Assert.IsNotNull(sharedDef, $"harness: {SharedDefVillagerName} wears no art def");

            BoatOwnerDef committedOwner = Load<BoatOwnerDef>(SkipperOwnerPath);
            Assert.IsNotNull(committedOwner.Skipper, $"harness: {SkipperOwnerPath} names no skipper, so no one is aboard");
            Assert.Greater(committedOwner.AboardCount(), 0, $"harness: '{committedOwner.Id}' has no room aboard");

            skin = sharedDef.Skin;
            Assert.IsNotNull(skin, $"harness: '{sharedDef.name}' links no CharacterSkinDef");
            Assert.IsTrue(skin.IsUsable(), $"harness: '{skin.Id}' is not usable, so no figure could be built from it");
            Assert.IsTrue(skin.DrawsAsMesh(CharacterSkinStateMap.Idle),
                $"harness: '{skin.Id}' does not switch on '{CharacterSkinStateMap.Idle}'");

            // A clone of the owner, so the committed asset is never written; its skipper is the villager's own def.
            owner = Object.Instantiate(committedOwner);
            owner.name = committedOwner.name;
            owner.Skipper = sharedDef;
            Assert.AreSame(villager.Visual, owner.Skipper, "harness: the clone does not carry the villager's own def aboard");
            _spawned.Add(owner);
            return villager;
        }

        /// <summary>Out on her own feet whatever the hour: her routine is switched off, and its OnDisable
        /// hands her renderer back visible (<c>VillagerRoutinePlayTests.DisablingHerHandsTheRendererBackVISIBLE</c>).</summary>
        private static void BringHerOut(IsoCharacterSprite villager)
        {
            var routine = villager.GetComponent<VillagerRoutine>();
            Assert.IsNotNull(routine, $"harness: '{villager.name}' has no VillagerRoutine");
            routine.enabled = false;
            Assert.IsTrue(Shows(villager), $"harness: '{villager.name}' is still hidden with her routine switched off");
        }

        /// <summary>Whether her stand has her at a station playing its own clip (a standing, seated or keeper's
        /// turn, or a beach outing's work) rather than the clip her gait maps to.</summary>
        private static bool AtAStationClip(IsoCharacterSprite villager)
        {
            // Work that plays a clip now and then, with rests between: whether it plays one this instant is the moment's
            // luck, and a villager taken for a plain stander in a rest would show the next clip at every held speed.
            if (villager.TryGetComponent(out VillagerRoutine routine) && routine.Today != null && !routine.Pose.Walking
                && routine.Pose.BlockIndex >= 0
                && routine.Pose.Shelter is (RoutineShelter.Outdoors or RoutineShelter.InsideDestination)
                && routine.Today.DoingAt(routine.Pose.BlockIndex) is NpcStandingActivityDef { Rotation: not null }
                    or NpcBarKeeperActivityDef or NpcChoreographyActivityDef) return true;
            if (!villager.TryGetComponent(out NpcFigureStand stand)) return false;
            if (stand.TryGetFigureWork(out string work, out _) && !string.IsNullOrEmpty(work)) return true;
            return stand.TryGetFigureBeat(out string beat, out _, out _, out _) && !string.IsNullOrEmpty(beat);
        }

        /// <summary>The clock moved, with her routine still on, to <see cref="WalkedOffHours"/> past the moment her
        /// routine sets her walking off the station she stands at: her own departure, jitter and all.</summary>
        private static IEnumerator WalkHerOffHerStation(IsoCharacterSprite villager)
        {
            var routine = villager.GetComponent<VillagerRoutine>();
            Assert.IsNotNull(routine, $"harness: '{villager.name}' has no VillagerRoutine");
            RoutinePlan plan = routine.Today;
            int block = routine.Pose.BlockIndex;
            Assert.IsTrue(plan != null && block >= 0, $"harness: '{villager.name}' has no day to walk off her station by");
            int next = (block + 1) % plan.BlockCount;
            Assert.Greater(plan.RouteLengthMetres[next], 0f,
                $"harness: '{villager.name}' does not walk off her station at {plan.DepartureHours[next]:0.00} h");
            double spd = GameServices.Config.SecondsPerDay;
            float walkHours = plan.RouteLengthMetres[next] / plan.WalkSpeedMetresPerSecond / (float)(spd / 24d);
            float leave = plan.DepartureHours[next] + Mathf.Min(WalkedOffHours, walkHours * 0.5f);
            Assert.Greater(leave, GameServices.Clock.HourOfDay,
                $"harness: '{villager.name}' leaves her station after midnight, on another day's plan");

            GameServices.Clock.SeekTo((1d + leave / 24d) * spd);
            bool held = GameServices.Clock.IsHeld;
            GameServices.Clock.IsHeld = true;   // a walk of a metre is over before the checks below have run
            yield return new WaitForSecondsRealtime(VillagerRoutine.ShelterCheckSeconds * ShelterChecksToWait);
            yield return Settle();
            GameServices.Clock.IsHeld = held;

            Assert.IsTrue(routine.Pose.Walking && routine.Pose.BlockIndex == next,
                $"harness: '{villager.name}' is not on her way off her station at {GameServices.Clock.HourOfDay:0.000} h");
            Assert.IsFalse(AtAStationClip(villager),
                $"'{villager.name}' walks off her station at {GameServices.Clock.HourOfDay:0.000} h and still shows its clip");
        }

        /// <summary>A speed inside the band her art def draws <paramref name="gait"/> for
        /// (<see cref="IsoCharacterMath.GaitFor"/>): standing, halfway through the walking band, and half as fast
        /// again as the running threshold.</summary>
        private static float SpeedFor(CharacterVisualDef visual, CharacterGait gait)
        {
            float walk = Mathf.Max(0f, visual.WalkSpeedThreshold);
            float run = Mathf.Max(walk, visual.RunSpeedThreshold);
            Assert.Greater(walk, 0f, $"harness: '{visual.name}' walks from a standstill, so she has no idle speed");
            switch (gait)
            {
                case CharacterGait.Walk: return run > walk ? (walk + run) * WalkBandMiddle : walk;
                case CharacterGait.Run: return Mathf.Max(run, walk) * RunPastThreshold;
                default: return 0f;
            }
        }

        private static void AssertTheSkipperAboardIsTheirMesh(MooredBoat moored, BoatOwnerDef owner, CharacterSkinDef skin)
        {
            Assert.IsTrue(moored.IsPresented, $"harness: '{owner.Id}' drew no hull at all");
            IsoCharacterSprite[] aboard = moored.GetComponentsInChildren<IsoCharacterSprite>(true);
            Assert.AreEqual(1, aboard.Length, $"harness: '{owner.Id}' stands {aboard.Length} characters, not one skipper");
            IsoCharacterSprite skipper = aboard[0];
            Assert.AreSame(owner.Skipper, skipper.Visual, "harness: the skipper aboard does not wear the owner's def");
            var presenter = skipper.GetComponent<CharacterFigurePresenter>();
            Assert.IsNotNull(presenter, $"'{owner.Id}''s skipper wears '{skin.Id}' and was given no figure presenter");
            Assert.AreEqual(CharacterFigurePresenter.Refusal.None, presenter.WhyNot,
                $"the skipper aboard is not drawing as their mesh on St Peters: {presenter.NotDrawingReason}");
            Assert.IsNotNull(presenter.Figure, "the skipper aboard draws, and has no aboard figure");
            Assert.IsNull(presenter.AshoreFigure, "the skipper aboard carries an ashore figure");
            Assert.IsTrue(skipper.GetComponent<SpriteRenderer>().forceRenderingOff,
                "the skipper aboard draws the mesh and the sprite both");
        }

        private static T Load<T>(string path) where T : Object
        {
#if UNITY_EDITOR
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.IsNotNull(asset, $"harness: no {typeof(T).Name} at {path}");
            return asset;
#else
            Assert.Ignore("Needs the AssetDatabase: this loads the REAL committed defs, not a mirror.");
            return null;
#endif
        }

        private MooredBoat Moor(BoatOwnerDef owner, Vector2 at)
        {
            var go = new GameObject($"Moored_{owner.Id}");
            go.SetActive(false);
            _spawned.Add(go);
            go.transform.position = new Vector3(at.x, at.y, 0f);
            var moored = go.AddComponent<MooredBoat>();
            moored.Configure(owner, SkipperHeadingDegrees);
            go.SetActive(true);
            return moored;
        }

        // ------------------------------------------------------------------ the adder's harness

        private RecordingService SwapInARecordingService()
        {
            var service = new RecordingService();
            if (!_serviceSwapped) _serviceBefore = CharacterFigurePresentation.Service;
            _serviceSwapped = true;
            CharacterFigurePresentation.Service = service;
            return service;
        }

        private NpcDef MakeNpc(string id)
        {
            var npc = ScriptableObject.CreateInstance<NpcDef>();
            npc.name = id;
            npc.Id = id;
            _spawned.Add(npc);
            return npc;
        }

        /// <summary>A host built INACTIVE, so nothing wakes until the test activates it.</summary>
        private GameObject MakeHost(string name, bool withBody, NpcDef npc, out Interactable talk)
        {
            var go = new GameObject(name);
            go.SetActive(false);
            _spawned.Add(go);
            if (withBody) go.AddComponent<IsoCharacterSprite>();   // its [RequireComponent] brings the SpriteRenderer
            talk = go.AddComponent<Interactable>();
            talk.Configure(npc);
            return go;
        }

        private sealed class RecordingService : ICharacterFigurePresentationService
        {
            public readonly List<(GameObject Host, ICharacterFigureStand Stand)> Asked = new();

            public ICharacterFigure Attach(GameObject host, ICharacterFigureStand stand)
            {
                Asked.Add((host, stand));
                return null;
            }
        }

        /// <summary>A figure somebody else already put on the host.</summary>
        private sealed class HeldFigure : MonoBehaviour, ICharacterFigure
        {
            public bool DrawsInsteadOfSprite => false;
            public void PoseFigure(ICharacterFigureStand stand, bool aboard) { }
        }
    }
}
