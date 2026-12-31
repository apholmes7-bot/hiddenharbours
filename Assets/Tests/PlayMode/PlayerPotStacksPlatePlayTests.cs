using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.App;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;
using HiddenHarbours.Player;
using HiddenHarbours.Vehicles;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// Plates of the player's own pot stacks at St Peters, driven through his real hands
    /// (<see cref="PotStackHands"/> on his <see cref="CarryHands"/>): he takes a pot off a stack into both arms and
    /// stacks it on his deck (empty, half, full), and builds a wharf stack pot by pot. The deck is a pot boat's
    /// (the Northumberland at Monique's berth, standing in for a boat of his own: his dory has no pot stowage);
    /// its load ledger weighs every pot he stacks, so she sits lower as he loads. GPU only; CI skips it.
    /// </summary>
    public sealed class PlayerPotStacksPlatePlayTests
    {
        private const string PlateDir = "player-pot-stacks";
        private const string Traps = "Assets/_Project/Data/Traps/";
        private const string Lobster = "trap.lobster";

        private WharfNightStage _stage;
        private bool _npcAutoWas, _autoWas;
        private PlayerPotStacksDef _def;

        private ISaveService _saveWas;
        private bool _swappedSave;

        /// <summary>An in-memory save for one plate: nothing is ever written.</summary>
        private sealed class PlateSave : ISaveService
        {
            public PlateSave(SaveData data) { Current = data; }
            public SaveData Current { get; }
            public bool GetFlag(string key) => false;
            public void SetFlag(string key, bool value) { }
            public void Save() { }
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            // A headless skip happens before Stage saves either AutoBind flag or owns a session.
            if (_stage == null) yield break;
            if (_swappedSave)
            {
                GameServices.Save = _saveWas;
                _swappedSave = false;
            }
            PlayerPotStacks.State.Seed(null);
            PlayerPotStacksRuntime.End();
            if (_def != null) Object.Destroy(_def);
            yield return _stage.TearDown();
            _stage = null;
            NpcPotBoats.AutoBind = _npcAutoWas;
            PlayerPotStacksRuntime.AutoBind = _autoWas;
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator HeLoadsHisDeckPotByPot_EmptyHalfFull_AndSheSitsLower()
        {
            yield return Stage();
            PotStackHands hands = Hands();
            MooredBoat hull = Hull();
            PlayerDeckPotStack deck = MountDeck(hull);
            var source = new Loft(200);
            PlayerPotStacks.State.Seed(new[] { new PotStackRecord(source.SpotId, Lobster, 200) });
            var ledger = hull.GetComponent<BoatLoadAboard>();
            Assert.IsNotNull(ledger, "her load ledger");
            int cap = deck.Capacity;
            Assert.Greater(cap, 0);
            Vector2 at = (Vector2)hull.transform.position + new Vector2(0f, 1.2f);
            foreach (int target in new[] { 0, cap / 2, cap })
            {
                while (deck.PotsAboard < target)
                {
                    Assert.AreEqual(PotStackRefusal.None, hands.TryTakeOne(source), "a pot into his arms");
                    Assert.IsNotNull(hands.Carried, "carried");
                    Assert.IsTrue(HandSlots.NeedsBothHands(hands.Carried), "in both hands");
                    Assert.AreEqual(PotStackRefusal.None, hands.TryStackHeld(deck), $"pot {deck.PotsAboard + 1} aboard");
                }
                yield return null;
                yield return null;
                BoatLoadEffect e = ledger.Resolve();
                Debug.Log($"[{PlateDir}] deck {target}/{cap}: load {e.LoadKg:0} kg, speed x{e.SpeedFactor:0.000}, sink {e.SinkMeters:0.000} m");
                Assert.AreEqual(target, deck.PotsAboard);
                Assert.AreEqual(target * Trap().MassKg, e.LoadKg, 1e-2f, "every pot aboard weighs");
                yield return Frame(at);
                SaveCrop($"deck-{(target == 0 ? "0-empty" : target == cap ? "2-full" : "1-half")}.png", _stage.Capture(), at, 14f, 9f);
            }
            Assert.AreEqual(PotStackRefusal.None, hands.TryTakeOne(source));
            Assert.AreEqual(PotStackRefusal.SpotFull, hands.TryStackHeld(deck), "a full deck takes no more");
            Assert.AreEqual(PotStackRefusal.None, hands.TryStackHeld(source), "back where it came from");
            Assert.AreEqual(PotStackRefusal.None, hands.TryTakeOne(deck), "and he can take one back off his deck");
            Assert.AreEqual(cap - 1, deck.PotsAboard);
            Assert.AreEqual((cap - 1) * Trap().MassKg, ledger.Resolve().LoadKg, 1e-2f, "lighter by one pot");
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator HeBuildsAWharfStack_PotByPot()
        {
            yield return Stage();
            PotStackHands hands = Hands();
            Assert.IsNotEmpty(_def.WharfSpots, "his wharf spot is in the data");
            WharfPotStackSpotEntry entry = _def.WharfSpots[0];
            WharfPotStackSpot wharf = PlayerPotStacksRuntime.SpawnWharf(entry, NpcPotStacks.Pot, default);
            var view = wharf.GetComponent<PlayerPotStackPresenter>();
            Assert.AreEqual(40, wharf.Capacity, "his spot holds 40");
            Assert.AreEqual(40, PlayerPotStacks.WharfCapacity(entry), "the data's count agrees with the spot's");

            // A save held in memory for this plate only (never written anywhere): he owns 45 lobster pots, all in
            // the locker, none set and none stacked. The top licence tier, so the 40-pot spot fills under the cap.
            SaveData save = SaveMigration.NewGame();
            save.PotStock ??= new List<PotStock>();
            save.PotStock.RemoveAll(p => p.TrapDefId == Lobster);
            save.PotStock.Add(new PotStock(Lobster, 45));
            _saveWas = GameServices.Save;
            _swappedSave = true;
            GameServices.Save = new PlateSave(save);
            _def.LicenceTier = _def.LicenceTierPots.Length - 1;
            Assert.AreEqual(45, PlayerPotStacks.Unplaced(save, Lobster), "45 in the locker, none stacked");

            // He stands at his spot with his hands free: the one thing offered is to bring a pot out of the locker.
            hands.transform.position = wharf.WorldPosition;
            Assert.AreEqual(PotStackHands.BringOutLabel, hands.VerbLabel, "at an empty spot: bring a pot out");
            Assert.IsTrue(hands.IsAvailable);
            hands.Interact(default(InteractActor));
            Assert.AreEqual(1, PlayerPotStacks.State.CountAt(wharf.SpotId), "one press, one pot out of the locker");
            Assert.AreEqual(2, hands.ActionCount, "with a pot on the stack he can also take one");

            Vector2 at = wharf.WorldPosition + new Vector2(0f, 0.6f);
            int frame = 0;
            foreach (int target in new[] { 3, 17, 40 })
            {
                while (PlayerPotStacks.State.CountAt(wharf.SpotId) < target)
                    Assert.AreEqual(PotStackRefusal.None, hands.TryBringOut(wharf), "bring a pot out");
                hands.transform.position = wharf.WorldPosition + new Vector2(0.4f, -1.3f);
                yield return null;
                yield return null;
                Assert.AreEqual(target, view.Shown, "drawn as counted");
                Debug.Log($"[{PlateDir}] wharf {target}/{wharf.Capacity} brought out of the locker, {PlayerPotStacks.Unplaced(save, Lobster)} left in it");
                yield return Frame(at);
                SaveCrop($"wharf-{frame++}-{target}.png", _stage.Capture(), at, 12f, 7f);
            }
            Assert.AreEqual(PotStackRefusal.SpotFull, hands.TryBringOut(wharf), "a full spot takes no more");
            Assert.AreEqual(5, PlayerPotStacks.Unplaced(save, Lobster), "the other five stay in the locker");
            Assert.AreEqual(PotStackRefusal.None, hands.TryTakeOne(wharf), "and he can take one off");
            Assert.AreEqual(39, PlayerPotStacks.State.CountAt(wharf.SpotId));

            // The pot in his arms is drawn with the trap mesh, between both hands, and turns with him.
            var iso = hands.GetComponentInChildren<IsoCharacterSprite>();
            Assert.IsNotNull(iso, "his drawn body");
            CarriableTrap pot = hands.Carried;
            Assert.IsNotNull(pot);
            Assert.IsTrue(pot.HasMesh, "drawn with the trap mesh, not the flat sprite");
            Assert.AreEqual(2, ((IHandsNeeded)pot).HandsNeeded);
            // It lies as it lay until both hands have it; the turning is for a pot in his arms.
            var arms = hands.GetComponent<CarryHands>();
            yield return null;
            yield return null;
            GameServices.Clock.SeekTo(GameServices.Clock.TotalSeconds + 5.0);   // the stage holds the clock he lifts by
            yield return null;
            yield return null;
            Assert.IsFalse(arms.TwoHandLoadResting, "he has lifted it");
            hands.transform.position = wharf.WorldPosition + new Vector2(1.2f, -2.2f);
            Vector2 me = hands.transform.position;
            foreach (Facing f in new[] { Facing.Down, Facing.Right, Facing.Up, Facing.Left })
            {
                iso.HoldHeading(f == Facing.Up ? 0f : f == Facing.Right ? 90f : f == Facing.Down ? 180f : 270f);
                for (int i = 0; i < 4; i++) yield return null;
                bool across = f == Facing.Down || f == Facing.Up;
                Vector2 rel = (Vector2)pot.transform.position - me;
                Debug.Log($"[{PlateDir}] carried, facing {f}: shown facing {pot.LastFacing}, pot at {rel.x:0.00},{rel.y:0.00} m from his feet, across {pot.ShowsAcross}");
                Assert.AreEqual(across, pot.ShowsAcross, $"facing {f} (shown facing {pot.LastFacing}): the pot's length {(across ? "across his chest" : "along his body")}");
                yield return Frame(me + new Vector2(0f, 0.8f));
                SaveCrop($"carry-{(int)f}-{f}.png", _stage.Capture(), me + new Vector2(0f, 0.8f), 4f, 4f);
            }
            iso.ReleaseHeading();
        }

        /// <summary>
        /// <b>His wharf spot at St Peters, a dry run.</b> Spots are run-time data, never scene objects: this lists what
        /// the runtime would make for the shipped entry (one spot object and the block it draws), checks the block is
        /// on the wharf planks, clear of where he comes ashore, of Monique's whole string and her ladder, of every
        /// fisher's landing walk and of anything standing on the wharf, then builds it full and plates it. When the
        /// shipped data has no St Peters spot yet, it scans the wharf and plates the best clear candidate instead
        /// (the proposal), logging the runners-up.
        /// </summary>
        [UnityTest, Timeout(1800000)]
        public IEnumerator StPeters_HisWharfSpot_DryRun()
        {
            yield return Stage();
            Vector2 arrival = Arrival();
            NpcPotDayDef[] fishers = FishersHere();
            var theirs = new List<Rect>();
            var walks = new List<Vector2[]>();
            foreach (NpcPotDayDef f in fishers)
            {
                if (!f.ShoreStack.NoStack) theirs.Add(Block(f));
                if (f.LandingRoute != null && f.LandingRoute.Length > 0) walks.Add(f.LandingRoute);
                Debug.Log($"[{PlateDir}] fisher here: {f.Id}, block {(f.ShoreStack.NoStack ? "none" : Describe(Block(f)))}");
            }
            Vector2 dory = HisBoatAt();
            var feet = new List<Rect>();
            foreach (Renderer r in Object.FindObjectsByType<Renderer>())
            {
                if (IgnoredHere(r.transform) || r is ParticleSystemRenderer || !r.enabled) continue;
                Bounds b = r.bounds;
                if (b.size.x > 10f || b.size.y > 10f) continue;
                feet.Add(Rect.MinMaxRect(b.min.x, b.min.y, b.max.x, b.min.y + Mathf.Min(0.4f, b.size.y)));
            }
            foreach (ParkedVehicle v in Object.FindObjectsByType<ParkedVehicle>()) feet.Add(VehicleFoot(v));
            foreach (ParkedTrailer v in Object.FindObjectsByType<ParkedTrailer>()) feet.Add(VehicleFoot(v));

            WharfPotStackSpotEntry entry = default;
            bool shipped = false;
            foreach (WharfPotStackSpotEntry e in _def.WharfSpots)
                if (e.SceneName == "StPeters") { entry = e; shipped = true; }
            if (!shipped)
            {
                var found = new List<(float score, WharfPotStackSpotEntry e, Rect b)>();
                var layouts = new[] { (Vector2.left, 8, 1), (Vector2.right, 8, 1), (Vector2.left, 4, 2), (Vector2.right, 4, 2) };
                for (float x = 185f; x <= 230f; x += 0.25f)
                    for (float y = 0f; y <= 12f; y += 0.25f)
                        foreach ((Vector2 run, int per, int rows) in layouts)
                        {
                            var e = new WharfPotStackSpotEntry
                            {
                                SpotId = "spot.stp_wharf_player", SceneName = "StPeters", Corner = new Vector2(x, y),
                                RowRunsToward = run, RowsStepToward = Vector2.up, StacksPerRow = per, Rows = rows, ReachMeters = 2.5f,
                            };
                            Rect b = BlockOf(e);
                            if (Why(b, arrival, theirs, walks, feet) != null) continue;
                            found.Add((Vector2.Distance(b.center, dory), e, b));
                        }
                Assert.IsNotEmpty(found, "no clear spot for his stack anywhere on the St Peters wharf");
                found.Sort((a, b) => a.score.CompareTo(b.score));
                for (int i = 0; i < Mathf.Min(8, found.Count); i++)
                    Debug.Log($"[{PlateDir}] candidate {i}: corner {found[i].e.Corner.x:0.00},{found[i].e.Corner.y:0.00} run {found[i].e.RowRunsToward} " +
                              $"{found[i].e.StacksPerRow}x{found[i].e.Rows}, block {Describe(found[i].b)}, {found[i].score:0.0} m from his boat");
                entry = found[0].e;
            }

            Rect block = BlockOf(entry);
            string why = Why(block, arrival, theirs, walks, feet);
            Assert.IsNull(why, $"{entry.SpotId}: {why}");
            int capacity = PlayerPotStacks.WharfCapacity(entry);
            Debug.Log($"[{PlateDir}] DRY RUN ({(shipped ? "shipped entry" : "proposed, not in the data yet")}): would make 1 object " +
                      $"'PlayerPotStackSpot_{entry.SpotId}' in scene {entry.SceneName} (run-time only, no scene edit): corner " +
                      $"{entry.Corner.x:0.00},{entry.Corner.y:0.00}, rows run {entry.RowRunsToward}, step {entry.RowsStepToward}, " +
                      $"{entry.StacksPerRow} stacks x {entry.Rows} rows x {PlayerPotStacks.ShoreTiers} high = {capacity} pots, block " +
                      $"{Describe(block)}, reach {entry.ReachMeters:0.0} m; {Vector2.Distance(block.center, arrival):0.0} m from where he " +
                      $"comes ashore, {Vector2.Distance(block.center, dory):0.0} m from his boat");

            WharfPotStackSpot wharf = PlayerPotStacksRuntime.SpawnWharf(entry, NpcPotStacks.Pot, default);
            PlayerPotStacks.State.Seed(null);
            Assert.AreEqual(capacity, PlayerPotStacks.State.AddDirect(entry.SpotId, Lobster, capacity, capacity), "built full");
            PlayerPotStacks.NotifyChanged();
            yield return null;
            yield return null;
            Assert.AreEqual(capacity, wharf.GetComponent<PlayerPotStackPresenter>().Shown);
            // The extended wharf puts the stack outside a crop centred halfway to the arrival.
            Vector2 at = block.center;
            yield return Frame(at);
            SaveCrop("stp-his-wharf-spot.png", _stage.Capture(), at, 16f, 9f);
        }

        /// <summary>Null when <paramref name="b"/> is a fit spot for his stack, else why not.</summary>
        private static string Why(Rect b, Vector2 arrival, List<Rect> theirs, List<Vector2[]> walks, List<Rect> feet)
        {
            const float aisle = 0.8f;
            if (Distance(b, arrival) < 1.5f) return "too near where he comes ashore";
            foreach (Rect t in theirs)
                if (Rect.MinMaxRect(t.xMin - aisle, t.yMin - aisle, t.xMax + aisle, t.yMax + aisle).Overlaps(b)) return "crowds another fisher's stack";
            foreach (Vector2[] w in walks)
            {
                if (Distance(b, w[0]) < aisle) return "crowds a ladder";
                for (int i = 0; i + 1 < w.Length; i++)
                    if (SegmentNear(b, w[i], w[i + 1], aisle)) return "on a fisher's landing walk";
            }
            Rect inner = Rect.MinMaxRect(b.xMin + 0.03f, b.yMin + 0.03f, b.xMax - 0.03f, b.yMax - 0.03f);
            foreach (Collider2D c in Physics2D.OverlapBoxAll(inner.center, inner.size, 0f))
                if (!c.isTrigger && !IgnoredHere(c.transform)) return "on " + c.name;
            foreach (Rect f in feet) if (f.Overlaps(inner)) return "on something standing on the wharf";
            for (int i = 0; i <= 2; i++)
                for (int j = 0; j <= 2; j++)
                {
                    var p = new Vector2(Mathf.Lerp(b.xMin + 0.02f, b.xMax - 0.02f, i / 2f), Mathf.Lerp(b.yMin + 0.02f, b.yMax - 0.02f, j / 2f));
                    if (!StandableSurfaces.TryGetDeckElevationNow(p, out _)) return "off the wharf planks";
                }
            return null;
        }

        private static bool SegmentNear(Rect b, Vector2 a, Vector2 c, float clear)
        {
            for (int k = 0; k <= 20; k++)
                if (Distance(b, Vector2.Lerp(a, c, k / 20f)) < clear) return true;
            return false;
        }

        private static float Distance(Rect r, Vector2 p)
        {
            float dx = Mathf.Max(r.xMin - p.x, 0f, p.x - r.xMax), dy = Mathf.Max(r.yMin - p.y, 0f, p.y - r.yMax);
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        private static Rect BlockOf(WharfPotStackSpotEntry e)
        {
            var cols = new List<PotColumn>();
            NpcPotStacks.PlanBlock(NpcPotStacks.Pot, e.RowRunsToward, e.RowsStepToward, e.StacksPerRow, 0f,
                                   PlayerPotStacks.WharfCapacity(e), cols);
            return Bounds(cols, e.Corner);
        }

        private static Rect Block(NpcPotDayDef def)
        {
            Assert.IsTrue(NpcPotStacks.TryShorePlan(def, NpcPotStacks.Pot, NpcPotDay.StringPotsOf(def), out List<PotColumn> cols, out _, out Vector2 at), def.Id);
            return Bounds(cols, at);
        }

        private static Rect Bounds(List<PotColumn> cols, Vector2 at)
        {
            Rect b = default;
            for (int i = 0; i < cols.Count; i++)
            {
                var r = new Rect(cols[i].PlanRect.position + at, cols[i].PlanRect.size);
                b = i == 0 ? r : Rect.MinMaxRect(Mathf.Min(b.xMin, r.xMin), Mathf.Min(b.yMin, r.yMin), Mathf.Max(b.xMax, r.xMax), Mathf.Max(b.yMax, r.yMax));
            }
            return b;
        }

        private static string Describe(Rect b) => $"x {b.xMin:0.00}..{b.xMax:0.00} y {b.yMin:0.00}..{b.yMax:0.00}";

        private static NpcPotDayDef[] FishersHere()
        {
            var list = new List<NpcPotDayDef>();
#if UNITY_EDITOR
            foreach (string guid in UnityEditor.AssetDatabase.FindAssets("t:NpcPotDayDef"))
            {
                var def = UnityEditor.AssetDatabase.LoadAssetAtPath<NpcPotDayDef>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
                if (def == null) continue;
                foreach (MooredBoat m in Object.FindObjectsByType<MooredBoat>())
                    if (m.Owner != null && m.Owner.Id == def.OwnerId) { list.Add(def); break; }
            }
#endif
            Assert.IsNotEmpty(list, "Monique keeps her boat here");
            return list.ToArray();
        }

        private static Vector2 Arrival()
        {
            var walk = Object.FindFirstObjectByType<PlayerWalkController>();
            Assert.IsNotNull(walk, "no player walking here");
            return walk.transform.position;
        }

        /// <summary>Where his own boat lies (the first player boat in the scene), else where he comes ashore.</summary>
        private static Vector2 HisBoatAt()
        {
            foreach (BoatController b in Object.FindObjectsByType<BoatController>())
            {
                Debug.Log($"[{PlateDir}] his boat here: {b.name} ({(b.Hull != null ? b.Hull.Id : "no hull")}) at {(Vector2)b.transform.position}");
                return b.transform.position;
            }
            return Arrival();
        }

        private static Rect VehicleFoot(Component v)
        {
            Bounds b = default;
            bool any = false;
            foreach (Renderer r in v.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || r is ParticleSystemRenderer || r.bounds.size.x > 8f || r.bounds.size.y > 8f) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            if (!any) return new Rect((Vector2)v.transform.position, Vector2.zero);
            return Rect.MinMaxRect(b.min.x, b.min.y, b.max.x, b.min.y + 0.7f * b.size.y);
        }

        private static bool IgnoredHere(Transform t)
        {
            for (Transform p = t; p != null; p = p.parent)
            {
                if (p.name.StartsWith("NpcPotShoreStack_") || p.name.StartsWith("NpcPotDeckStack") || p.name.StartsWith("PlayerPot")) return true;
                if (p.GetComponent<MooredBoat>() != null || p.GetComponent<PlayerWalkController>() != null) return true;
                if (p.GetComponent<BoatController>() != null) return true;
                if (p.name == "GullFlock" || p.name == "DustMotes") return true;
            }
            return false;
        }

        // ---- helpers --------------------------------------------------------------------------------------

        private IEnumerator Stage()
        {
            Assert.IsNotNull(NpcPotStacks.Pot, "bake the deck gear: no pot stack def in Resources");
            WharfNightStage.RequireAGraphicsDevice();
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "a plate run never writes the player's save");
            Debug.Log($"[{PlateDir}] save in use: {SaveStore.ActivePath}");
            _npcAutoWas = NpcPotBoats.AutoBind;
            _autoWas = PlayerPotStacksRuntime.AutoBind;
            NpcPotBoats.AutoBind = false;
            PlayerPotStacksRuntime.AutoBind = false;
            _stage = new WharfNightStage("StPeters", PlateDir);
            yield return _stage.Load();
            yield return _stage.SetNight(12f);
            PlayerPotStacksDef shipped = PlayerPotStacksRuntime.LoadDef();
            Assert.IsNotNull(shipped, "the player pot stacks data");
            _def = Object.Instantiate(shipped);
            PlayerPotStacksRuntime.Begin(_def);
        }

        private static PotStackHands Hands()
        {
            var carry = Object.FindFirstObjectByType<CarryHands>();
            Assert.IsNotNull(carry, "his hands");
            return PlayerPotStacksRuntime.EnsureHands(carry);
        }

        private static TrapDef Trap()
        {
#if UNITY_EDITOR
            return UnityEditor.AssetDatabase.LoadAssetAtPath<TrapDef>(Traps + "LobsterTrap.asset");
#else
            return null;
#endif
        }

        private static MooredBoat Hull()
        {
#if UNITY_EDITOR
            var day = UnityEditor.AssetDatabase.LoadAssetAtPath<NpcPotDayDef>(Traps + "StpLandryMoniquePotDay.asset");
#else
            NpcPotDayDef day = null;
#endif
            Assert.IsNotNull(day);
            foreach (MooredBoat m in Object.FindObjectsByType<MooredBoat>())
                if (m.Owner != null && m.Owner.Id == day.OwnerId) return m;
            Assert.Fail("no pot boat at her berth");
            return null;
        }

        private PlayerDeckPotStack MountDeck(MooredBoat hull)
        {
            BoatDeckDef deck = hull.Visual != null ? hull.Visual.Deck : null;
            Assert.IsNotNull(deck, "a deck with pot stowage");
            PlayerDeckPotStack stack = PlayerPotStacksRuntime.MountDeck(hull.gameObject, deck, hull.Owner.Boat, NpcPotStacks.Pot, Trap(), _def);
            Assert.IsNotNull(stack.Stowage);
            return stack;
        }

        /// <summary>Where the pots come from in the plates: a store nobody draws.</summary>
        private sealed class Loft : IPotStackSpot
        {
            public Loft(int capacity) { Capacity = capacity; }
            public string SpotId => "spot.plate_loft";
            public bool IsDeck => false;
            public int Capacity { get; }
            public Vector2 WorldPosition => Vector2.zero;
            public float ReachMeters => 0f;
            public bool IsLive => true;
        }

        private IEnumerator Frame(Vector2 at)
        {
            if (_stage.Camera == null) yield return _stage.FrameOn(at);
            else yield return _stage.ReFrameOn(at);
            for (int i = 0; i < 4; i++) yield return null;
        }

        private void SaveCrop(string name, byte[] frame, Vector2 at, float wMeters, float hMeters)
        {
            Camera cam = _stage.Camera;
            int w = _stage.Width, h = _stage.Height;
            float ppm = h / (2f * cam.orthographicSize);
            Vector3 vp = cam.WorldToViewportPoint(new Vector3(at.x, at.y, 0f));
            int cw = Mathf.Min(w, Mathf.RoundToInt(wMeters * ppm));
            int ch = Mathf.Min(h, Mathf.RoundToInt(hMeters * ppm));
            int x0 = Mathf.Clamp(Mathf.RoundToInt(vp.x * w) - cw / 2, 0, w - cw);
            int y0 = Mathf.Clamp(Mathf.RoundToInt(vp.y * h) - ch / 2, 0, h - ch);
            var crop = new byte[cw * ch * 4];
            for (int y = 0; y < ch; y++)
                System.Array.Copy(frame, ((y0 + y) * w + x0) * 4, crop, y * cw * 4, cw * 4);
            var tex = new Texture2D(cw, ch, TextureFormat.RGBA32, false);
            tex.LoadRawTextureData(crop);
            tex.Apply();
            string dir = Path.Combine(Application.temporaryCachePath, PlateDir);
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, name);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            Debug.Log($"[{PlateDir}] crop written: {path} ({cw}x{ch}, {ppm:0.0} px/m)");
        }
    }
}
