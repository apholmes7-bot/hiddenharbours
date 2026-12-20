using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>Where the rower's body must be</b>, read off the oars that are being rowed, in the hull's
    /// rig frame (metres; +x starboard, +y forward, +z up): the point on each oar handle a hand holds,
    /// the thwart he sits on and the boards his feet brace against.
    ///
    /// <para>The oars are the truth. The rower's clip was authored as a standing stroke in the chest's
    /// frame and knows nothing of where the handles go, so a figure that only plays the clip holds
    /// the air beside them. With these points the figure is solved onto the oars each frame
    /// (<see cref="RowingPoseSolver"/>) instead.</para>
    /// </summary>
    public struct RowingTargets
    {
        /// <summary>True when the port oar is being rowed, so <see cref="PortGrip"/> is a handle a
        /// hand should hold. An oar that trails or ships is let go of: its handle is out of reach.</summary>
        public bool PortGripValid;

        /// <summary>True when the starboard oar is being rowed.</summary>
        public bool StarboardGripValid;

        /// <summary>How far the hand on the port oar has come away from its grip toward its rest on his
        /// thigh, 0..1, while <see cref="PortGripValid"/>: 0 (the default) on the grip, 1 at rest. The
        /// station raises it over a short time once the oar lies at rest, so he lets go in a movement
        /// rather than in one frame.</summary>
        public float PortLetGo;

        /// <summary>The same for the starboard hand.</summary>
        public float StarboardLetGo;

        /// <summary>The port oar's grip: the point on its loom <c>GripInboard</c> metres inboard of the
        /// oarlock, where it is drawn this frame.</summary>
        public Vector3 PortGrip;

        /// <summary>The starboard oar's grip.</summary>
        public Vector3 StarboardGrip;

        /// <summary>The port oar's handle end (its loom's inboard end), which must stay out of his body.</summary>
        public Vector3 PortHandleEnd;

        /// <summary>The starboard oar's handle end.</summary>
        public Vector3 StarboardHandleEnd;

        /// <summary>The top of the thwart under the rower's sitting bones.</summary>
        public Vector3 Seat;

        /// <summary>The surface the port foot braces against.</summary>
        public Vector3 PortBrace;

        /// <summary>The surface the starboard foot braces against.</summary>
        public Vector3 StarboardBrace;

        /// <summary>How far the rower lies back at the finish, degrees, on top of the clip's own lean.</summary>
        public float LaybackDegrees;

        /// <summary>The most extra forward lean he may take to bring a grip into reach, degrees.</summary>
        public float ReachLeanMaxDegrees;

        /// <summary>How far his hands and forearms stay outside his own torso, metres (0 = unchecked).</summary>
        public float BodyClearanceMeters;

        /// <summary>The most extra lean back he may take to keep his arms out of his body, degrees.</summary>
        public float BodyClearLeanMaxDegrees;

        /// <summary>The most he may turn his shoulders to keep his arms out of his body, degrees either way.</summary>
        public float BodyClearTwistMaxDegrees;

        /// <summary>How much of a rest the oars are in this frame: 0 rowing, 1 resting between strokes
        /// with the blades held out. A station with no style rest answers 0; the oars let go altogether
        /// is the reader's to decide (<see cref="RowingFigureReader"/>).</summary>
        public float RestWeight;

        /// <summary>The breath this frame while resting, -1..1 (scaled by <see cref="RestWeight"/> by
        /// whoever reads it).</summary>
        public float RestBreath;

        /// <summary>How far he slumps forward at rest, degrees.</summary>
        public float RestSlumpDegrees;

        /// <summary>How far a breath rocks him at rest, degrees either side.</summary>
        public float RestBreathDegrees;

        /// <summary>Seconds per breath with the oars let go.</summary>
        public float RestBreathSeconds;

        /// <summary>With the oars let go: where each hand rests along his thigh (0 hip, 1 knee).</summary>
        public float RestHandAlongThigh;

        /// <summary>With the oars let go: the palm's height above the thigh bone, metres.</summary>
        public float RestHandAboveThighMeters;

        /// <summary>How far his shoulders turn CLOCKWISE seen from above this frame, degrees: toward
        /// starboard for a figure facing forward (negative = toward port). A skipper looking into the
        /// turn; 0 for a rower.</summary>
        public float TurnStarboardDegrees;

        /// <summary>How far his head turns toward starboard on top of his shoulders, degrees (negative
        /// = toward port). 0 for a rower.</summary>
        public float HeadTurnStarboardDegrees;

        /// <summary>True when the held grip is on a tiller arm whose length, from the grip to
        /// <see cref="TillerBarEnd"/>, must stay out of his body too. False for a rower.</summary>
        public bool TillerBarValid;

        /// <summary>The inner end of the tiller arm (where it meets the engine's head), this frame.</summary>
        public Vector3 TillerBarEnd;

        /// <summary>The most he may slide along his seat, away from the tiller, when his own girth (a
        /// dressed figure's coat over the body) would otherwise take the arm or the tiller inside him,
        /// metres. 0 = he sits exactly on <see cref="Seat"/> (a rower; every body the arm clears).</summary>
        public float GirthSlideMaxMeters;

        /// <summary>The direction of that slide: along the seat, away from the tiller (a unit vector, or
        /// zero with no slide).</summary>
        public Vector3 GirthSlideDirection;
    }

    /// <summary>
    /// <b>A rowing station</b>: whoever poses a boat's oars and knows where their handles are. A Core
    /// seam beside <see cref="IOarStroke"/> (which it is read through, by a cast, so the stroke's own
    /// fakes stay untouched) so the Player and Art modules never reach into the Boats module (rule 4).
    /// Presentation only: nothing in the simulation reads it (rule 5).
    /// </summary>
    public interface IRowingStation
    {
        /// <summary>The station's targets this frame, or false when it is not wired or nobody rows.</summary>
        bool TryGetRowingTargets(out RowingTargets targets);
    }

    /// <summary>The pure arithmetic of a rowing station. Static, allocation-free, deterministic.</summary>
    public static class RowingStationMath
    {
        /// <summary>
        /// The grip on an oar whose lock is at <paramref name="oarlock"/> and whose loom points from
        /// the lock toward the blade along <paramref name="bladeDirection"/> (a unit vector): the handle
        /// sits across the lock from the blade, so the grip is <paramref name="inboardMeters"/> back
        /// along the loom.
        /// </summary>
        public static Vector3 Grip(Vector3 oarlock, Vector3 bladeDirection, float inboardMeters) =>
            oarlock - inboardMeters * bladeDirection;

        /// <summary><paramref name="v"/> mirrored across the centreline (the hull rig's x = 0 plane):
        /// the port twin of a starboard point.</summary>
        public static Vector3 MirrorAcrossCentreline(Vector3 v) => new Vector3(-v.x, v.y, v.z);
    }
}
