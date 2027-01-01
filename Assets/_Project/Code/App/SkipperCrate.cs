using HiddenHarbours.Core;
using HiddenHarbours.Fishing;
using HiddenHarbours.Player;
using UnityEngine;

namespace HiddenHarbours.App
{
    // The same clock and load on both sides of the rail. The hands come from
    // the actual skin, the regrip and the grounded beats from the rig pins.
    public sealed class SkipperCrate : IFigureLoad
    {
        readonly NpcPotDayDef _def;
        readonly SpriteRenderer _item, _body;
        readonly Vector3 _scale;
        CarryAnchorTableDef.LoadTrack _track;
        float _heading;
        /// <summary>Between her hands as last drawn with a crate, in the world (for tests and plates).</summary>
        public Vector2 Hands { get; private set; }
        public int Grade { get; private set; } = -1;
        public IFigureLoadMesh DeckMesh { get; set; }
        public string State => _track?.State;
        public int Frame { get; private set; }
        public CharacterCarryPoseDef.Row Sockets { get; }

        public SkipperCrate(NpcPotDayDef def, IsoCharacterSprite owner, SpriteRenderer item)
        {
            _def = def;
            _item = item;
            _scale = item.transform.localScale;
            if (!owner || !def.LandingAnchors) return;
            var poses = Resources.Load<CharacterCarryPoseDef>(CharacterCarryPoseDef.ResourcesPath);
            if (!poses) return;
            Sockets = poses.TwoHandItem;
            _body = owner.GetComponent<SpriteRenderer>();
            owner.FigureLoad = this;
        }

        public void Tick(in NpcLandingMoment moment, double now, bool holding)
        {
            if (!_body) return;
            Grade = holding ? moment.Crate : -1;
            DeckMesh = null;
            if (!holding || moment.OnLadder)
            {
                if (_item.forceRenderingOff) _item.forceRenderingOff = false;
                if (_track != null) _item.transform.localScale = _scale;
                _track = null;
                return;
            }
            _heading = moment.HeadingDegrees;
            string key = moment.Step is NpcLandingStep.Lifting or NpcLandingStep.LiftingOnWharf ? "crateLift"
                : moment.Step is NpcLandingStep.SettingDown or NpcLandingStep.SettingAtRail ? "crateSetDown"
                : moment.Velocity.sqrMagnitude > 0f ? "carryCrateWalk" : "carryCrateIdle";
            _track = _def.LandingAnchors.LoadFor(key);
            if (_track == null) return;
            int count = _track.Frames.Length;
            float phase = moment.Step01;
            if (_track.Travel > 0f)
            {
                double cycles = now * moment.Velocity.magnitude / _track.Travel;
                phase = (float)(cycles - System.Math.Floor(cycles));
            }
            Frame = Mathf.Clamp(Mathf.FloorToInt(count * phase), 0, count - 1);
        }

        public static int Order(float depth, float band, float heading)
            => CarryMath.SideOrdersFor(depth, band, heading, 1);

        public void Place(Matrix4x4 figure, Vector3 left, Vector3 right, Vector3 body, int drawnFrame)
        {
            if (!_item.enabled || drawnFrame < 0 || drawnFrame >= _track.Frames.Length) return;
            var f = _track.Frames[drawnFrame];
            var row = Sockets;
            var grip = TwoHandCarryClips.GripInFigure(left, right, in row, false);
            Hands = figure.MultiplyPoint3x4(grip);
            var centre = f.Ground ? f.Centre : grip + f.Centre - (f.Left + f.Right) * 0.5f;
            if (DeckMesh != null && DeckMesh.Hold(figure * Matrix4x4.TRS(centre,
                    Quaternion.LookRotation(f.Up, f.Forward), Vector3.one), _def.HeldCrateSize))
            {
                // Keep the fallback hidden through the next Update as well.
                _item.forceRenderingOff = true;
                return;
            }
            if (_item.forceRenderingOff) _item.forceRenderingOff = false;
            var pivot = figure.MultiplyPoint3x4(centre - f.Up * (_def.HeldCrateSize.z * 0.5f));
            var t = _item.transform;
            t.position = new Vector3(pivot.x, pivot.y, t.position.z);
            if (_def.DeckCrateFootprintMeters.x > 0f)
                t.localScale = _scale * (_def.HeldCrateSize.x / _def.DeckCrateFootprintMeters.x);
            _item.sprite = NpcPotDeck.CrateFacing(_def, _heading);
            float depth = CarryMath.TowardCameraMetres(figure, centre, body);
            _item.sortingOrder = _body.sortingOrder + Order(depth, row.DepthDeadbandMeters, _heading);
        }
    }
}
