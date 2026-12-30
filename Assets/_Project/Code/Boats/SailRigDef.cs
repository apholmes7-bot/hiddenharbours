using System;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Boats
{
    /// <summary>
    /// <b>A sail that is drawn and moves</b>: everything the picture of a one-sail (una) rig needs, as
    /// data. The measures are the art rig's own (docs/art/rigs/dinghyIsoRig.js: MAST, BOOM, SAILP,
    /// SAIL_MAKE, HEEL), so <see cref="SailRigMath"/> lays the cloth exactly where the rig does; the
    /// motion numbers (how fast a boom crosses, how long a hoist takes) are the game's to tune.
    /// Look only: the drive is the hull's <see cref="SailPolarDef"/> and never reads this.
    /// </summary>
    [CreateAssetMenu(fileName = "SailRig", menuName = "Hidden Harbours/Boats/Sail Rig Def")]
    public sealed class SailRigDef : ScriptableObject
    {
        [Tooltip("Stable id, append-only: sailrig.snake_case.")]
        public string Id = "sailrig.unnamed";

        [Tooltip("The baked fitting (boom, cloth, rolled sail, ties, sheet, kicker and tiller extension at " +
                 "half hoist). Supplies the paints and each face's shading; the shape is laid afresh every " +
                 "frame. Written by the fitting bake.")]
        public HullPropMeshDef SailMesh;

        [Header("Spars and cloth (rig metres, read off the art rig; never tuned)")]
        public float MastY;
        [Tooltip("The gooseneck's distance abaft the mast's centre.")]
        public float GooseneckAft;
        public float GooseneckZ;
        [Tooltip("The mast's height where it goes through the foredeck.")]
        public float MastDeckZ;
        public float BoomLength;
        public float BoomRadius;
        [Tooltip("The tack's height over the boom's centreline.")]
        public float TackAboveBoom;
        public float LuffLength;
        public float FootLength;
        public float HeadWidth;
        public float RoachDepth;
        [Tooltip("Where the mainsheet is led, on the centreboard trunk.")]
        public Vector3 SheetBlock;

        [Header("The cloth's make (heights up the luff, 0 the tack, 1 the head)")]
        public float[] SeamHeights = Array.Empty<float>();
        public float SeamHalfHeight;
        public float ReefHeight;
        public float ReefHalfHeight;
        public float[] BattenHeights = Array.Empty<float>();
        public float BattenHalfHeight;
        [Tooltip("Where a batten starts along the chord (it ends at the leech).")]
        public float BattenInner;

        [Header("Tiller extension (rig metres)")]
        [Tooltip("The rudder's turning axis, at the height the tiller leaves the stock.")]
        public Vector3 TillerRoot;
        public float TillerLength;
        public float TillerRise;
        public float ExtensionLength;
        [Tooltip("Which way the extension reaches with the helm to STARBOARD (x is mirrored to port).")]
        public Vector3 ExtensionReach;

        [Header("Pose law (the art rig's own)")]
        [Tooltip("Degrees the sail flogs either side in irons.")]
        [Min(0f)] public float IronsBoomDegrees = 6f;
        [Tooltip("The most she heels with her crew aboard, degrees.")]
        [Range(0f, 25f)] public float HeelMaxDegrees = 20f;
        [Tooltip("The most she heels with nobody at the helm, degrees.")]
        [Range(0f, 25f)] public float HeelUnmannedMaxDegrees = 6f;
        [Tooltip("Degrees of heel per knot of apparent wind squared.")]
        [Min(0f)] public float HeelPerKnotSquared = 0.08f;

        [Header("Wake")]
        [Tooltip("On: she leaves the wake a rowed dory or a canoe leaves at her speed (soft broken arcs and a " +
                 "trail of foam), for a small open boat with no engine. Off: the V every motored hull lays, " +
                 "whose trail is thinner.")]
        public bool WakesLikeARowedBoat;

        [Header("Motion (the game's, tunable)")]
        [Tooltip("Degrees a second the boom swings: brisk enough to read as a gybe, slow enough to see.")]
        [Min(1f)] public float BoomDegreesPerSecond = 150f;
        [Tooltip("Seconds for the sail to fill, luff or change belly.")]
        [Min(0.01f)] public float FillSeconds = 0.35f;
        [Tooltip("Seconds she takes to lean to a new wind (a smoothing time, not a delay).")]
        [Min(0.01f)] public float HeelSeconds = 0.8f;
        [Tooltip("Seconds for the full hoist, and for lowering it.")]
        [Min(0.05f)] public float HoistSeconds = 2.2f;
        [Tooltip("Seconds of one full flutter of loose cloth.")]
        [Min(0.05f)] public float FlutterSeconds = 0.9f;
        [Tooltip("Seconds the helm takes to cross from one side deck to the other on a tack.")]
        [Min(0.05f)] public float CrossSeconds = 0.9f;
        [Tooltip("How far she must be past the wind before the helm crosses, degrees of apparent wind, so " +
                 "a sail flogging head to wind never has him hopping from side to side.")]
        [Range(0f, 45f)] public float CrossPastWindDegrees = 12f;
        [Tooltip("How much lower he crouches at mid-boat while crossing under the boom, metres.")]
        [Min(0f)] public float CrossCrouchMeters = 0.16f;

        public bool IsUsable() => SailMesh != null && SailMesh.IsUsable() && LuffLength > 0f && BoomLength > 0f;
    }
}
