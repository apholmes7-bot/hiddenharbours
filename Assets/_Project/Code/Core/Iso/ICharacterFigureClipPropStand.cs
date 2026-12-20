using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>What a set-down clip prop does with the surface it rests on (<see cref="ClipPropSurface.SetDown"/>).</summary>
    public enum ClipPropSetDown : byte
    {
        /// <summary>Where the clip puts it: the surface stands where the clip was made for it.</summary>
        ClipsOwn = 0,

        /// <summary>At <see cref="ClipPropSurface.SetDownAt"/>, raised by <see cref="ClipPropSurface.RiseMetres"/>:
        /// the surface stands somewhere else than the clip assumed (a booth's table further ahead than the kit's).</summary>
        AtSetDownPoint = 1,

        /// <summary>No surface in reach: a piece the clip sets down is not drawn (the clips have no pose that keeps
        /// it in the hand between uses).</summary>
        NoSurfaceInReach = 2,
    }

    /// <summary>
    /// <b>The surface a figure's clip props are set down on</b>, for the station she is at: where a piece the clip
    /// sets down rests, and how it sorts against that surface. Presentation only; never saved.
    /// </summary>
    public struct ClipPropSurface
    {
        /// <summary>Sorting rungs a set-down piece is drawn over the figure that set it down: enough to clear the
        /// surface it rests on when that surface sorts in front of her (the bar counter, ahead of the keeper), and
        /// short of anybody standing in front of the surface. 0 = it sorts with her, as a held piece always does.</summary>
        public int SortRungs;

        /// <summary>Where a set-down piece rests.</summary>
        public ClipPropSetDown SetDown;

        /// <summary>For <see cref="ClipPropSetDown.AtSetDownPoint"/>: the piece's grip point on the surface, in the
        /// figure's own frame (ground metres, x to her right, y ahead of her ground point).</summary>
        public Vector2 SetDownAt;

        /// <summary>For <see cref="ClipPropSetDown.AtSetDownPoint"/>: metres the surface's top stands above the one
        /// the clip set the piece down on, as she is drawn (her seat lift already taken off).</summary>
        public float RiseMetres;

        /// <summary>Clip whose first key defines the vessel and rest grip. Empty away from a place setting.</summary>
        public string DrinkRestState;

        public bool TryDrink(CharacterSkinDef skin, out HeldPropMeshDef vessel, out ClipPropKey rest)
        {
            vessel = null;
            rest = default;
            if (SetDown == ClipPropSetDown.NoSurfaceInReach || string.IsNullOrEmpty(DrinkRestState)
                || skin == null || !skin.TryGetClipProps(DrinkRestState, out var reference)
                || !reference.TryGetKey(0, 0, out rest) || rest.Hand != ClipPropHand.Resting) return false;
            vessel = reference.Pieces[rest.Piece];
            if (SetDown == ClipPropSetDown.AtSetDownPoint)
                rest.Position = new Vector3(SetDownAt.x, SetDownAt.y, rest.Position.z + RiseMetres);
            return vessel != null;
        }
    }

    /// <summary>
    /// <b>A figure whose station says where her clip's set-down props rest</b> (the tavern: the keeper's counter,
    /// a booth's table). An optional seam beside <see cref="ICharacterFigureAshoreStand"/>, so every stand written
    /// before it draws its clip props where the clip puts them. Presentation only; never saved.
    /// </summary>
    public interface ICharacterFigureClipPropStand : ICharacterFigureAshoreStand
    {
        /// <summary>The surface at her station this frame; false = none (the clip's own points, sorted with her).</summary>
        bool TryGetClipPropSurface(out ClipPropSurface surface);
    }
}
