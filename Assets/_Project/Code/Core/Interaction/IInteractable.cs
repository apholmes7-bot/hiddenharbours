using System;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>Where the actor must be for a candidate to be workable.</b> A flags enum rather than a single
    /// <see cref="ControlMode"/> because most things are workable from exactly one place (a shore fixture
    /// wants you on your feet) but some will be workable from two (a deck bucket you can reach from the
    /// deck AND from the wharf you are standing on).
    ///
    /// <para>Values are <b>append-only</b> — this is a Core contract and a registrant's declared context is
    /// data. Add a new place by adding a bit; never renumber the ones already spent.</para>
    /// </summary>
    [Flags]
    public enum InteractContext
    {
        /// <summary>Nothing — a candidate declaring this can never resolve. Useful as an explicit "off".</summary>
        None = 0,
        /// <summary>On your own two feet, ashore or wading.</summary>
        OnFoot = 1 << 0,
        /// <summary>Standing on a boat's deck (<see cref="ControlMode.OnDeck"/>).</summary>
        OnDeck = 1 << 1,
        /// <summary>At the helm (<see cref="ControlMode.Aboard"/>). See <see cref="InteractVerb"/> for why
        /// nothing can resolve here yet — E at the helm means "step back onto the deck" and the switcher
        /// answers it before the verb is ever consulted.</summary>
        AtHelm = 1 << 2,
        /// <summary>Behind the wheel of a road vehicle (<see cref="ControlMode.Driving"/>, ADR 0035).
        /// Unreachable today for exactly the reason <see cref="AtHelm"/> is, and by the same construction:
        /// the interact press in the cab means "get out", and the switcher answers it before the verb is
        /// consulted. The bit exists so the enum stays append-only when that changes — and because the
        /// mode→context mapping must have somewhere honest to send a driver, rather than reporting them as
        /// standing at a boat's helm.</summary>
        Driving = 1 << 3,
        /// <summary>Every place there is. Convenience only — prefer naming the places you mean. Note that
        /// two of the four are unreachable by construction (see <see cref="AtHelm"/>,
        /// <see cref="Driving"/>), so this is in practice "on foot or on deck" plus room to grow.</summary>
        Anywhere = OnFoot | OnDeck | AtHelm | Driving,
    }

    /// <summary>
    /// The named rungs of the candidate ladder, so a registrant declares an <i>intent</i> rather than a
    /// magic number (rule 6). They are plain ints on purpose: the gaps are there so a later rung can land
    /// between two of these without renumbering anything a scene already serialized.
    /// </summary>
    public static class InteractPriority
    {
        /// <summary>
        /// Something that takes the press only when nothing else in reach wants it: setting down the
        /// shopping bag in his hand. Every other rung outranks it, so at a shelf the press buys and at a
        /// bed the press sleeps. A thing on this rung is also never a row of the chooser beside something
        /// else (<see cref="InteractChoiceList"/>): a list at every fixture because a bag is in hand would
        /// be a tax on carrying it.
        /// </summary>
        public const int LastResort = -100;

        /// <summary>A deck container's lid: yields to doors, fuel work and every other fixture.
        /// Helm stations are resolved before this candidate ladder.</summary>
        public const int DeckStorage = -10;

        /// <summary>A berth aboard (<c>BoatBunk</c>, 2026-11-14): yields to her doors and every other
        /// fixture, so a bunk beside a cabin door can never take the press meant for the door; outranks
        /// a deck container's lid, because standing at a bunk you meant the bunk.</summary>
        public const int Berth = -5;

        /// <summary>A thing bolted to the world that you walk up to and work — the seawater spot, Ginny's
        /// freezer, a shop counter. The default rung.</summary>
        public const int Fixture = 0;

        /// <summary>A loose object lying about that you can pick up — a pail, a fuel can, a coil of rope.
        /// Outranks a fixture because if you are standing over both, the thing at your feet is the thing
        /// you meant.</summary>
        public const int Portable = 10;

        /// <summary>Something already in your hands, which you are putting down / using. Outranks both:
        /// what you are carrying is always the most specific answer to "act".</summary>
        public const int Held = 20;

        /// <summary>
        /// A loose thing at your feet that your FREE hand could take right now, while the other hand
        /// already holds something (owner playtest 2026-12-05: "i couldnt carry a shovel and bucket with
        /// clams at the same time").
        ///
        /// <para><b>Why this outranks <see cref="Held"/>.</b> The same inversion
        /// <see cref="ToolTarget"/> fixes, one rung lower. With the shovel held (20) and the bucket on the
        /// sand (10), E meant "put the shovel down" every time, so a second thing could never be picked up
        /// while holding the first and the second hand was unreachable. "Take this into the hand that is
        /// free" is more specific than "put down what you hold". Put-down is still one pace away: step out
        /// of the loose thing's reach, as with a work-site.</para>
        ///
        /// <para>A loose thing claims this rung only through <see cref="CarryRung.Loose"/>, which says
        /// yes when the hands would take it, and ALSO when it needs both hands and one is busy, so the
        /// press answers "That one needs both hands." instead of silently setting the held thing down.
        /// With both hands full it stays <see cref="Portable"/>: the press sets a held thing down, and the
        /// line says the hands were full.</para>
        /// </summary>
        public const int Takeable = 25;

        /// <summary>
        /// A work-site that the tool ALREADY IN YOUR HANDS operates — a bared clam hole with the shovel
        /// held, and later a bench, a net, a rack.
        ///
        /// <para><b>Why this outranks <see cref="Held"/>, which reads backwards at first glance.</b>
        /// Without it, carrying is a trap: the shovel reports <c>Held</c> (20), a clam hole is a fixture
        /// (0), so E standing on a bared hole with the shovel in your hands means "put the shovel down" —
        /// and digging becomes IMPOSSIBLE the moment you are holding the thing you dig with. The ladder
        /// ranks by SPECIFICITY, and "use the thing you are holding on the thing right in front of you" is
        /// more specific than "put the thing you are holding down". Put-down is the general fallback, and
        /// you still get it the honest way: <b>step out of the work-site's reach</b>, which is a pace, and
        /// is what a person does before setting a shovel on the sand.</para>
        ///
        /// <para><b>The obligation this puts on a registrant.</b> A <c>ToolTarget</c> candidate MUST gate
        /// <see cref="IInteractable.IsAvailable"/> on the tool actually being held. A work-site that
        /// claimed this rung unconditionally would outrank the held thing forever and you could never put
        /// anything down near it — the inversion, re-created one rung higher.</para>
        /// </summary>
        public const int ToolTarget = 30;

        /// <summary>A fish in his hand, while there is room for it on him: its own short list (put it in the
        /// bucket, set it down, let it go) answers before the thing he is standing beside.</summary>
        public const int CatchInHand = 32;

        /// <summary>A container he has walked up to that will take what he is holding: nearer to hand than the
        /// bucket on his belt.</summary>
        public const int NearContainer = 35;
    }

    /// <summary>
    /// <b>A thing the one interact verb can act on</b> — the Core seam behind M2-39.
    ///
    /// <para><b>What problem this actually solves.</b> The dev key ledger is spent: every letter A–Z is
    /// claimed across four binding styles, so a feature that wants a button has nowhere to go. Everything
    /// that has wanted one lately has instead bolted a private <c>Update()</c> onto whatever key looked
    /// free and hand-asserted that its range does not overlap anyone else's — see <c>GinnyFreezer</c> and
    /// <c>WetBucketPoint</c>, which share <c>F</c> "the WorldInteractor precedent, ranges don't overlap".
    /// That invariant is asserted in a comment and checked by nobody. This interface replaces it: a
    /// candidate declares where it can be worked, how near you must be and how specific it is, and
    /// <see cref="InteractResolver"/> — one pure function — decides which single one the press belongs to.
    /// <b>New features register a candidate; they do not bind a key.</b></para>
    ///
    /// <para><b>Why an interface and not a struct of positions.</b> The same reason
    /// <see cref="IMooringCleat"/> is one: a candidate MOVES (a pail on a rocking deck) and its
    /// availability changes (a freezer you have already emptied). Both are read fresh at the moment the
    /// verb resolves. Baking either would re-open the hand-transcribed-constant failure the deck sidecars
    /// were built to close.</para>
    ///
    /// <para><b>Registration is scene-scoped</b> (<see cref="Interactables"/>) — register on enable,
    /// relinquish on disable, exactly as <see cref="IStandableSurface"/> and <see cref="IMooringCleat"/>
    /// do. An empty registry means "nothing here to act on", which is a valid answer and not a fault: with
    /// nothing registered the verb resolves nothing and every pre-existing INTERACT behaviour is reached
    /// unchanged.</para>
    ///
    /// <para><b>Nothing here is presentation.</b> A candidate says what it IS, never how it looks. The
    /// highlight (M2-39's other half, art-pipeline's) rides <see cref="InteractCandidateChanged"/> and
    /// matches on <see cref="Id"/> — so the interaction lane never references a renderer and the art lane
    /// never references a registrant (rule 4). <see cref="VerbLabel"/> is not an exception to that: it is
    /// what the thing OFFERS, in words, which only the thing can know — it carries no font, no colour, no
    /// position and no key name, and the popup that draws it is a subscriber like any other.</para>
    /// </summary>
    public interface IInteractable
    {
        /// <summary>
        /// Stable id, for diagnostics, for the art highlight to match on, and — load-bearing — as the LAST
        /// tie-break in <see cref="InteractResolver"/>, so that two candidates that are otherwise exactly
        /// equal are separated by something deterministic rather than by which one happened to enable
        /// first.
        ///
        /// <para><b>Ids must be unique among live registrants.</b> Two registrants sharing an id make the
        /// resolver's ordering non-total, and registration order decides between them — the one
        /// non-determinism in the whole seam, and it is an authoring error, not a design allowance. Follow
        /// the <see cref="IMooringCleat.Id"/> convention: <c>fixture.st_peters.wet_bucket</c>.</para>
        /// </summary>
        string Id { get; }

        /// <summary>
        /// <b>What the player is offered, in words</b> — the one line the interaction popup shows when this
        /// is the candidate: "Sleep", "Open the wardrobe", "Dig", "Pick up the shovel".
        ///
        /// <para><b>Why the candidate owns its own words.</b> The owner's 2026-08-19 ruling replaced every
        /// floating "E: …" prompt with a single small popup that names the interaction on the thing you are
        /// FACING. Something has to say what a bed offers, and the only honest author is the bed: a lookup
        /// table keyed on <see cref="Id"/> would be a second place to edit for every new registrant and a
        /// silent blank for every one that forgot. This is a required member for exactly that reason —
        /// a new candidate cannot compile without answering "and what does it say?".</para>
        ///
        /// <para><b>Say the ACTION, not the key.</b> There is one interact key and the popup never names
        /// it; "E: Sleep" is the plain-text habit being retired. Present tense, no trailing punctuation, a
        /// few words at most — it is read at a glance from the corner of the screen, and
        /// <c>InteractPopupLayout</c> trims anything longer rather than wrapping.</para>
        ///
        /// <para><b>Read LIVE, like <see cref="WorldPosition"/>.</b> A carriable answers "Pick up the pail"
        /// or "Set the pail down" depending on whose hands it is in, and the popup follows because it is
        /// asked again whenever the offer changes.</para>
        ///
        /// <para><b>Null or empty is legal and means "offer nothing".</b> The candidate still resolves and
        /// still acts — this governs only whether the player is TOLD about it. That is the right answer for
        /// a candidate that is purely a fallback, and it keeps the popup from advertising machinery.</para>
        /// </summary>
        string VerbLabel { get; }

        /// <summary>Where the thing is right now, in world metres. Read LIVE — a pail on a deck moves with
        /// the hull under it.</summary>
        Vector2 WorldPosition { get; }

        /// <summary>How close the actor must be, in metres, measured horizontally from
        /// <see cref="WorldPosition"/>. This is the candidate's own reach, not a global one: a bench you
        /// lean over and a rope you must be standing on are not the same distance.</summary>
        float ReachMeters { get; }

        /// <summary>How specific this candidate is — see <see cref="InteractPriority"/>. Higher wins
        /// outright, before distance is even looked at.</summary>
        int Priority { get; }

        /// <summary>Where the actor must be for this to be workable at all (a flags set — see
        /// <see cref="InteractContext"/>).</summary>
        InteractContext Contexts { get; }

        /// <summary>
        /// True if the actor must be FACING this to work it (the spec's "nearest in a forward arc").
        ///
        /// <para>False means omnidirectional: in reach is enough. That is the right answer for anything you
        /// operate by standing at it rather than by looking at it, and it is what lets an existing
        /// proximity-only interaction migrate onto this seam with <b>no</b> behaviour change — which is
        /// exactly how <c>WetBucketPoint</c> came across.</para>
        /// </summary>
        bool RequiresFacing { get; }

        /// <summary>
        /// The candidate's own gate: false removes it from consideration entirely, so it is neither
        /// resolved nor highlighted.
        ///
        /// <para><b>This is not "would the action succeed?".</b> A freezer with nothing in it is still
        /// AVAILABLE — press it and it says so, which is the cozy refusal (P5) and is what the pre-seam
        /// F-key components already did. Return false only when the thing genuinely is not a thing to act
        /// on right now (a trap that is not aboard, a door that is not there).</para>
        /// </summary>
        bool IsAvailable { get; }

        /// <summary>Do the thing. Called at most once per press, on exactly one candidate, by
        /// <see cref="InteractVerb"/>.</summary>
        void Interact(in InteractActor actor);
    }
}
