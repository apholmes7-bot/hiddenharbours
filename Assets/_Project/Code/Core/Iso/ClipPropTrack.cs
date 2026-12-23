using System;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>Which hand a clip prop is in on one frame, or none when it rests on a surface.</summary>
    public enum ClipPropHand : byte
    {
        /// <summary>Set down: on the bar, a table or a lap, where the clip put it.</summary>
        Resting = 0,
        Left = 1,
        Right = 2,
    }

    /// <summary>
    /// One prop on one frame of a clip: which piece (an index into <see cref="ClipPropTrack.Pieces"/>), in which
    /// hand or resting, its grip point and its attitude, both in the figure's rig frame (metres, origin on the
    /// ground under the pivot, +x right, +y forward, +z up): exactly the rig's per-frame pin, never tuned.
    /// </summary>
    [Serializable]
    public struct ClipPropKey
    {
        /// <summary>The empty slot's <see cref="Piece"/>.</summary>
        public const int NoPiece = -1;

        [Tooltip("Index into the track's Pieces, or -1 for an empty slot.")]
        public int Piece;

        [Tooltip("The hand holding it, or Resting when the clip has set it down.")]
        public ClipPropHand Hand;

        [Tooltip("The piece's grip point (its mesh origin), rig frame metres.")]
        public Vector3 Position;

        [Tooltip("The piece's attitude, rig frame: its own axes onto the figure's.")]
        public Quaternion Rotation;

        public bool IsEmpty => Piece < 0;
    }

    /// <summary>
    /// <b>The hand props a clip draws, frame by frame</b> (rig 12's tavern clips: the mug at the lips, the cloth
    /// on the bar, the jug over the mug). A clip with no tool track can still put up to <see cref="SlotsPerFrame"/>
    /// pieces in view on one frame, one per hand or set down. Baked from the rig's own per-frame pins for the build
    /// the skin is (<c>CharacterIso12.TAVERN.props</c>), so a prop rides the hand the clip put it in.
    ///
    /// <para><see cref="Keys"/> is flat and frame-major, <c>Keys[frame * SlotsPerFrame + slot]</c>, as a skin
    /// clip's bone keys are; an empty slot has <see cref="ClipPropKey.NoPiece"/>.</para>
    /// </summary>
    [Serializable]
    public struct ClipPropTrack
    {
        /// <summary>The most pieces one frame draws: one per hand. The kit's busiest frames (the jug over the mug,
        /// the glass and the cloth, the fiddle and the bow) draw two.</summary>
        public const int SlotsPerFrame = 2;

        [Tooltip("The skin clip's state key this track belongs to.")]
        public string StateKey;

        [Tooltip("Frames in the clip; Keys holds SlotsPerFrame per frame.")]
        public int FrameCount;

        [Tooltip("The baked held props this clip draws, in first-use order.")]
        public HeldPropMeshDef[] Pieces;

        [Tooltip("FrameCount x SlotsPerFrame keys, frame-major.")]
        public ClipPropKey[] Keys;

        /// <summary>True when the keys are exactly FrameCount x SlotsPerFrame and every piece index resolves.</summary>
        public bool WellFormed
        {
            get
            {
                if (FrameCount <= 0 || Keys == null || Keys.Length != FrameCount * SlotsPerFrame || Pieces == null)
                    return false;
                foreach (ClipPropKey k in Keys)
                    if (!k.IsEmpty && (k.Piece >= Pieces.Length || Pieces[k.Piece] == null)) return false;
                return true;
            }
        }

        /// <summary>The key of <paramref name="slot"/> on <paramref name="frame"/>; false for an empty slot or a
        /// frame or slot out of range. Allocation-free.</summary>
        public bool TryGetKey(int frame, int slot, out ClipPropKey key)
        {
            key = default;
            if (Keys == null || frame < 0 || frame >= FrameCount || slot < 0 || slot >= SlotsPerFrame) return false;
            int i = frame * SlotsPerFrame + slot;
            if (i >= Keys.Length) return false;
            key = Keys[i];
            return !key.IsEmpty && Pieces != null && key.Piece < Pieces.Length && Pieces[key.Piece] != null;
        }

        /// <summary>
        /// The rig's attitude, a 3 x 3 rotation given row-major (<c>R[r * 3 + c]</c>: the piece's own axes onto the
        /// figure's, <c>figure = R · local</c>), as a quaternion. The rig's frame is right-handed and so is the
        /// matrix; the conversion is pure algebra, so the quaternion turns a vector exactly as R does.
        /// </summary>
        public static Quaternion RotationFromRowMajor(float[] r)
        {
            if (r == null || r.Length != 9) throw new ArgumentException("A 3 x 3 rotation has nine entries.", nameof(r));
            var m = Matrix4x4.identity;
            for (int row = 0; row < 3; row++)
                for (int col = 0; col < 3; col++)
                    m[row, col] = r[row * 3 + col];
            return m.rotation;
        }
    }
}
