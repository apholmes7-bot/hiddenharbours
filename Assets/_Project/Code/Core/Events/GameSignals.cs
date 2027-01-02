namespace HiddenHarbours.Core
{
    /// <summary>Raised once when a new in-game day begins.</summary>
    public readonly struct DayStarted
    {
        public readonly int DayOfSeason;   // 1-based
        public readonly Season Season;
        public readonly int Year;
        public DayStarted(int dayOfSeason, Season season, int year)
        {
            DayOfSeason = dayOfSeason; Season = season; Year = year;
        }
    }

    /// <summary>Raised when the season rolls over.</summary>
    public readonly struct SeasonChanged
    {
        public readonly Season Season;
        public readonly int Year;
        public SeasonChanged(Season season, int year) { Season = season; Year = year; }
    }

    /// <summary>Raised when the tide crosses between rising and falling (a "turn of the tide").</summary>
    public readonly struct TideTurned
    {
        public readonly bool NowRising;
        public readonly float TideHeight;
        public TideTurned(bool nowRising, float tideHeight)
        {
            NowRising = nowRising; TideHeight = tideHeight;
        }
    }

    /// <summary>Raised when a boat touches bottom (draught exceeded local water depth). P5.</summary>
    public readonly struct BoatGrounded
    {
        public readonly object Boat;        // boxed reference to the boat (kept engine-light in Core)
        public readonly float Severity;     // 0..1, how hard
        public BoatGrounded(object boat, float severity) { Boat = boat; Severity = severity; }
    }

    /// <summary>A catch entered a hold. <see cref="Fresh"/> = straight from the sea; false = he only moved it there
    /// from his hand, so nobody may say or sound that it was caught.</summary>
    public readonly struct FishCaught
    {
        public readonly CatchItem Item;
        public readonly bool Fresh;
        public FishCaught(CatchItem item, bool fresh = true) { Item = item; Fresh = fresh; }
    }

    /// <summary>A fresh catch is seen in his hand, on the beat his hand comes up with it (after
    /// <see cref="CatchLanded"/>, which is the rule's moment). For what is said and heard.</summary>
    public readonly struct CatchShownInHand
    {
        public readonly CatchItem Item;
        public CatchShownInHand(CatchItem item) { Item = item; }
    }

    /// <summary>A fresh, licensed, non-protected catch successfully kept at the landing.
    /// The landing producer captures the occupied hull and its repair state before delivery callbacks.
    /// Hand/hold transfers never publish this event. This snapshot is not saved.</summary>
    public readonly struct FreshCatchKept
    {
        public readonly CatchItem Item;
        public readonly string LandingHullId;
        public readonly bool HullWasRepaired;

        public FreshCatchKept(CatchItem item, string landingHullId, bool hullWasRepaired)
        {
            Item = item;
            LandingHullId = landingHullId;
            HullWasRepaired = hullWasRepaired;
        }
    }

    /// <summary>Raised when a hold's catch is sold at market.</summary>
    public readonly struct CatchSold : ICustomSignal
    {
        public readonly int TotalPaid;   // ₲
        public readonly int Count;
        /// <summary>Shellfish units actually sold; zero when legacy callers provide no breakdown.</summary>
        public readonly int ShellfishCount;
        /// <summary>Data-authored keeper, vendor and trade; legacy/default signals report unknown.</summary>
        public TradeCounterparty Counterparty { get; }
        public string MerchantId => Counterparty.MerchantId;
        public string VendorId => Counterparty.VendorId;
        public string TradeId => Counterparty.TradeId;
        public decimal CustomUnits => Count;

        public CatchSold(int totalPaid, int count)
            : this(totalPaid, count, default) { }

        public CatchSold(int totalPaid, int count, TradeCounterparty counterparty)
            : this(totalPaid, count, counterparty, 0) { }

        public CatchSold(int totalPaid, int count, TradeCounterparty counterparty, int shellfishCount)
        {
            TotalPaid = totalPaid; Count = count;
            Counterparty = counterparty;
            ShellfishCount = shellfishCount;
        }
    }

    /// <summary>
    /// Raised when spoiled catch is DUMPED out of a hold (the M1 §7.3 dispose verb — emptied on the
    /// wharf, tipped over the side). The hold-reading presenters (deck tray, tote fill) refresh on it
    /// exactly as they do on <see cref="CatchSold"/>; it is its own signal because nothing was paid —
    /// a dump must never flash the payout HUD.
    /// </summary>
    public readonly struct CatchDumped
    {
        public readonly int Count;
        public CatchDumped(int count) { Count = count; }
    }

    /// <summary>Raised whenever the player's balance changes.</summary>
    public readonly struct MoneyChanged
    {
        public readonly int NewBalance;
        public readonly int Delta;
        public MoneyChanged(int newBalance, int delta) { NewBalance = newBalance; Delta = delta; }
    }

    /// <summary>
    /// Raised when the player buys a boat at the Shipwright. The economy side has already deducted the
    /// money; <c>gameplay-systems</c> listens for this to add the hull to the owned fleet and swap the
    /// active boat — so Economy never references the Boats module (cross-module talk via Core/EventBus).
    /// Keyed by stable boat id (e.g. "boat.punt"), matching <c>BoatHullDef.Id</c>.
    /// </summary>
    public readonly struct BoatPurchased : ICustomSignal
    {
        public readonly string BoatId;
        public readonly int PricePaid;   // ₲
        /// <summary>Data-authored keeper, vendor and trade; legacy/default signals report unknown.</summary>
        public TradeCounterparty Counterparty { get; }
        public string MerchantId => Counterparty.MerchantId;
        public string VendorId => Counterparty.VendorId;
        public string TradeId => Counterparty.TradeId;
        public decimal CustomUnits => 1m;

        public BoatPurchased(string boatId, int pricePaid)
            : this(boatId, pricePaid, default) { }

        public BoatPurchased(string boatId, int pricePaid, TradeCounterparty counterparty)
            : this(boatId, pricePaid, counterparty, "") { }

        public readonly string DeliveryBerthId;

        public BoatPurchased(string boatId, int pricePaid, TradeCounterparty counterparty, string deliveryBerthId)
        {
            BoatId = boatId; PricePaid = pricePaid;
            DeliveryBerthId = deliveryBerthId ?? "";
            Counterparty = counterparty;
            KeepsHerPlace = false;
        }

        /// <summary>True for a boat bought where she lies while the player has another in use: she is his from
        /// now on and stays there, and the boat in use does not change.</summary>
        public readonly bool KeepsHerPlace;

        public BoatPurchased(string boatId, int pricePaid, TradeCounterparty counterparty, bool keepsHerPlace)
        {
            BoatId = boatId; PricePaid = pricePaid;
            DeliveryBerthId = "";
            Counterparty = counterparty;
            KeepsHerPlace = keepsHerPlace;
        }
    }

    /// <summary>
    /// Raised when the active boat changes (an upgrade swap), carrying the framing the camera should
    /// use for that hull. Lets the camera (App) zoom to the new boat WITHOUT referencing the Boats
    /// module — data-driven from <c>BoatHullDef.CameraWorldHeightMeters</c>. Bigger boat = more water
    /// on screen (the tangible "bigger boat" beat). Keyed by stable boat id.
    /// </summary>
    public readonly struct ActiveBoatChanged
    {
        public readonly string BoatId;
        public readonly float CameraWorldHeightMeters;

        /// <summary>The hull's length (m) — <c>BoatHullDef.LengthMeters</c>. The camera FLOORS the
        /// authored framing above by what it takes to actually show a vessel this long (the owner's
        /// 2026-07-29 "whole vessel visible" ruling, §9.8). Carried on the signal because the
        /// derivation belongs to the camera's own pure policy and App cannot reach a
        /// <c>BoatHullDef</c>; 0 (a publisher that does not know the length) simply leaves the
        /// authored framing standing, which is the pre-ruling behaviour.</summary>
        public readonly float HullLengthMeters;

        /// <summary>He is only a passenger on her: the camera frames her, and she is not his boat.</summary>
        public readonly bool Passenger;

        public ActiveBoatChanged(string boatId, float cameraWorldHeightMeters,
                                 float hullLengthMeters = 0f, bool passenger = false)
        {
            Passenger = passenger;
            BoatId = boatId;
            CameraWorldHeightMeters = cameraWorldHeightMeters;
            HullLengthMeters = hullLengthMeters;
        }
    }

    /// <summary>
    /// Raised when the player takes the wheel of a road vehicle (ADR 0035), carrying the framing the
    /// camera should use for her — the land twin of <see cref="ActiveBoatChanged"/>, and published on
    /// entering <see cref="ControlMode.Driving"/> exactly as that one is published on taking the helm.
    ///
    /// <para><b>Why a second signal rather than reusing the boat's.</b> <see cref="ActiveBoatChanged"/>
    /// means "the hull you are piloting is now this one", and the camera is not its only reader — the
    /// owned-fleet reframe and the propulsion audio hang off the same idea. A truck published on it would
    /// be a boat as far as every one of them is concerned. The two carry the same SHAPE because the
    /// question is the same (which thing, framed how); they are separate because the answers are consumed
    /// by different code.</para>
    ///
    /// <para>No length term, deliberately. The hull's is there to FLOOR the framing so a 110 m tanker
    /// fits on screen (the §9.8 ruling); a road vehicle's authored framing already shows her many times
    /// over — the Dually is 6.64 m against an 18 m view — so there is nothing for a floor to do, and a
    /// term nobody needs is a term that goes stale.</para>
    /// </summary>
    public readonly struct ActiveVehicleChanged
    {
        /// <summary>Stable <c>vehicle.*</c> id of the machine now being driven.
        ///
        /// <para>Nothing is published when the wheel is GIVEN UP, which mirrors the helm exactly: the
        /// camera keeps the last framing it was handed and <see cref="ControlModeChanged"/> is what moves
        /// it back to the on-foot step. A "no vehicle" signal would be a second way of saying the same
        /// thing, and two ways of saying it is how they come to disagree.</para></summary>
        public readonly string VehicleId;

        /// <summary>Her authored framing — <c>VehicleDef.CameraWorldHeightMeters</c>.</summary>
        public readonly float CameraWorldHeightMeters;

        public readonly IDriveSeat Seat;

        public ActiveVehicleChanged(string vehicleId, float cameraWorldHeightMeters, IDriveSeat seat = null)
        {
            Seat = seat;
            VehicleId = vehicleId;
            CameraWorldHeightMeters = cameraWorldHeightMeters;
        }
    }

    /// <summary>
    /// ⭐ <b>A tractor's fifth wheel has taken, or lost, a kingpin</b> — raised as the pin enters or
    /// leaves the slot, while the machine is being DRIVEN.
    ///
    /// <para><b>Why this exists at all.</b> Coupling is an act of backing, not a button — but the only
    /// thing that ever told a driver he had succeeded was a verb on the release handle, which is on
    /// FOOT. So the loop was: reverse, get out, walk round, read nothing, get back in. The owner, in
    /// play: <i>"i cannot get trailers to couple"</i>. This is the half of that he could not see.</para>
    ///
    /// <para><b>It is a fact about the MACHINE, not about the player</b>, and deliberately so. The
    /// hitch has no business knowing who is at the wheel — <c>DriveSeats</c> says as much in its own
    /// remark, that the player is not a claimant and the switcher owns "the player is driving". So the
    /// vehicle publishes what happened to it and the HUD, which already tracks
    /// <see cref="ActiveVehicleChanged"/> and <see cref="ControlModeChanged"/>, decides whether the
    /// player is the one who should be told. Rule 4: the vehicle names no surface.</para>
    /// </summary>
    public readonly struct TrailerCaptureChanged
    {
        /// <summary>Stable <c>vehicle.*</c> id of the tractor whose plate this is — the same id
        /// <see cref="ActiveVehicleChanged"/> carries, so a listener can tell "my truck" from any
        /// other in the yard without holding a reference to either.</summary>
        public readonly string VehicleId;

        /// <summary>The captured body's <c>vehiclemesh.*</c> id, or <c>null</c> when the pin has just
        /// LEFT the slot. Carried for tests and for a later "which trailer" line; nothing on the HUD
        /// reads it today, and it is a mesh id rather than an instance id because a towed body has no
        /// identity of her own to publish.</summary>
        public readonly string TrailerMeshId;

        /// <summary>True when a pin is in the slot and the release handle would couple her.</summary>
        public readonly bool Captured;

        public readonly string Instruction;
        public TrailerCaptureChanged(string vehicleId, string trailerMeshId, bool captured, string instruction = null)
        {
            VehicleId = vehicleId;
            TrailerMeshId = trailerMeshId;
            Instruction = instruction;
            Captured = captured;
        }
    }

    /// <summary>
    /// <b>Somebody worked a driver's door</b> (ADR 0035) — raised by the door's own
    /// <see cref="IInteractable"/> registration when the interact verb reaches it, and answered by whoever
    /// owns the control modes.
    ///
    /// <para><b>Why a signal and not a call.</b> The door is a Vehicles-lane component and the state
    /// machine is a Player-lane one; neither may name the other (rule 4). This is the same one-way Core
    /// handoff <see cref="TrapPlaced"/> makes between Fishing and Boats — the publisher states what
    /// happened, and does not care whether anything is listening. With nothing subscribed (an art scene, an
    /// EditMode fixture) working the door is simply a no-op rather than a null reference.</para>
    ///
    /// <para><b>It is a REQUEST.</b> The subscriber re-reads its own gates before honouring it — a blocked
    /// interaction gate, a machine that has stopped being drivable, a player who is not on their feet — so
    /// publishing this never itself puts anyone behind a wheel.</para>
    /// </summary>
    public readonly struct DriveSeatRequested
    {
        /// <summary>The seat being asked for. Never null from the door, but a subscriber must still test
        /// <see cref="IDriveSeat.IsAlive"/> before using it — see that interface's fake-null warning.</summary>
        public readonly IDriveSeat Seat;

        public DriveSeatRequested(IDriveSeat seat) { Seat = seat; }
    }

    /// <summary>The driver chose to get out or off. Whoever owns the seat decides where, as for the key.</summary>
    public readonly struct DriveSeatLeaveRequested { }

    /// <summary>
    /// Raised once, after a save has been loaded and its persistent player state has been re-applied to
    /// the live services (the clock seeked, the wallet brought to the saved balance, the owned fleet/
    /// licences/gear restored) — the "resume exactly where it was saved" signal (VS-08 load-restore).
    /// <para>Published by the composition root through <see cref="SaveRestore"/> after restore completes,
    /// so a lane that holds <em>derived</em> live state (e.g. the owned fleet re-granting its hulls) can
    /// re-sync from <see cref="ISaveService.Current"/> on a single, well-defined edge instead of polling.
    /// A new game raises it too (the loaded blob is just a fresh one), so subscribers have one code path.
    /// It carries no payload: consumers read what they need from <see cref="GameServices.Save"/>. The
    /// tide/wind/weather are NOT in scope — they are recomputed from <c>(worldSeed, gameTime)</c>, never
    /// restored (CLAUDE.md rule 5); only the clock + persistent player state are restored before this
    /// fires.</para>
    /// </summary>
    public readonly struct GameLoaded
    {
    }

    /// <summary>
    /// Where the player's control lives (trap arc Build 5 split the old binary on-foot/aboard model).
    /// <list type="bullet">
    ///   <item><see cref="OnFoot"/> — walking the coast; the walk controller drives.</item>
    ///   <item><see cref="Aboard"/> — <b>at the helm</b>, piloting: steering input is live, the walk is
    ///   frozen. The name is kept from the old binary model (least-breaking: every existing consumer
    ///   that read <c>Aboard</c> as "actively piloting" — camera boat-framing, propulsion audio, the
    ///   fleet's reframe-on-grant — stays correct unchanged).</item>
    ///   <item><see cref="OnDeck"/> — standing on the boat's deck as a walkable character (boarded, but
    ///   NOT at the helm). This is where boat/gear work happens (set a pot, haul a trap); steering is
    ///   dead. Boarding lands here; take the helm to get <see cref="Aboard"/>; disembark from here.</item>
    ///   <item><see cref="Driving"/> — <b>behind the wheel of a road vehicle</b> (ADR 0035): the fisher is
    ///   IN the cab, the truck's controller has the input, and the camera is on her. The land twin of
    ///   <see cref="Aboard"/>, and deliberately a state of its own rather than a reuse of it — every
    ///   consumer that reads <c>Aboard</c> means "piloting a BOAT" (the water framing, the propulsion
    ///   audio, the fleet's reframe-on-grant), and a truck answering yes to those would be wrong in each
    ///   one. You enter it from <see cref="OnFoot"/> at the door and leave it back to
    ///   <see cref="OnFoot"/> beside her; there is no deck-equivalent middle state, because a cab is a
    ///   seat rather than a place you walk about in.</item>
    /// </list>
    /// Values are append-only (the enum is a Core contract): OnDeck was appended so the numeric values
    /// of the two original states never shifted, and Driving is appended after it for the same reason.
    /// </summary>
    public enum ControlMode { OnFoot, Aboard, OnDeck, Driving }

    /// <summary>
    /// Raised when control switches between on-foot, on-deck and the helm (board / take the helm /
    /// step back / disembark). Lets the camera (App) retarget between the player and the boat WITHOUT
    /// the switcher referencing the camera — a Player/Boats-lane switcher can't reference App (that
    /// would be circular), so the handoff goes through Core. The boat's framing still arrives via
    /// <see cref="ActiveBoatChanged"/> on taking the helm.
    /// </summary>
    public readonly struct ControlModeChanged
    {
        public readonly ControlMode Mode;
        public ControlModeChanged(ControlMode mode) { Mode = mode; }
    }

    /// <summary>
    /// A short, transient, player-facing GREYBOX notice ("Pot set", "Too shallow here", "+5 herring
    /// bait") — the owner's on-screen feedback for the trap loop so he never needs the Unity Console.
    /// Published by gameplay systems (Fishing etc.) and rendered by whatever toast/dev overlay is
    /// listening (<c>DevToast</c> in the greybox) — the usual one-way Core handoff, so Fishing never
    /// references a UI class. Deliberately dumb (a string): this whole channel is scaffolding that the
    /// diegetic UI direction replaces later; nothing downstream may make gameplay decisions off it.
    /// </summary>
    public readonly struct DevNotice
    {
        public readonly string Text;
        public readonly bool ReplacesBoatNotice;
        public DevNotice(string text, bool replacesBoatNotice = false)
        {
            Text = text;
            ReplacesBoatNotice = replacesBoatNotice;
        }
    }

    /// <summary>
    /// Raised when a trap is dropped into the world (trap-fishing arc Build 3). The gameplay side
    /// (<c>Fishing</c>) owns the logical placed trap and its deterministic soak/catch; it publishes this so
    /// the <b>visual</b> side (<c>Boats</c>' buoy) can drop a bobbing buoy at the set position WITHOUT the
    /// two modules referencing each other — the same one-way Core handoff <see cref="BoatPurchased"/> uses
    /// (Fishing never references Boats, Boats never references Fishing). Keyed by the trap's stable
    /// <see cref="PlacedTrapDto.InstanceId"/> so the buoy can be matched and removed on
    /// <see cref="TrapRemoved"/>. Carries a plain position (Core stays engine-light — no GameObject handle).
    /// </summary>
    public readonly struct TrapPlaced
    {
        /// <summary>Stable per-instance id of the placed trap (matches its <see cref="PlacedTrapDto.InstanceId"/>).</summary>
        public readonly string InstanceId;
        /// <summary>World X of the set trap (where the buoy floats).</summary>
        public readonly float PosX;
        /// <summary>World Y of the set trap.</summary>
        public readonly float PosY;
        public TrapPlaced(string instanceId, float posX, float posY)
        {
            InstanceId = instanceId; PosX = posX; PosY = posY;
        }
    }

    /// <summary>
    /// Raised when a placed trap leaves the world — hauled up or cleared (trap-fishing arc Build 3). The
    /// buoy side listens to remove the matching buoy by <see cref="InstanceId"/>. The twin of
    /// <see cref="TrapPlaced"/>; same Core-mediated, one-way handoff.
    /// </summary>
    public readonly struct TrapRemoved
    {
        public readonly string InstanceId;
        public TrapRemoved(string instanceId) { InstanceId = instanceId; }
    }

    /// <summary>
    /// The stage of the manual trap-HAUL minigame (trap-fishing arc Build 4, redesigned Build 6) — haul WITH
    /// the swell (hold as she lifts, ease as she falls). Deliberately tiny and diegetic (the owner's low-HUD
    /// direction): the READ is the rope in the world (its taut/slack shape + a strain shudder) and a
    /// creak/strain audio cue, NOT a HUD bar. This enum + <see cref="TrapHaulState"/> let AUDIO (a creak groan
    /// that tightens with strain, a "good take" clunk) and any future diegetic listener react WITHOUT
    /// referencing the Fishing module — the same Core-mediated handoff the fishing fight uses
    /// (<see cref="FishingStateChanged"/>).
    /// </summary>
    public enum TrapHaulPhase
    {
        /// <summary>Not hauling — nothing to react to.</summary>
        Idle = 0,
        /// <summary>Laid alongside a pot, hauling with the swell — holding on the lift gains line toward the
        /// surface; holding through the drop strains and slips it back.</summary>
        Hauling = 1,
        /// <summary>The pot broke the surface — the catch is landing (a ready trap). A brief success beat.</summary>
        Surfaced = 2,
        /// <summary>Hauled a pot that hadn't soaked — it came up empty ("not ready yet"). Cozy no-op beat.</summary>
        Empty = 3,
    }

    /// <summary>
    /// A read-only snapshot of the live trap-haul minigame (Build 4, redesigned Build 6), published on
    /// <see cref="TrapHaulStateChanged"/> so audio/diegetic listeners can voice the STRAIN and the take
    /// without knowing the take maths or referencing Fishing. Carries the diegetic reads: how taut/strained
    /// the rope is, how far the pot has been hauled, and whether the player is currently taking line well on
    /// the lift (a good take) — enough for a creak that tightens with strain and a satisfying clunk on a good
    /// take. Value struct (no GC).
    /// </summary>
    public readonly struct TrapHaulState
    {
        public readonly TrapHaulPhase Phase;
        /// <summary>0..1 rope strain — the diegetic "how hard is she pulling" read (calm ≈ 0, gale ≈ 1, and it
        /// spikes when you hold THROUGH a drop and fight the loading rope).</summary>
        public readonly float Strain01;
        /// <summary>0..1 haul progress — 0 on the bottom, 1 as the pot breaks the surface.</summary>
        public readonly float Line01;
        /// <summary>True while the player is taking line WELL ON THE LIFT (a clean, gaining take) — the "good
        /// take" clunk cue. False on idle ticks, on a slack pawl, and while fighting/slipping on a drop. (Kept
        /// as <c>PullOnBeat</c> for the append-only Core contract; the meaning is now "a good take on the
        /// lift".)</summary>
        public readonly bool PullOnBeat;
        /// <summary>World X of the hauled pot's BUOY — appended (the Core contract grows append-only) so a
        /// diegetic listener can point AT the worked buoy without referencing Fishing: the deck hauler's
        /// sprite faces it (flipX), audio could pan a creak toward it. (0,0) when idle / no live haul —
        /// only meaningful while <see cref="Phase"/> is <see cref="TrapHaulPhase.Hauling"/>.</summary>
        public readonly float BuoyX;
        /// <summary>World Y of the hauled pot's buoy (see <see cref="BuoyX"/>).</summary>
        public readonly float BuoyY;

        public TrapHaulState(TrapHaulPhase phase, float strain01, float line01, bool pullOnBeat)
            : this(phase, strain01, line01, pullOnBeat, 0f, 0f)
        {
        }

        public TrapHaulState(TrapHaulPhase phase, float strain01, float line01, bool pullOnBeat,
                             float buoyX, float buoyY)
        {
            Phase = phase;
            Strain01 = strain01;
            Line01 = line01;
            PullOnBeat = pullOnBeat;
            BuoyX = buoyX;
            BuoyY = buoyY;
        }

        /// <summary>The idle snapshot (not hauling).</summary>
        public static TrapHaulState Idle => new TrapHaulState(TrapHaulPhase.Idle, 0f, 0f, false);
    }

    /// <summary>Raised on each meaningful beat of the trap-haul minigame (a pull, the surface, going idle) so
    /// audio can voice the strain/clunk. Payload is a value struct (no GC). The twin of
    /// <see cref="FishingStateChanged"/> for the trap haul.</summary>
    public readonly struct TrapHaulStateChanged
    {
        public readonly TrapHaulState State;
        public TrapHaulStateChanged(TrapHaulState state) { State = state; }
    }

    // =====================================================================================
    //  RESTING — the player's own bed, and the manual save it offers
    // =====================================================================================

    /// <summary>
    /// <b>The player has asked to turn in at their own bed</b> — the manual save entry point, and the
    /// first one the game has had (every write until now was an autosave on suspend/quit, or the
    /// shell's own).
    ///
    /// <para><b>Why a signal and not a call on <see cref="ISaveService"/>.</b> The World lane could
    /// legally reach <c>GameServices.Save.Save()</c> — it is a Core interface, so rule 4 is satisfied
    /// either way — but a bed is not a save button. What the owner ruled is a diegetic beat: you walk
    /// to the bed, you lie down, the day is kept. That beat wants a fade, later an animation
    /// (<c>Fisher_sleep</c>), and eventually a "slept until morning" clock move — none of which the
    /// bed should own and none of which belong in the save service either. A signal is the seam those
    /// arrive on: the bed states the INTENT, and whoever is presenting the game answers it. It also
    /// means the bed is EditMode-testable with no save service in the scene at all.</para>
    ///
    /// <para>Answered by <see cref="RestSaveResponder"/>, which is what actually writes.</para>
    /// </summary>
    public readonly struct RestSaveRequested
    {
        /// <summary>Where the player is turning in, for the notice ("your bed at Ginny's"). Never null;
        /// may be empty, which reads as an unnamed bed.</summary>
        public readonly string Place;

        /// <summary>
        /// <b>Where the player will wake</b> — the spot they are standing on to turn in, world metres.
        ///
        /// <para><b>Their own position, not the bed's, and that is the whole trick.</b> A bed's transform
        /// is the middle of its footprint, so waking there is waking in the mattress; an offset from it
        /// would be a tuned number guessing at furniture and partitions the save system cannot see (rule
        /// 6). The player, meanwhile, is standing on floor they walked to and is within the bed's own
        /// reach by construction — so "feet at the bedside" is not computed at all, it is simply read.
        /// It is also the SAME quantity the wake will write back (the player transform's position), which
        /// keeps this off the project's most-repeated rake: never compute one number two ways.</para>
        /// </summary>
        public readonly UnityEngine.Vector2 WakePosition;

        /// <summary>
        /// Which STOREY they are turning in on — 0 the ground floor and everywhere outdoors, 1 the floor
        /// above (<c>BuildingInterior.Level</c>'s ladder).
        ///
        /// <para>Load-bearing, not decoration: ADR 0036 made a second storey a LAYER over the same
        /// footprint, and the one authored player bed sits directly above the room you walk into. Without
        /// this the wake lands on the ground floor at the bedroom's coordinates.</para>
        /// </summary>
        public readonly int WakeLevel;

        /// <summary>
        /// <b>This rest records NO wake spot: a reload wakes at the authored spawn</b> — appended
        /// 2026-11-14 for the bunk aboard a boat (ADR 0037, dated note).
        ///
        /// <para><b>Why a bunk cannot leave an anchor.</b> The save stores no boat position, so a spot on
        /// a cabin sole is a spot in open water the moment the file is reloaded. And the anchor already in
        /// the file (last night's bed ashore) is no better: it would wake the player in a bed they did not
        /// sleep in. So the responder FORGETS the anchor for a rest like this, and the reload wakes where
        /// a fresh game does, never in the sea.</para>
        ///
        /// <para><b>Named for the exception, so the default is the old behaviour.</b> A readonly struct's
        /// <c>default</c> carries <c>false</c> in every bool, so a field that read "keeps the anchor" would
        /// silently forget it for any request built without a constructor. False here is the bed ashore,
        /// exactly as it was.</para>
        /// </summary>
        public readonly bool WakesAtSpawn;

        /// <summary>The full request: where you are turning in, where you will wake, and on which
        /// storey.</summary>
        public RestSaveRequested(string place, UnityEngine.Vector2 wakePosition, int wakeLevel)
            : this(place, wakePosition, wakeLevel, false) { }

        /// <summary>The full request plus whether it records a wake spot at all — see
        /// <see cref="WakesAtSpawn"/>. A bunk aboard passes <c>true</c>; every bed ashore takes the
        /// three-argument shape and keeps its anchor.</summary>
        public RestSaveRequested(string place, UnityEngine.Vector2 wakePosition, int wakeLevel,
                                 bool wakesAtSpawn)
            : this(place, wakePosition, wakeLevel, wakesAtSpawn, "", false, "", UnityEngine.Vector2.zero, 0f) { }

        /// <summary>
        /// A bed ashore that names itself (<paramref name="bedId"/>, its stable fixture id), so the save
        /// can record WHICH bed (owner ruling 2026-11-15, save v20).
        /// </summary>
        public RestSaveRequested(string place, UnityEngine.Vector2 wakePosition, int wakeLevel, string bedId)
            : this(place, wakePosition, wakeLevel, false, bedId, false, "", UnityEngine.Vector2.zero, 0f) { }

        /// <summary>
        /// The full request, aboard or ashore. A bunk passes <paramref name="aboard"/> true with the boat's
        /// hull id and its root's pose in the current region's frame, so the save records where she lay
        /// (<see cref="SleepPlace"/>). <paramref name="wakesAtSpawn"/> keeps its old meaning: forget the
        /// place entirely.
        /// </summary>
        public RestSaveRequested(string place, UnityEngine.Vector2 wakePosition, int wakeLevel,
                                 bool wakesAtSpawn, string bedId, bool aboard, string boatHullId,
                                 UnityEngine.Vector2 boatPosition, float boatRotationDegrees)
        {
            Place = place ?? "";
            WakePosition = wakePosition;
            WakeLevel = wakeLevel;
            WakesAtSpawn = wakesAtSpawn;
            BedId = bedId ?? "";
            Aboard = aboard;
            BoatHullId = aboard ? boatHullId ?? "" : "";
            BoatPosition = aboard ? boatPosition : UnityEngine.Vector2.zero;
            BoatRotationDegrees = aboard ? boatRotationDegrees : 0f;
        }

        /// <summary>The bed's or bunk's stable fixture id; empty when the caller did not name it.
        /// Appended 2026-11-15 (save v20).</summary>
        public readonly string BedId;

        /// <summary>True for a bunk aboard a boat: <see cref="BoatHullId"/>, <see cref="BoatPosition"/>
        /// and <see cref="BoatRotationDegrees"/> then say where she lay. Appended 2026-11-15; false (a
        /// bed ashore) is the default, so every older caller keeps its meaning.</summary>
        public readonly bool Aboard;

        /// <summary>The hull id of the boat slept aboard. Empty ashore.</summary>
        public readonly string BoatHullId;

        /// <summary>The boat root's position in the current region's frame. Zero ashore.</summary>
        public readonly UnityEngine.Vector2 BoatPosition;

        /// <summary>The boat root's rotation about Z, degrees, as its transform held it. Zero ashore.</summary>
        public readonly float BoatRotationDegrees;

        /// <summary>
        /// A request that names no wake spot — the shape this signal had before there was one.
        ///
        /// <para>Kept because it is honest rather than merely compatible: a caller that cannot say where
        /// the player is standing must not get to invent it, and <see cref="UnityEngine.Vector2.zero"/>
        /// is a real place on the map. The responder treats a rest with no live region as one that
        /// records nothing and still writes the file, so such a request saves the day exactly as it
        /// always did and leaves the anchor alone.</para>
        /// </summary>
        public RestSaveRequested(string place) : this(place, UnityEngine.Vector2.zero, 0) { }
    }

    /// <summary>
    /// <b>The player last slept in a region other than the one the game booted into</b> (owner ruling
    /// 2026-11-15: "Reloading restarts the day where you last slept"). Published once by
    /// <see cref="RestWakeRestorer"/> on load, in place of moving the player, carrying the whole
    /// <see cref="SleepPlace"/>. It is the REQUEST seam for the travel rig: whoever owns region loading
    /// answers it by loading <see cref="SleepPlace.Anchor"/>'s region and then placing the player (and,
    /// aboard, the boat) from the place. Until a subscriber exists the request goes unanswered and the
    /// player wakes at the booted region's spawn with the save untouched, which is exactly the behaviour
    /// before this signal existed.
    /// </summary>
    public readonly struct SleepPlaceWakeRequested
    {
        public readonly SleepPlace Place;
        /// <summary>Why the restorer could not apply the place itself: the region differs, or the place
        /// is aboard a boat it cannot position.</summary>
        public readonly bool OtherRegion;
        public SleepPlaceWakeRequested(in SleepPlace place, bool otherRegion)
        {
            Place = place;
            OtherRegion = otherRegion;
        }
    }

    /// <summary>
    /// <b>The player has just been put back where they went to sleep</b> — published by
    /// <see cref="RestWakeRestorer"/> once, on load, AFTER it has moved the player rig to the anchor
    /// (ADR 0037). Not published when there is no anchor, when the anchor belongs to another region, or
    /// when there is no player to move: it says a wake HAPPENED, so nothing may fire it speculatively.
    ///
    /// <para><b>What it is for.</b> The position is already applied by the time this lands — the signal
    /// exists for what Core cannot do itself, which is everything about the BUILDING the player woke up
    /// in. <c>BuildingInterior</c> lives in World and owns the storey ladder; it answers this by opening
    /// on the storey the anchor names, so a player who slept upstairs wakes upstairs. Core states where
    /// the player is; whoever owns the room decides what that means — the same seam
    /// <see cref="OutfitChanged"/> uses to re-skin the fisher without Core knowing what a sprite
    /// is.</para>
    ///
    /// <para>It is also the natural place for the beats this feature will grow: a fade up from black, a
    /// "morning" line, the <c>Fisher_sleep</c> animation playing out its last frames. None of them
    /// belong to the save system, and every one of them wants exactly this edge.</para>
    /// </summary>
    public readonly struct PlayerWokeAt
    {
        /// <summary>Where the player was put, in full — region, storey and position. Always
        /// <see cref="RestAnchor.IsSet"/>, because an unset anchor is never applied.</summary>
        public readonly RestAnchor Anchor;
        public PlayerWokeAt(in RestAnchor anchor) { Anchor = anchor; }
    }

    /// <summary>
    /// <b>The outcome of a save the player ASKED for</b>, so a surface can say so. Raised only for a
    /// requested save (<see cref="RestSaveRequested"/>) — the silent autosaves on suspend and quit
    /// stay silent, because a toast nobody asked for during a background is noise.
    ///
    /// <para><see cref="Ok"/> false is a real and expected outcome, not only a fault: a save requested
    /// while the shell is at the title is refused by the service's own write gate. The reason is
    /// player-facing prose.</para>
    /// </summary>
    public readonly struct GameSaved
    {
        /// <summary>True if a blob actually reached the disk.</summary>
        public readonly bool Ok;
        /// <summary>Player-facing prose for what happened. Never null.</summary>
        public readonly string Reason;
        public GameSaved(bool ok, string reason) { Ok = ok; Reason = reason ?? ""; }
    }

    /// <summary>
    /// <b>The player has opened a wardrobe.</b> Published by the wardrobe fixture and answered by the
    /// character-customization lane when it lands; until then nothing subscribes and the fixture's own
    /// <see cref="DevNotice"/> is the whole of the feedback.
    ///
    /// <para><b>Why the signal exists before its consumer.</b> The wardrobe is placed and interactable
    /// in this PR and wired to customization in the next one. Publishing into an empty room is the
    /// cheapest possible seam between the two — the customization PR subscribes and changes nothing
    /// here — and it is exactly what <see cref="Interactables"/> does for a region with no fixtures:
    /// an unanswered signal is a valid state, not a fault.</para>
    /// </summary>
    public readonly struct WardrobeRequested
    {
        /// <summary>Which wardrobe — the fixture's <see cref="IInteractable.Id"/>, so a later
        /// consumer can tell the player's own from one in a shop.</summary>
        public readonly string FixtureId;
        public WardrobeRequested(string fixtureId) { FixtureId = fixtureId ?? ""; }
    }

    // =====================================================================================
    //  THE WARDROBE — what the player is wearing
    // =====================================================================================

    /// <summary>
    /// <b>The player has changed clothes.</b> Published by <see cref="OutfitLocker.Wear(string)"/>
    /// after the choice is persisted, and answered by whoever is drawing the fisher.
    ///
    /// <para><b>Why a signal rather than the picker setting a material.</b> The recolour is a palette
    /// swap on the player's own renderer (ADR 0029), which lives in the Art lane; the picker lives in
    /// UI and the wardrobe fixture in World. None of the three may reference the others (rule 4), and
    /// none of them should have to know how many renderers a fisher has — today the on-foot sprite,
    /// tomorrow a deck rider and a mirror's preview. Core states WHAT is worn; presentation answers
    /// with HOW. It is the shape <c>ActiveBoatChanged</c> already uses to move a hull's paint.</para>
    ///
    /// <para>Raised only on a real change (re-picking what is already on publishes nothing), so a
    /// subscriber may treat every one of these as work worth doing.</para>
    /// </summary>
    public readonly struct OutfitChanged
    {
        /// <summary>The <c>CharacterOutfitDef</c> id now worn. Never null; EMPTY means the outfit the
        /// sheets were baked in, which is a real answer and not an absence.</summary>
        public readonly string OutfitId;

        public OutfitChanged(string outfitId) { OutfitId = outfitId ?? ""; }
    }

    /// <summary>
    /// <b>Show the player wearing this, without deciding that they own the choice.</b> Published by the
    /// wardrobe picker as the highlight moves, and answered by whoever is drawing the fisher — the same
    /// subscriber, the same code path and the same refusals as <see cref="OutfitChanged"/>.
    ///
    /// <para><b>Why a second signal rather than reusing <see cref="OutfitChanged"/>.</b> Because they say
    /// different things, and exactly one of them is durable. <see cref="OutfitChanged"/> is published by
    /// <c>OutfitLocker.Wear</c> AFTER the save is written, so a subscriber may treat it as settled: this
    /// is what the player owns, and what a reload will bring back. A preview is the opposite — it is true
    /// only until the picker closes, and it must never reach the save. Overloading one signal to carry
    /// both would mean every future subscriber (a mirror, a shop's changing room, an NPC who remarks on
    /// your coat) having to ask which kind it just got, and getting that wrong would persist a colour the
    /// player was only looking at.</para>
    ///
    /// <para><b>The revert is a preview too.</b> Cancelling re-publishes this with the SAVED id rather
    /// than reaching for a separate undo path, so there is one way for a preview to end and it is the
    /// same way it began. An empty id is the baked look, exactly as everywhere else.</para>
    /// </summary>
    public readonly struct OutfitPreviewRequested
    {
        /// <summary>The <c>CharacterOutfitDef</c> id to DRAW. Never null; EMPTY means the outfit the
        /// sheets were baked in. Persisted by nobody — see the type summary.</summary>
        public readonly string OutfitId;

        public OutfitPreviewRequested(string outfitId) { OutfitId = outfitId ?? ""; }
    }

    // =====================================================================================
    //  THE PLAYER'S LOOK — the recipe the builder draws (character PR 2b, ADR 0051)
    // =====================================================================================

    /// <summary>
    /// <b>The player's recipe changed, and the save already holds it.</b> Published by
    /// <see cref="IPlayerAppearance.Commit"/> AFTER the write, only on a real change, and answered by
    /// whoever draws the player's mesh (ashore, aboard, at the helm): the builder resolves the recipe
    /// and the drawing side recolours. The picker never sets a material (rule 4, ADR 0029); this is the
    /// <see cref="OutfitChanged"/> shape for the whole body.
    ///
    /// <para><b>The player only, and no figure key</b> (ADR 0044 §9.3): the cast keeps its ten baked
    /// defs, and a presentation key is never saved.</para>
    /// </summary>
    public readonly struct PlayerAppearanceChanged
    {
        /// <summary>A copy of the recipe now kept. Never null; EMPTY means the body as baked.</summary>
        public readonly CharacterRecipe Recipe;

        public PlayerAppearanceChanged(CharacterRecipe recipe)
        {
            Recipe = recipe != null ? recipe.Clone() : new CharacterRecipe();
        }
    }

    /// <summary>
    /// <b>Show the player built from this recipe, without keeping it.</b> Published by
    /// <see cref="IPlayerAppearance.Preview"/>, and again by <see cref="IPlayerAppearance.CancelPreview"/>
    /// with the committed recipe, so a preview ends the way it began (the
    /// <see cref="OutfitPreviewRequested"/> reasoning). Answered by the same subscriber, on the same path,
    /// with the same refusals as <see cref="PlayerAppearanceChanged"/>. Persisted by nobody.
    /// </summary>
    public readonly struct PlayerAppearancePreviewRequested
    {
        /// <summary>A copy of the recipe to DRAW. Never null; EMPTY means the body as baked.</summary>
        public readonly CharacterRecipe Recipe;

        public PlayerAppearancePreviewRequested(CharacterRecipe recipe)
        {
            Recipe = recipe != null ? recipe.Clone() : new CharacterRecipe();
        }
    }

    // =====================================================================================
    //  THE NOTEBOOK — the book she carries
    // =====================================================================================

    /// <summary>
    /// <b>Take the notebook out, or put it away.</b> A toggle, not an open: the same request from the
    /// same control both opens and shuts the book, because that is what reaching for a book you are
    /// already holding means.
    ///
    /// <para><b>Why a signal and not a call.</b> The book is drawn by <c>NotebookPresenter</c> in
    /// World; the control that asks for it is a row on the pause menu, in UI. Neither module may
    /// reference the other (rule 4), so Core states WHAT was asked and World answers with HOW — the
    /// shape <see cref="WardrobeRequested"/> already uses for the same reason.</para>
    ///
    /// <para><b>⚠️ It carries no key, because there is no key to carry.</b> The dev-key ledger is
    /// spent A-Z, so the book deliberately binds NOTHING new: it rides controls that already exist.
    /// Anything that can reach the player - a menu row, a desk, a later world fixture - publishes
    /// this, and the book neither knows nor cares which did.</para>
    /// </summary>
    public readonly struct NotebookRequested
    {
        /// <summary>Where the request came from, for flavour and for tests — a menu row, a fixture id.
        /// Never null; EMPTY means "no particular place", which is a real answer.</summary>
        public readonly string SourceId;

        public NotebookRequested(string sourceId) { SourceId = sourceId ?? ""; }
    }

    /// <summary>
    /// <b>THE PLAYER IS BEING CARRIED ON SOMEBODY ELSE'S DECK</b> — a passenger on a passage, rather
    /// than a hand working her own boat.
    ///
    /// <para><b>Why this is not already knowable.</b> <see cref="ControlModeChanged"/> with
    /// <see cref="ControlMode.OnDeck"/> says "she is standing on planking", and that one sentence
    /// currently has to serve two situations that want opposite things from the camera. Boarding your
    /// own boat at a wharf is DECK WORK — pots, bait, the rail — and the owner ruled the view a step
    /// closer for it. Riding a skipper's cape islander in through a buoyed fairway is a PASSAGE, and a
    /// deck-work framing there shows half a hull and none of the water she is crossing: it was the
    /// first thing the owner said about the St Peters opening.</para>
    ///
    /// <para>So this carries the one bit that separates them, and whoever is doing the carrying is the
    /// only thing that knows it. A subscriber may treat it as a statement about the PLAYER, not about
    /// any particular boat — the hull's own framing arrives, as it always has, on
    /// <see cref="ActiveBoatChanged"/>.</para>
    /// </summary>
    public readonly struct CarriedAboardChanged
    {
        /// <summary>True while she is a passenger on a deck she does not command; false the moment she
        /// is put down — including a passage cut short.</summary>
        public readonly bool Carried;

        public CarriedAboardChanged(bool carried) { Carried = carried; }
    }
}
