using System.Collections.Generic;
using UnityEngine;
using HiddenHarbours.Core;
using HiddenHarbours.Economy;   // BaitDef (Fishing → Economy is allowed)

namespace HiddenHarbours.Fishing
{
    /// <summary>
    /// Owns the player's LIVE placed traps (trap-fishing arc Build 3) and keeps them in step with the save.
    /// It is the trap arc's answer to the same job <c>OwnedFleet</c> does for boats: hold the live objects,
    /// mirror them into <see cref="SaveData"/> as the player places/hauls, and reconstruct them from the
    /// DTOs on load — all off the existing save/load edges, through Core seams only (rule 4).
    ///
    /// <para><b>Save mirror (rule 5 — placement stored, everything else recomputed).</b> On each place/haul
    /// this writes/removes the trap's <see cref="PlacedTrapDto"/> in <see cref="ISaveService.Current"/> —
    /// the irreducible placement facts ONLY (kind, position, bait, region, instance id, placement time). The
    /// trap's soak and contents are never written; they are recomputed from those facts + the clock every
    /// time they're read (<see cref="TrapSoak"/>/<see cref="PlacedTrapCatch"/>), exactly as tide/wind are
    /// recomputed from <c>(seed, gameTime)</c>. So the save stays tiny and a reload lands the identical catch.</para>
    ///
    /// <para><b>Restore (the <see cref="GameLoaded"/> edge, the OwnedFleet precedent).</b> On load it rebuilds
    /// a live <see cref="PlacedTrap"/> per saved DTO — resolving the trap/bait Defs by id from its serialized
    /// registries (the small-fixed-set id→def resolution <c>OwnedFleet</c>'s hull registry uses) and the
    /// world seed off the restored save. Each restored trap re-publishes <see cref="TrapPlaced"/> so the
    /// Boats-lane buoy re-appears; no buoy/soak state is persisted.</para>
    ///
    /// <para><b>Scope (Build 4, greybox).</b> The unconditional drop (<see cref="PlaceTrap"/>) is still the
    /// Build-3 dev path; Build 4 adds the real, <b>depth-gated + bait-checked</b> placement
    /// (<see cref="TryPlaceGated"/>) — a trap may only be set where the water is deep enough
    /// (<see cref="TrapPlacement"/>) and only if the required bait is in stock, consuming one. Bait
    /// consumption (the owner's model) is applied here against <see cref="SaveData.BaitStock"/>.</para>
    /// </summary>
    public sealed class PlacedTrapService : MonoBehaviour
    {
        [Header("Def registries (id → Def resolution on restore — the OwnedFleet hull-registry pattern)")]
        [Tooltip("Every trap KIND that can be restored by id. Add a trap by adding its TrapDef here, not by " +
                 "editing this class. Looked up by stable Id.")]
        [SerializeField] private TrapDef[] _trapRegistry = System.Array.Empty<TrapDef>();
        [Tooltip("Every bait that can be resolved by id on restore. Looked up by stable Id; a miss = unbaited.")]
        [SerializeField] private BaitDef[] _baitRegistry = System.Array.Empty<BaitDef>();

        [Header("Container the live trap objects parent under")]
        [Tooltip("Parent transform for spawned PlacedTrap objects. Null → this service's transform.")]
        [SerializeField] private Transform _trapParent;

        private readonly List<PlacedTrap> _live = new();
        private int _instanceCounter;

        // Pots ABOARD (the transient hauled deck pot) count against the owned stock in the fresh-set
        // gate, but that state lives on the deck-work controller — registered here as a plain counter
        // (same-module wiring; Core stays out of it) so the availability derivation stays honest even
        // if a fresh set is attempted while a pot rides the deck. Null (nothing registered) reads 0.
        private System.Func<string, int> _aboardPotCounter;

        /// <summary>The live placed traps this service owns (read-only view for tests / tooling).</summary>
        public IReadOnlyList<PlacedTrap> Live => _live;

        /// <summary>Register the "pots currently aboard of this kind" source the fresh-set stock gate
        /// consults (the deck-work controller registers itself on Configure). Null to clear.</summary>
        public void SetAboardPotCounter(System.Func<string, int> counter)
        {
            _aboardPotCounter = counter;
        }

        /// <summary>Pots of <paramref name="trapDefId"/> currently ABOARD (the transient deck pot).
        /// 0 when no source is registered or nothing is aboard.</summary>
        public int AboardPotCount(string trapDefId) => _aboardPotCounter?.Invoke(trapDefId) ?? 0;

        private void Awake()
        {
            EventBus.Subscribe<GameLoaded>(OnGameLoaded);
            EventBus.Subscribe<RegionReported>(OnRegionReported);
        }

        private void OnDestroy()
        {
            EventBus.Unsubscribe<GameLoaded>(OnGameLoaded);
            EventBus.Unsubscribe<RegionReported>(OnRegionReported);
            // The buoys outlive this scene, so they are taken up with it: on the way back to the title, last
            // game's floats would otherwise ride on in the next one.
            foreach (string id in _marked) EventBus.Publish(new TrapRemoved(id));
            _marked.Clear();
        }

        // The pots whose buoys are shown. Each region has its own water over the same coordinates, so a pot is
        // marked, and can be hauled, only in the region it was set in.
        private readonly HashSet<string> _marked = new();

        /// <summary>Does this pot lie in the water he is on? True with no region reported, or on a pot that
        /// names none.</summary>
        public static bool IsInThisWater(PlacedTrap trap)
        {
            if (trap == null) return false;
            string here = GameServices.CurrentRegionId;
            return string.IsNullOrEmpty(here) || string.IsNullOrEmpty(trap.RegionId) || trap.RegionId == here;
        }

        /// <summary>He is in another region: take up the marks of the pots left behind, and put out the marks of
        /// the ones that lie here. Public so a test can drive it.</summary>
        public void OnRegionReported(RegionReported _)
        {
            _spotsDue = true;
            for (int i = 0; i < _live.Count; i++)
                if (_live[i] != null) Mark(_live[i], IsInThisWater(_live[i]));
        }

        private void Mark(PlacedTrap trap, bool shown)
        {
            if (shown == _marked.Contains(trap.InstanceId)) return;
            if (shown)
            {
                _marked.Add(trap.InstanceId);
                Vector2 at = trap.transform.position;
                EventBus.Publish(new TrapPlaced(trap.InstanceId, at.x, at.y));
            }
            else
            {
                _marked.Remove(trap.InstanceId);
                EventBus.Publish(new TrapRemoved(trap.InstanceId));
            }
        }

        // ---- pots that lie where there is no water ----------------------------------------------

        /// <summary>Frames a region's ground must stand unchanged before the pots in it are looked at, so a region
        /// that is only half switched on is never read.</summary>
        public const int SettleFrames = 30;
        /// <summary>How much shoaler than the kind's least depth a spot must be, at the highest tide, to count as no
        /// water: more than any rounding between the set and the look.</summary>
        private const float ShoalMarginMeters = 0.1f;

        private bool _spotsDue;
        private int _settled;
        private string _settlingRegion;
        private ITidalTerrain _settlingGround;

        private void Update() => TickSpots();

        /// <summary>Once after each entry into a region or load: when its ground has stood still for
        /// <see cref="SettleFrames"/> and the game is being played, look at the pots there. Public so a test can
        /// step it.</summary>
        public void TickSpots()
        {
            if (!_spotsDue) return;
            string here = GameServices.CurrentRegionId;
            ITidalTerrain ground = GameServices.TidalTerrain;
            if (string.IsNullOrEmpty(here) || ground == null || ShellFlow.AtTitle) { _settled = 0; return; }
            if (here != _settlingRegion || !ReferenceEquals(ground, _settlingGround))
            {
                _settlingRegion = here;
                _settlingGround = ground;
                _settled = 0;
                return;
            }
            if (++_settled < SettleFrames) return;
            _spotsDue = false;
            _settled = 0;
            _settlingRegion = null;
            _settlingGround = null;
            ReturnPotsOutOfTheWater();
        }

        /// <summary>
        /// Older games wrote every pot down as St Peters', wherever it was set. Read there, such a pot can lie on
        /// land, where nobody can haul it and it still counts as set. So a pot of THIS region whose spot has too
        /// little water for its kind even at the highest tide goes back to the locker with its bait, and he is told
        /// once. A spot any tide covers deep enough is never touched, so a pot he set himself stays: he could only
        /// set it with that much water over the ground. Returns how many went back.
        /// </summary>
        public int ReturnPotsOutOfTheWater()
        {
            string here = GameServices.CurrentRegionId;
            ITidalTerrain ground = GameServices.TidalTerrain;
            IEnvironmentService env = GameServices.Environment;
            List<PlacedTrapDto> rows = GameServices.Save?.Current?.PlacedTraps;
            if (string.IsNullOrEmpty(here) || ground == null || env == null || rows == null) return 0;

            TideProfile tide = env.ActiveTideProfile;
            float highest = Mathf.Max(tide.MeanLevel + Mathf.Abs(tide.Amplitude),
                                      env.WaterLevelAt(GameServices.Clock != null ? GameServices.Clock.TotalSeconds : 0.0));
            int back = 0;
            bool baited = false;
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                PlacedTrap trap = _live[i];
                if (trap == null || trap.Trap == null || trap.RegionId != here) continue;
                float depth = TidalExposure.WaterDepth(highest, ground.ElevationAt(trap.transform.position));
                if (float.IsNaN(depth) || float.IsInfinity(depth)) continue;   // no ground to read: not a reason
                if (depth + ShoalMarginMeters >= trap.Trap.MinSoakDepthMeters) continue;
                int row = rows.FindIndex(d => d.InstanceId == trap.InstanceId);
                if (row < 0) continue;
                string bait = rows[row].BaitId;
                RemoveTrap(trap);
                back++;
                if (string.IsNullOrEmpty(bait)) continue;
                PutBaitBack(bait);
                baited = true;
            }
            if (back > 0) EventBus.Publish(new DevNotice(FishingStrings.PotsBackFromDryGround(back, baited)));
            return back;
        }

        private Transform Parent => _trapParent != null ? _trapParent : transform;

        // ---- placement -------------------------------------------------------------------------

        /// <summary>
        /// Drop a trap of <paramref name="trapDef"/> at <paramref name="position"/>, baited with
        /// <paramref name="bait"/> (or null). Mints a stable instance id, spawns the live
        /// <see cref="PlacedTrap"/>, records its DTO in the save, consumes one bait from
        /// <see cref="SaveData.BaitStock"/> (the owner's per-placement model), and publishes
        /// <see cref="TrapPlaced"/> so the buoy appears. Returns the live trap (or null if it couldn't be
        /// placed — e.g. a null Def). Greybox: no depth gate (Build 4).
        /// </summary>
        public PlacedTrap PlaceTrap(TrapDef trapDef, BaitDef bait, Vector2 position, string regionId)
            => PlaceTrap(trapDef, bait, position, regionId, consumeBait: true);

        /// <summary>The seed of the game in play. The world's; with no world up, the one its save already holds, so
        /// a pot set then neither wipes the game's seed nor lands a different catch after a load. Never 0.</summary>
        private static int SeedInPlay()
        {
            int world = GameServices.Environment != null ? GameServices.Environment.WorldSeed : 0;
            if (world != 0) return world;
            SaveData save = GameServices.Save?.Current;
            return WorldSeeds.OrAuthored(save != null ? save.WorldSeed : 0);
        }

        /// <summary>The one placement body, with the bait-consumption switch: the ordinary drop consumes
        /// one bait from stock (the abstract at-placement model); a Build-7 PRE-BAITED deck pot already
        /// consumed its bait during the deck's re-bait, so setting it must not charge twice.</summary>
        private PlacedTrap PlaceTrap(TrapDef trapDef, BaitDef bait, Vector2 position, string regionId,
                                     bool consumeBait)
        {
            if (trapDef == null) { Debug.LogWarning("[PlacedTrapService] No trap def to place."); return null; }

            double now = GameServices.Clock != null ? GameServices.Clock.TotalSeconds : 0.0;
            int worldSeed = SeedInPlay();
            string instanceId = MintInstanceId(trapDef.Id);

            PlacedTrap trap = SpawnTrap(trapDef, bait, instanceId, regionId, now, worldSeed, position);

            // Mirror the placement into the save (the irreducible facts only) + consume one bait.
            var save = GameServices.Save?.Current;
            if (save != null)
            {
                // Anchor the save's WorldSeed to the live env seed at placement time. On restore the catch is
                // seeded from data.WorldSeed, so it MUST equal the seed the trap was placed under — otherwise a
                // save→load would land a different catch. SaveService.SnapshotLiveState also syncs this on a
                // full Save(); doing it here makes a trap placed before the next Save() restore-correct too.
                save.WorldSeed = worldSeed;

                save.PlacedTraps ??= new List<PlacedTrapDto>();
                save.PlacedTraps.Add(new PlacedTrapDto
                {
                    InstanceId = instanceId,
                    TrapDefId = trapDef.Id,
                    PosX = position.x,
                    PosY = position.y,
                    BaitId = bait != null ? bait.Id : "",
                    PlacementGameTimeSeconds = now,
                    Region = regionId,
                });
                if (consumeBait && bait != null) ConsumeOneBait(save, bait.Id);
            }

            Mark(trap, true);

            // A fresh set hits the water — the owner's painted splash at the drop point (data on the
            // trap; empty slot = no splash). Deliberately HERE and not in SpawnTrap: the save-restore
            // path re-publishes TrapPlaced for every trap on load, and a load must not splash.
            TrapSplashFx.Play(trapDef.SplashBurstFrames, trapDef.SplashBurstFps, position,
                              TidalRide.SurfaceRiseNow(position));

            Debug.Log($"[PlacedTrapService] Set a {trapDef.DisplayName} at ({position.x:0.0}, {position.y:0.0}), " +
                      $"soaking {trapDef.SoakHours}h.");
            return trap;
        }

        /// <summary>Why a gated placement was refused (or that it succeeded) — so the caller/UI can phrase a
        /// cozy "can't set here" without a HUD number. All refusals are no-ops (nothing placed, no bait spent).</summary>
        public enum PlaceResult
        {
            /// <summary>The trap was set — the buoy's down, one bait consumed.</summary>
            Placed = 0,
            /// <summary>No trap Def supplied (a wiring error).</summary>
            NoTrap = 1,
            /// <summary>The water here is too shoal (or dry) for this trap's <see cref="TrapDef.MinSoakDepthMeters"/>.</summary>
            TooShallow = 2,
            /// <summary>The required bait isn't in stock — can't arm the pot.</summary>
            NoBait = 3,

            /// <summary>Build 7 (append-only): a hauled pot is aboard but not yet worked to READY — pick /
            /// band / bait her on the deck before she can be set. Nothing placed, nothing spent.</summary>
            PotNotReady = 4,

            /// <summary>Pots-are-owned (append-only): no SPARE pot of this kind in the locker — every pot
            /// you own is already in the water or aboard (available = owned − deployed − aboard ≤ 0,
            /// <see cref="PotLocker"/>). The shipwright sells more. Nothing placed, nothing spent.</summary>
            NoPotStock = 5,
            /// <summary>The depth exceeds this trap's authored fishing band.</summary>
            TooDeep = 6,
        }

        /// <summary>
        /// The <b>real</b> Build-4 placement: drop a baited trap at <paramref name="position"/> only if
        /// (1) a <b>spare owned pot</b> of this kind is in the locker (pots are bought, not conjured —
        /// available = owned − deployed − aboard, <see cref="PotLocker"/>), (2) the water there is
        /// <b>deep enough</b> for the trap (<see cref="TrapPlacement.CanPlaceAt"/> — the inverse of the
        /// clam dig's exposure gate: deep water, not bared ground) AND (3) the trap's
        /// required bait is <b>in stock</b>. On success it delegates to <see cref="PlaceTrap"/> (which mints
        /// the instance, spawns the live trap, mirrors the DTO, consumes one bait, shows the buoy). Any refusal
        /// is a cozy no-op — nothing placed, no bait spent — and the reason is returned so the caller can
        /// phrase the "too shoal to set here" / "no bait" prompt. Reads the deterministic water level +
        /// terrain through Core (<see cref="GameServices"/>), so the gate matches the SAME depth the
        /// walkability/boat-cross/shader read (rule 5). <paramref name="placedTrap"/> is the live trap on
        /// success, else null. <paramref name="actorKey"/> is the save key of the player setting it (his
        /// <c>CarryHands.SaveKey</c>), always given by the caller: only a pot in HIS arms can go over the side.
        /// </summary>
        public PlaceResult TryPlaceGated(TrapDef trapDef, BaitDef bait, Vector2 position, string regionId,
                                         string actorKey, out PlacedTrap placedTrap)
        {
            placedTrap = null;
            if (trapDef == null) { Debug.LogWarning("[PlacedTrapService] No trap def to place."); return PlaceResult.NoTrap; }

            // The P2 stock gate (pots are OWNED, bought at the shipwright): a FRESH set takes a spare
            // pot from the locker — available = owned − deployed − aboard must be positive (PotLocker;
            // the transient deck pot is counted through the registered aboard source, so a hauled pot
            // waiting on the deck can never double as a second, conjured set). The deck RE-SET
            // (TryPlacePreBaited) sets the pot that is ALREADY aboard and is deliberately NOT gated —
            // that flow is stock-neutral by construction.
            // With his pot stacks running (PlayerPotStacks), the pots he owns are one tally: a fresh set comes off
            // the deck stack of the boat he skippers, else from his arms, else from the locker's remainder (pots on
            // no stack at all); a pot standing on a wharf stack is not aboard and cannot be set from here.
            SaveData stockSave = GameServices.Save?.Current;
            bool stacks = PlayerPotStacks.Def != null && stockSave != null;
            if (!HasSparePot(trapDef.Id, actorKey))
            {
                Debug.Log($"[PlacedTrapService] No spare {trapDef.DisplayName} in the locker — the shipwright sells them.");
                return PlaceResult.NoPotStock;
            }

            double now = GameServices.Clock != null ? GameServices.Clock.TotalSeconds : 0.0;
            if (!TrapPlacement.CanPlaceAt(trapDef, GameServices.Environment, GameServices.TidalTerrain, now, position))
            {
                float depth = TrapPlacement.DepthAt(GameServices.Environment, GameServices.TidalTerrain, now, position);
                if (depth > trapDef.MaxSoakDepthMeters) return PlaceResult.TooDeep;
                Debug.Log($"[PlacedTrapService] Too shoal to set a {trapDef.DisplayName} here " +
                          $"({depth:0.0} m; needs ≥ {trapDef.MinSoakDepthMeters:0.0} m). Try deeper water.");
                return PlaceResult.TooShallow;
            }

            // The real flow requires the bait in the locker (unlike the Build-3 dev drop, which let it stand).
            if (!HasRequiredBait(trapDef, bait)) return PlaceResult.NoBait;
            if (bait != null && !HasBaitInStock(GameServices.Save?.Current, bait.Id))
            {
                Debug.Log($"[PlacedTrapService] No {bait.DisplayName} in the locker to bait the {trapDef.DisplayName}.");
                return PlaceResult.NoBait;
            }

            // Where the pot came from is read BEFORE it is written to the bottom: once it is deployed the
            // locker's remainder already counts it gone, so the stack must give it up in the same breath.
            PotSetSource from = stacks
                ? PlayerPotStacks.SetSourceFor(stockSave, trapDef.Id, PlayerPotStacks.ActiveDeck(stockSave), actorKey)
                : PotSetSource.None;
            placedTrap = PlaceTrap(trapDef, bait, position, regionId);
            if (placedTrap != null && from != PotSetSource.None)
                PlayerPotStacks.TakeForSet(stockSave, trapDef.Id, PlayerPotStacks.ActiveDeck(stockSave), from, actorKey);
            return placedTrap != null ? PlaceResult.Placed : PlaceResult.NoTrap;
        }

        /// <summary>Is there a pot of this kind <paramref name="actorKey"/> could put over the side now: on his
        /// deck, in his arms, or in the locker's remainder?</summary>
        public bool HasSparePot(string trapDefId, string actorKey)
        {
            SaveData save = GameServices.Save?.Current;
            return PlayerPotStacks.Def != null && save != null
                ? PlayerPotStacks.SetSourceFor(save, trapDefId, PlayerPotStacks.ActiveDeck(save), actorKey) != PotSetSource.None
                : PotLocker.AvailableCount(save, trapDefId, AboardPotCount(trapDefId)) > 0;
        }

        /// <summary>
        /// Which kind of pot a fresh set puts over: one he has spare AND can bait, <paramref name="usual"/> before
        /// the other registered kinds; with bait for none of them, the first he has spare in the same order, so
        /// the refusal names the bait that is missing. With none of any kind it is still <paramref name="usual"/>,
        /// so the refusal names the ordinary reason.
        /// </summary>
        public TrapDef PotToSet(TrapDef usual, string actorKey)
        {
            if (_trapRegistry == null) return usual;
            TrapDef spare = null;
            for (int i = -1; i < _trapRegistry.Length; i++)
            {
                TrapDef kind = i < 0 ? usual : _trapRegistry[i];
                if (kind == null || !HasSparePot(kind.Id, actorKey)) continue;
                if (HasBaitFor(kind)) return kind;
                if (spare == null) spare = kind;
            }
            return spare != null ? spare : usual;
        }

        /// <summary>Is the bait this kind takes aboard? True for a kind that takes none.</summary>
        public bool HasBaitFor(TrapDef trap)
            => trap != null && (string.IsNullOrEmpty(trap.RequiredBaitId)
                                || HasBaitInStock(GameServices.Save?.Current, trap.RequiredBaitId));

        /// <summary>The bait this kind takes, as it is said in a sentence ("herring").</summary>
        public string BaitWord(TrapDef trap)
        {
            BaitDef bait = trap != null ? FindBait(trap.RequiredBaitId) : null;
            return FishingStrings.InASentence(bait != null ? bait.DisplayName : "bait");
        }

        /// <summary>One bait back into the locker: a pot baited on deck that was never set.</summary>
        public void PutBaitBack(string baitId) => TackleBox.AddBait(GameServices.Save?.Current, baitId, 1);

        /// <summary>
        /// Set a Build-7 <b>pre-baited</b> deck pot: the same depth gate as <see cref="TryPlaceGated"/>,
        /// but NO stock check and NO consumption — the pot was baited by hand on the deck and its bait was
        /// consumed there (<see cref="TryConsumeBaitFromStock"/>). Charging again at the set would double-
        /// spend. Refusals are the same cozy no-ops.
        /// </summary>
        public PlaceResult TryPlacePreBaited(TrapDef trapDef, BaitDef bait, Vector2 position, string regionId,
                                             out PlacedTrap placedTrap)
        {
            placedTrap = null;
            if (trapDef == null) { Debug.LogWarning("[PlacedTrapService] No trap def to place."); return PlaceResult.NoTrap; }

            double now = GameServices.Clock != null ? GameServices.Clock.TotalSeconds : 0.0;
            if (!TrapPlacement.CanPlaceAt(trapDef, GameServices.Environment, GameServices.TidalTerrain, now, position))
            {
                float depth = TrapPlacement.DepthAt(GameServices.Environment, GameServices.TidalTerrain, now, position);
                if (depth > trapDef.MaxSoakDepthMeters) return PlaceResult.TooDeep;
                Debug.Log($"[PlacedTrapService] Too shoal to set a {trapDef.DisplayName} here " +
                          $"({depth:0.0} m; needs ≥ {trapDef.MinSoakDepthMeters:0.0} m). Try deeper water.");
                return PlaceResult.TooShallow;
            }

            if (!HasRequiredBait(trapDef, bait)) return PlaceResult.NoBait;
            placedTrap = PlaceTrap(trapDef, bait, position, regionId, consumeBait: false);
            return placedTrap != null ? PlaceResult.Placed : PlaceResult.NoTrap;
        }

        /// <summary>
        /// Consume ONE of <paramref name="baitId"/> from <see cref="SaveData.BaitStock"/> if any is held —
        /// the Build-7 deck re-bait's physical consumption (the same stock the at-placement model and the
        /// dev G-grant use). Returns false (nothing spent) when the locker has none.
        /// </summary>
        public bool TryConsumeBaitFromStock(string baitId)
        {
            var save = GameServices.Save?.Current;
            if (save == null || !HasBaitInStock(save, baitId)) return false;
            ConsumeOneBait(save, baitId);
            return true;
        }

        /// <summary>Resolve a bait Def by id from the serialized registry (the restore-path lookup made
        /// public for the deck re-bait, so the loaded bait's favours ride into the next set). Null on a miss.</summary>
        public BaitDef ResolveBait(string id) => FindBait(id);

        /// <summary>Read-only saved-id preflight for adapter migration. Only an empty saved id means
        /// unbaited; unresolved content must never be treated as an unbaited catch input.</summary>
        public enum SavedBaitResolution { Unbaited, Resolved, MissingCatalog, UnknownId }

        /// <summary>Resolve the exact authored profile without consuming stock, changing the save,
        /// or rebuilding live traps. Restore callers must preflight every saved bait before mutation.
        /// The legacy restore path is deliberately unchanged until its callers migrate.</summary>
        public SavedBaitResolution ResolveSavedBait(string id, out BaitDef bait)
        {
            bait = null;
            if (string.IsNullOrEmpty(id)) return SavedBaitResolution.Unbaited;
            if (_baitRegistry == null || _baitRegistry.Length == 0) return SavedBaitResolution.MissingCatalog;
            bait = FindBait(id);
            return bait != null ? SavedBaitResolution.Resolved : SavedBaitResolution.UnknownId;
        }

        /// <summary>
        /// Haul <paramref name="trap"/> into <paramref name="hold"/> (its deterministic catch), then remove it
        /// from the world + the save. Returns true iff a catch was landed. On a successful haul the trap's DTO
        /// is dropped from the save and <see cref="TrapRemoved"/> is published (the buoy goes). A not-ready /
        /// empty haul leaves the trap in place to try again. The context supplies region/tide/hour/season +
        /// <see cref="Gear.Trap"/>.
        /// </summary>
        public bool HaulTrap(PlacedTrap trap, IHold hold, in CatchContext ctx)
        {
            if (trap == null) return false;
            bool landed = trap.TryHaul(hold, in ctx);
            if (!landed) return false;
            string trapId = trap.Trap != null ? trap.Trap.Id : "";
            RemoveTrap(trap);
            // Landed for good (no deck work): the pot goes onto the deck stack of the boat he skippers when it has
            // room, else it is his again in the locker's remainder. Never both.
            SaveData save = GameServices.Save?.Current;
            if (PlayerPotStacks.Def != null && save != null && !string.IsNullOrEmpty(trapId))
                PlayerPotStacks.ReturnFromWork(save, trapId, PlayerPotStacks.ActiveDeck(save));
            return true;
        }

        /// <summary>Remove a live trap from the world + the save + the buoy (shared by haul and a clear). Idempotent.</summary>
        public void RemoveTrap(PlacedTrap trap)
        {
            if (trap == null) return;
            string id = trap.InstanceId;
            _live.Remove(trap);
            _marked.Remove(id);

            var save = GameServices.Save?.Current;
            if (save?.PlacedTraps != null && !string.IsNullOrEmpty(id))
                save.PlacedTraps.RemoveAll(d => d.InstanceId == id);

            EventBus.Publish(new TrapRemoved(id));
            if (trap != null) DestroyTrapObject(trap.gameObject);
        }

        // ---- restore ---------------------------------------------------------------------------

        /// <summary>Rebuild the live traps from the loaded save (VS-08 load-restore, off the
        /// <see cref="GameLoaded"/> edge). Public so EditMode tests can drive it without the play lifecycle.</summary>
        public void OnGameLoaded(GameLoaded _) => RestoreFromSave(GameServices.Save?.Current);

        /// <summary>
        /// Reconstruct the live placed traps from an explicit blob (testable overload). Clears any current
        /// live traps first (a load replaces the world), then spawns one <see cref="PlacedTrap"/> per DTO —
        /// resolving the trap/bait Defs by id and taking the world seed off the save. Each re-publishes
        /// <see cref="TrapPlaced"/> so the buoys re-appear. A null/empty save leaves no traps.
        /// </summary>
        public void RestoreFromSave(SaveData data)
        {
            ClearLive();
            _spotsDue = true;
            _settled = 0;
            if (data?.PlacedTraps == null) return;

            for (int i = 0; i < data.PlacedTraps.Count; i++)
            {
                PlacedTrapDto dto = data.PlacedTraps[i];
                TrapDef trapDef = FindTrap(dto.TrapDefId);
                if (trapDef == null)
                {
                    Debug.LogWarning($"[PlacedTrapService] Saved trap '{dto.TrapDefId}' not in the registry — skipped.");
                    continue;   // unknown kind: skip rather than spawn a dead trap
                }
                BaitDef bait = FindBait(dto.BaitId);   // may be null (unbaited or unresolved — fine)

                PlacedTrap trap = SpawnTrap(trapDef, bait, dto.InstanceId, dto.Region,
                                            dto.PlacementGameTimeSeconds, data.WorldSeed,
                                            new Vector2(dto.PosX, dto.PosY));
                if (trap != null && IsInThisWater(trap)) Mark(trap, true);
            }
        }

        // ---- helpers ---------------------------------------------------------------------------

        private PlacedTrap SpawnTrap(TrapDef trapDef, BaitDef bait, string instanceId, string regionId,
                                     double placementTime, int worldSeed, Vector2 position)
        {
            var go = new GameObject("PlacedTrap_" + instanceId);
            go.transform.SetParent(Parent, worldPositionStays: true);
            go.transform.position = new Vector3(position.x, position.y, 0f);

            var trap = go.AddComponent<PlacedTrap>();
            trap.Configure(trapDef, bait, instanceId, regionId, placementTime, worldSeed);
            _live.Add(trap);
            return trap;
        }

        private void ClearLive()
        {
            for (int i = 0; i < _live.Count; i++)
            {
                PlacedTrap t = _live[i];
                if (t == null) continue;
                EventBus.Publish(new TrapRemoved(t.InstanceId));
                DestroyTrapObject(t.gameObject);
            }
            _live.Clear();
            _marked.Clear();
        }

        /// <summary>Destroy a trap GameObject, edit-mode-safe: <c>Destroy</c> at runtime, <c>DestroyImmediate</c>
        /// in the editor / EditMode tests (where <c>Destroy</c> throws). Keeps the runtime path allocation-free
        /// and the tests headless.</summary>
        private static void DestroyTrapObject(GameObject go)
        {
            if (go == null) return;
            if (Application.isPlaying) Destroy(go);
            else DestroyImmediate(go);
        }

        /// <summary>A stable, unique-per-instance id for a freshly placed trap. Greybox: the trap kind id +
        /// the placement clock + a monotonic counter, so two traps of the same kind placed the same instant
        /// still differ. (Not deterministic across runs — but a placed trap's id IS saved, so it survives
        /// load; only NEW placements mint fresh ids.)</summary>
        private string MintInstanceId(string trapDefId)
        {
            double now = GameServices.Clock != null ? GameServices.Clock.TotalSeconds : 0.0;
            string id;
            do
            {
                _instanceCounter++;
                id = $"{trapDefId}#{(long)now}.{_instanceCounter}";
            } while (InstanceIdInUse(id));
            return id;
        }

        private bool InstanceIdInUse(string id)
        {
            for (int i = 0; i < _live.Count; i++)
                if (_live[i] != null && _live[i].InstanceId == id) return true;
            var saved = GameServices.Save?.Current?.PlacedTraps;
            if (saved != null)
                for (int i = 0; i < saved.Count; i++)
                    if (saved[i].InstanceId == id) return true;
            return false;
        }

        private static bool HasRequiredBait(TrapDef trapDef, BaitDef bait)
            => string.IsNullOrEmpty(trapDef.RequiredBaitId)
               || (bait != null && bait.Id == trapDef.RequiredBaitId);

        /// <summary>Does the save hold at least one of <paramref name="baitId"/>? The stock check the gated
        /// placement applies before it arms a pot. A null save / empty id reads as "no stock" (can't place).</summary>
        private static bool HasBaitInStock(SaveData save, string baitId)
        {
            if (save?.BaitStock == null || string.IsNullOrEmpty(baitId)) return false;
            for (int i = 0; i < save.BaitStock.Count; i++)
                if (save.BaitStock[i].BaitId == baitId && save.BaitStock[i].Count > 0) return true;
            return false;
        }

        private static void ConsumeOneBait(SaveData save, string baitId)
        {
            if (save.BaitStock == null || string.IsNullOrEmpty(baitId)) return;
            for (int i = 0; i < save.BaitStock.Count; i++)
            {
                if (save.BaitStock[i].BaitId == baitId)
                {
                    int left = save.BaitStock[i].Count - 1;
                    if (left > 0) save.BaitStock[i] = new BaitStock(baitId, left);
                    else save.BaitStock.RemoveAt(i);   // spent the last one — drop the record
                    return;
                }
            }
            // No stock recorded for this bait — greybox lets the placement stand (the dev drop isn't gated
            // on stock; Build 4's real placement flow will require the bait first).
        }

        /// <summary>The registered trap with this stable id, or null (the pot stacks read its art and mass).</summary>
        public TrapDef TrapById(string id) => FindTrap(id);

        private TrapDef FindTrap(string id)
        {
            if (_trapRegistry == null || string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _trapRegistry.Length; i++)
                if (_trapRegistry[i] != null && _trapRegistry[i].Id == id) return _trapRegistry[i];
            return null;
        }

        private BaitDef FindBait(string id)
        {
            if (_baitRegistry == null || string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _baitRegistry.Length; i++)
                if (_baitRegistry[i] != null && _baitRegistry[i].Id == id) return _baitRegistry[i];
            return null;
        }

        /// <summary>Wire the service in one call (tests / editor). Mirrors <c>OwnedFleet.Configure</c>.</summary>
        public void Configure(TrapDef[] trapRegistry, BaitDef[] baitRegistry, Transform trapParent)
        {
            _trapRegistry = trapRegistry ?? System.Array.Empty<TrapDef>();
            _baitRegistry = baitRegistry ?? System.Array.Empty<BaitDef>();
            _trapParent = trapParent;
        }
    }
}
