using HiddenHarbours.Art;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Player
{
    /// <summary>
    /// <b>A load held in both hands, drawn between them</b> (a tote, a fish box: one thing whose own
    /// <see cref="IHandsNeeded"/> says 2). The carry table's <see cref="CharacterCarryPoseDef.TwoHandItem"/>
    /// row names the two hand sockets and the load's grip height; the load's grip is the midpoint of the two
    /// sockets on the frame the mesh figure drew, so it follows his hands through every two-hand clip frame and
    /// every facing, and draws on the side of him its grip is on (the pail's per-facing depth rule,
    /// <see cref="CarryMath.SideOrdersFor"/>).
    ///
    /// <para><b>The lift and the set-down.</b> Until the lift's grip frame the load still lies on the ground in
    /// front of him at the row's rest grip, then rises with his hands. A put-down load keeps following his
    /// hands until the set-down's release frame, then lies where the hands already put it
    /// (<see cref="TryPlace(ICarriable)"/>'s own spot, unchanged); a step, or any picture but the set-down,
    /// lets it go at once. The slots, the refusals and where it lands are untouched: this is presentation.</para>
    /// </summary>
    public sealed partial class CarryHands
    {
        private ICarriable _settling;
        private Vector3 _settleLanding;
        private CharacterSkinDef _twoHandBoneSkin;
        private string _twoHandBoneL, _twoHandBoneR, _twoHandBoneBody;
        private int _twoHandLeft = CharacterSkinDef.NoBone, _twoHandRight = CharacterSkinDef.NoBone,
                    _twoHandBody = CharacterSkinDef.NoBone;

        /// <summary>The load being put down whose picture still follows his hands, or null (tests, plates).</summary>
        public ICarriable SettlingLoad => _settling;

        /// <summary>True when the last pose drew a held two-hand load resting on the ground (the lift's reach).</summary>
        public bool TwoHandLoadResting { get; private set; }

        /// <summary>The held two-hand load, between his hands, when the mesh figure draws him and the carry
        /// table has the row. False, and nothing written, otherwise (the older paths then pose it).</summary>
        private bool TryTwoHandFigurePose(ICarriable carried)
        {
            TwoHandLoadResting = false;
            if (!_slots.SpansBoth || !HandSlots.NeedsBothHands(carried)) return false;
            CharacterCarryPoseDef table = CarryPoses();
            if (!TryTwoHandRow(table, carried, out CharacterCarryPoseDef.Row row)) return false;
            IsoCharacterFigureRenderer figure = DrawnMeshFigure();
            if (figure == null) return false;
            TwoHandBeat beat = _meshPresenter != null ? _meshPresenter.TwoHandBeatNow : TwoHandBeat.None;
            bool resting = TwoHandCarryClips.RestsOnGround(table, beat, figure.DrawnStateKey, figure.DrawnFrame)
                           || (_acts != null && _acts.OnlyNowTookIt);
            if (!PlaceBetweenHands(carried, row, figure, resting)) return false;
            TwoHandLoadResting = resting;
            return true;
        }

        /// <summary>The kind's own row when it is a between-hands row, else the table's two-hand row.</summary>
        private static bool TryTwoHandRow(CharacterCarryPoseDef table, ICarriable carried, out CharacterCarryPoseDef.Row row)
        {
            row = default;
            if (table == null) return false;
            if (table.TryRow(carried.DefId, out CharacterCarryPoseDef.Row own) && own.BetweenHands) { row = own; return true; }
            row = table.TwoHandItem;
            return row.BetweenHands;
        }

        /// <summary>Put the load's pivot under the grip between his hands (or at rest), in the figure's own
        /// frame, and sort it on the side of him the grip is on.</summary>
        private bool PlaceBetweenHands(ICarriable carried, in CharacterCarryPoseDef.Row row,
                                       IsoCharacterFigureRenderer figure, bool resting)
        {
            Transform t = carried.Transform;
            if (t == null || figure.SkinDef == null || figure.FacetTransform == null) return false;
            ResolveTwoHandBones(figure.SkinDef, row);
            if (!figure.TryBonePoint(_twoHandLeft, out Vector3 left)) return false;
            if (!figure.TryBonePoint(_twoHandRight, out Vector3 right)) return false;
            if (!figure.TryBonePoint(_twoHandBody, out Vector3 body)) return false;

            Matrix4x4 facetToWorld = figure.FacetTransform.localToWorldMatrix;
            Vector3 pivot = facetToWorld.MultiplyPoint3x4(TwoHandCarryClips.PivotInFigure(left, right, in row, resting));
            t.position = new Vector3(pivot.x, pivot.y, transform.position.z);

            float heading = DrawnHeadingDegrees;
            // It lies the way it lay until his hands have it.
            if (!resting) carried.ShowFacing(CarryMath.BakedFacingIndex(heading, carried.BakedFacings));
            Vector3 grip = TwoHandCarryClips.GripInFigure(left, right, in row, resting);
            float towardCamera = CarryMath.TowardCameraMetres(facetToWorld, grip, body);
            RideBodyBand(carried, CarryMath.SideOrdersFor(towardCamera, row.DepthDeadbandMeters, heading,
                                                          OrdersFor(CarryHandSide.None)));
            return true;
        }

        private void ResolveTwoHandBones(CharacterSkinDef skin, in CharacterCarryPoseDef.Row row)
        {
            if (ReferenceEquals(skin, _twoHandBoneSkin)
                && string.Equals(row.SocketLeft, _twoHandBoneL, System.StringComparison.Ordinal)
                && string.Equals(row.SocketRight, _twoHandBoneR, System.StringComparison.Ordinal)
                && string.Equals(row.BodyBone, _twoHandBoneBody, System.StringComparison.Ordinal)) return;
            _twoHandBoneSkin = skin;
            _twoHandBoneL = row.SocketLeft;
            _twoHandBoneR = row.SocketRight;
            _twoHandBoneBody = row.BodyBone;
            _twoHandLeft = skin.IndexOfBone(row.SocketLeft);
            _twoHandRight = skin.IndexOfBone(row.SocketRight);
            _twoHandBody = skin.IndexOfBone(row.BodyBone);
        }

        /// <summary>Called by <see cref="TryPlace(ICarriable)"/> after a two-hand load is down: its picture
        /// follows his hands until the set-down lets it go.</summary>
        private void BeginSettle(ICarriable thing, Vector3 landing)
        {
            _settling = thing;
            _settleLanding = landing;
            // Posed from this frame's LateUpdate, after the figure has drawn the set-down's first frame.
        }

        /// <summary>Every frame: the put-down load between his hands while the set-down holds it, else at the
        /// spot it was put down, once, and forgotten. Taken back up, it is simply forgotten.</summary>
        private void PoseSettling()
        {
            if (_settling == null) return;
            Transform t = _settling.Transform;
            if (t == null || _slots.SideOf(_settling) != CarryHandSide.None) { _settling = null; return; }
            CharacterCarryPoseDef table = CarryPoses();
            IsoCharacterFigureRenderer figure = DrawnMeshFigure();
            TwoHandBeat beat = _meshPresenter != null ? _meshPresenter.TwoHandBeatNow : TwoHandBeat.None;
            if (figure != null && TwoHandCarryClips.StillInHands(table, beat, figure.DrawnStateKey, figure.DrawnFrame)
                && TryTwoHandRow(table, _settling, out CharacterCarryPoseDef.Row row)
                && PlaceBetweenHands(_settling, row, figure, resting: false))
                return;
            t.position = _settleLanding;
            _settling.OnPlaced();   // its own sort back (the hands rode it in his band while it followed them)
            _settling = null;
        }
    }
}
