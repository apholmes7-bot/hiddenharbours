using System;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>A villager angler, read by pull</b> (ADR 0053 §11). An NPC never publishes
    /// <see cref="FishingStateChanged"/>: that event is the one player's (HUD, audio, animator, presenter),
    /// and a villager's bite must not ring the player's bell. Instead his stand answers the same Core
    /// snapshot, <see cref="FishingState"/>, each frame, so the shared line, splash, surfaced fish and fish in
    /// hand speak the vocabulary they already speak. A function of the clock (rule 5), never saved.
    ///
    /// FLAG lead-architect: new Core contract (the angler feed).
    /// </summary>
    public interface IAnglerStand
    {
        /// <summary>
        /// True while he is fishing this frame. <paramref name="state"/> is his fishing state;
        /// <paramref name="secondsInPhase"/> the seconds since its phase began, on the figure's clock
        /// (<see cref="IGameClock.FlowSeconds"/>). False when he is not fishing (resting, talking, away).
        /// </summary>
        bool TryGetAnglerState(out FishingState state, out float secondsInPhase);

        /// <summary>How his rod fight is drawn: authored data (his activity Def), read every frame so a value
        /// tuned live is drawn on the next frame.</summary>
        AnglerLook Look { get; }
    }

    /// <summary>
    /// <b>The fish coming to his bait</b>, read by pull beside <see cref="IAnglerStand"/>: while he waits, the
    /// slot's own catch (species, weight) and the seconds before she bites. False when no bite is coming in
    /// this wait. A function of the clock, never saved; a stand that does not implement it shows no approach.
    /// </summary>
    public interface IAnglerApproach
    {
        bool TryGetApproach(out string fishId, out float weightKg, out float secondsToBite);
    }

    /// <summary>
    /// <b>How far his held catch is turned to the camera</b>, read by pull beside <see cref="IAnglerStand"/>: the
    /// show-catch beat's <see cref="ShowCatchPose.FaceCamera01"/> this frame (0..1; 0 when he is not showing a
    /// catch). A function of the clock, never saved; a stand that does not implement it never turns the fish.
    /// FLAG lead-architect: new Core pull contract.
    /// </summary>
    public interface IAnglerShowCatch
    {
        float ShowCatchFaceCamera01 { get; }
    }

    /// <summary>Which of the swimming fish's baked anims a cell is drawn from.</summary>
    public enum SwimFishPose
    {
        /// <summary>The tail-beat swim loop.</summary>
        Swim = 0,
        /// <summary>The roll: she turns on her side and her pale flank flashes.</summary>
        Roll = 1,
        /// <summary>Her solid shape, for the shadow she throws on the bed.</summary>
        Shadow = 2,
        /// <summary>The thrash: hooked and fighting.</summary>
        Thrash = 3,
    }

    /// <summary>
    /// <b>A swimming fish's cell</b>: the art the schools in the water are drawn with, for a drawer outside
    /// the module that owns that table. <paramref name="headingRadians"/> is a compass heading (0 = North,
    /// clockwise) snapped to the art's drawn facings (no rotation, so no resampled pixels);
    /// <paramref name="seconds"/> is the seconds into the pose, which picks its frame at the art's own rate.
    /// False when the species has no art for that pose (a shellfish, an unmapped id): draw nothing then.
    ///
    /// FLAG lead-architect: new Core contract (the swim-art seam).
    /// </summary>
    public interface ISwimFishArt
    {
        bool TrySwimCell(string speciesId, SwimFishPose pose, float headingRadians, double seconds, out Sprite cell);

        /// <summary>Seconds one play of <paramref name="pose"/> lasts (all its frames once).</summary>
        float PoseSeconds(SwimFishPose pose);
    }

    /// <summary>The locator for <see cref="ISwimFishArt"/>, the <see cref="AnglerPresentation"/> pattern:
    /// stateless art wiring, self-registered by its owner at runtime load. Null = no swim art.</summary>
    public static class SwimFishArt
    {
        public static ISwimFishArt Service { get; set; }
    }

    /// <summary>
    /// <b>How a villager's rod fight is drawn</b>: every number and sprite the shared pieces take that the
    /// player's presenter keeps in its own inspector. Plain serializable data with no defaults (rule 6): a
    /// World activity Def authors it. The fish's rung ladder is not here: it is the shared fish art table's
    /// (<c>FishArtLibrary.Shared</c>), the same table the player falls back to.
    /// </summary>
    [Serializable]
    public struct AnglerLook
    {
        /// <summary>The line's look, as the player's line is drawn.</summary>
        public RodLineLook Line;
        /// <summary>The line's width (m) and its sample count, taken when his line is first built.</summary>
        public float LineWidthM;
        public int LineSegments;

        /// <summary>The surfaced fish's flipbook step (s per frame), the speed she reads as darting above
        /// (m/s), and how much of each frame's speed her drawn speed takes (0..1, the player's 0.35).</summary>
        public float FishSecondsPerFrame;
        public float FishDartSpeedMps;
        public float FishSpeedSmoothing01;
        /// <summary>Seconds between a hooked jumper's tries when her species states none.</summary>
        public float FallbackJumpPeriodSeconds;
        /// <summary>The sorting order the fish on the line is drawn at (the water's elements).</summary>
        public int WaterElementOrder;

        /// <summary>The splash flipbook thrown at touchdown, at her break, at a jump's re-entry and at the
        /// landing, and its rate.</summary>
        public Sprite[] SplashFrames;
        public float SplashFps;

        /// <summary>
        /// The whole-number scale every fish of his is drawn at: the one coming in, the one under the water
        /// in the deep fight and the one at the surface (1 = the art's true size; whole numbers only, so each
        /// art pixel stays a square block of screen pixels). 0 reads as 1.
        /// </summary>
        public int FishDrawScale;

        /// <summary>The fish coming to his bait: her path, timing and look (all zero = none drawn).</summary>
        public AnglerApproachLook Approach;

        /// <summary>
        /// The cast's flight: how far into the release (0..1 of the cast beat) the rod has swept forward and the
        /// line leaves its tip, and how high its end lobs above the straight path to the landing spot at the top
        /// of the flight (m). Then, after touchdown, the seconds over which the line falls from its flying
        /// tightness to its waiting sag.
        /// </summary>
        public float CastLeaveAt01;
        public float CastArcHeightM;
        public float CastSettleSeconds;

        /// <summary>
        /// The landing, on the line and into his hand: she leaves the water hanging head-up from the line's end
        /// and rises to hang <see cref="LandHookDropM"/> under the rod tip by <see cref="LandUnderTipAt01"/> of
        /// <see cref="LandTakeSeconds"/>, then is swung in to his free hand, which takes her at
        /// <see cref="LandTakeSeconds"/> into the landing (s): from that frame she is held. On the line she swings
        /// <see cref="LandSwingDegrees"/> either way at <see cref="LandSwingHz"/>, dying away to hang still as
        /// the hand takes her, so the handover is the same pose.
        /// </summary>
        public float LandTakeSeconds;
        public float LandHookDropM;
        /// <summary>
        /// How near his feet the hooked fish is ever drawn on the water (m), measured along her bearing from him:
        /// reeled in closer, she is drawn held this far out, so she breaks the surface for the lift out on the
        /// water, clear of his figure, and is swung in on the line; the exit splash goes on the water there.
        /// Presentation only (the fight is untouched); 0 draws her at her published point.
        /// </summary>
        public float LandBreakOutM;
        public float LandUnderTipAt01;
        public float LandSwingDegrees;
        public float LandSwingHz;

        /// <summary>
        /// Once she is in his hand he slips the hook: over <see cref="LandUnhookSeconds"/> from the take the line's
        /// end leaves her mouth for a short slack tail <see cref="LandUnhookTailM"/> (m) under the rod tip, so the
        /// line droops from the tip instead of running across his body to the fish. 0 seconds keeps it in her mouth.
        /// </summary>
        public float LandUnhookSeconds;
        public float LandUnhookTailM;

        /// <summary>
        /// At the show his fist closes this far down the fish from her mouth (m), under the jaw, so her head and eye
        /// stand clear above his hand. Eased in with her turn to the camera, so at the take (no turn yet) the mouth is
        /// still at the hand and the take is the same picture. 0 holds her by the mouth throughout.
        /// </summary>
        public float ShowGripFromMouthM;

        /// <summary>
        /// The clearances the landing's clips are authored to keep (m), which the plate holds them to: through the
        /// lift the fish's picture stays at least <see cref="LiftHeadClearanceM"/> to the side of his head's, and
        /// while he steps round with her, her lowest point stays at least <see cref="CarryDeckClearanceM"/> above
        /// his feet.
        /// </summary>
        public float LiftHeadClearanceM;
        public float CarryDeckClearanceM;
    }

    /// <summary>
    /// <b>How the fish coming to a villager's bait swims and looks</b> (<see cref="AnglerApproachMath"/>):
    /// she shows <see cref="Seconds"/> before the bite, swims in from <see cref="FromM"/> beyond the bait
    /// (off his line by <see cref="OffLineDegrees"/>, on a lazy swing of <see cref="SwingM"/>), circles the
    /// bait at <see cref="CircleM"/> through <see cref="CircleDegrees"/> over <see cref="CircleSeconds"/>,
    /// hangs facing it for <see cref="PauseSeconds"/>, then takes it in <see cref="TakeSeconds"/>. Her pale
    /// flank flashes (the roll) as she turns into the circle and again as she turns to face the bait.
    /// Plain authored data (rule 6); a zero <see cref="Seconds"/> draws no approach.
    /// </summary>
    [Serializable]
    public struct AnglerApproachLook
    {
        public float Seconds;
        public float FadeInSeconds;
        public float FromM;
        public float OffLineDegrees;
        public float SwingM;
        public float CircleM;
        public float CircleDegrees;
        public float CircleSeconds;
        public float PauseSeconds;
        public float TakeSeconds;
        /// <summary>Her tail beat's pace while she hangs at the bait, and as she takes it (1 = her swim pace).</summary>
        public float PauseBeatRate;
        public float TakeBeatRate;
        /// <summary>Seconds after the strike over which she is drawn from the bait out to where the fight has her
        /// (the line follows her), so the hook-set never jumps.</summary>
        public float HookBlendSeconds;

        /// <summary>The sorting order she is drawn at (under the water surface, with the schools), her opacity
        /// in thin water, the tint her body is drawn with (a darker shape reads against the water; the flank
        /// flash is drawn untinted), and how she fades with the water under her: to <see cref="DeepAlpha01"/>
        /// at <see cref="DepthFadeM"/> of water and deeper.</summary>
        public int SortingOrder;
        public float Alpha01;
        public Color BodyTint;
        public float DepthFadeM;
        public float DeepAlpha01;

        /// <summary>The shadow she throws on the bed in clear shallow water: its colour (alpha = its strength in
        /// the thinnest water), how far it falls from her per metre of water (m per m), and the depth past which
        /// it is gone.</summary>
        public Color BedShadowColor;
        public Vector2 BedShadowOffsetPerM;
        public float BedShadowMaxDepthM;
    }

    /// <summary>A villager angler's drawing, attached to his host. Hidden, never destroyed, between
    /// sessions (rule 7).</summary>
    public interface IAnglerFigure
    {
        /// <summary>True on a frame his line is drawn.</summary>
        bool DrawsLine { get; }
    }

    /// <summary>
    /// <b>Puts a villager angler's rod fight on a host</b>: implemented in Player (the composition layer,
    /// which shares the pieces with the player's own presenter), called by World with nothing but Core types
    /// in hand. Attach lazily, the first frame a routine block names an angling activity, so a villager who
    /// never fishes gets no presenter, no line and no update.
    ///
    /// FLAG lead-architect: new Core contract (the angler presentation service).
    /// </summary>
    public interface IAnglerPresentationService
    {
        /// <summary>
        /// Attach (or return the one already attached) to <paramref name="host"/>, the GameObject carrying
        /// the villager's figure presenter, drawn every frame from <paramref name="stand"/>. Null for a
        /// missing host or stand.
        /// </summary>
        IAnglerFigure Attach(GameObject host, IAnglerStand stand);
    }

    /// <summary>
    /// The locator for <see cref="IAnglerPresentationService"/>. Deliberately NOT a <c>GameServices</c>
    /// member, for the reason <see cref="CharacterFigurePresentation"/> gives: <c>GameServices.Reset()</c>
    /// clears game-state services, and this is stateless presentation wiring. Player self-registers at
    /// runtime load; tests register explicitly. Consumers null-check: a null service means no angler drawing.
    /// </summary>
    public static class AnglerPresentation
    {
        public static IAnglerPresentationService Service { get; set; }
    }
}
