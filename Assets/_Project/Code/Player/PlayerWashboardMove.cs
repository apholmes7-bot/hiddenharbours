using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Player
{
    /// <summary>One crossing for the helm, crew and arrival controllers. The owning controller
    /// handles the walk to the inboard stance and the final change of control mode.</summary>
    public struct PlayerWashboardMove
    {
        private Transform _pose;
        private CharacterClipPlayer _clips;
        private DeckRiderMeshPresenter _figure;
        private Vector2 _wharf;
        private bool _playing;

        public WashboardCrossing Path { get; private set; }
        public bool Active => _pose != null;
        public Vector2 DeckFeet => _pose.TransformPoint(Path.Sole);
        public WashboardCrossing.Stage? Stage { get; private set; }

        public bool Begin(Transform player, Transform boat, BoatVisualDef visual, IBoardingLadder ladder,
                          Vector2 wharf, float speed, Vector2? station = null)
        {
            if (boat == null || player == null || visual == null || visual.Deck == null ||
                !visual.Deck.HasWashboards() || ladder == null) return false;
            var pose = boat.GetComponentInChildren<IHullMeshRenderer>()?.PosedMesh;
            if (pose == null) return false;
            Vector2 local = station ?? DeckAreaMath.WorldToDeck(ladder.WorldPosition - (Vector2)boat.position,
                0f, DeckWalkController.DrawnHeadingDegreesOf(boat), DeckWalkController.BakeElevationDegreesOf(boat));
            float water = boat.GetComponent<IHullTideRide>()?.WaterlineNow() ?? HullTideRide.WaterLevelNow();
            float seconds = Vector2.Distance(ladder.WorldPosition, wharf) / Mathf.Max(.1f, speed);
            if (!WashboardCrossing.TryCreate(visual, local, water, ladder, out var path, seconds,
                                             station.HasValue ? pose : null)) return false;   // another's boat, at the berth her own day gives her
            Path = path;
            _wharf = wharf;
            _pose = pose;
            _clips = player.GetComponentInParent<CharacterClipPlayer>();
            _figure = player.GetComponentInParent<DeckRiderMeshPresenter>();
            _figure?.BeginLadderForeground(boat);
            return true;
        }

        public Vector3 At(float seconds, bool descending, float z)
        {
            Stage = Path.Sample(seconds, _pose, _wharf, descending, out var feet, out var clip, out float progress);
            if (_clips != null)
            {
                if (!_clips.IsDriven || _clips.Clip != clip)
                    _playing |= _clips.PlayDriven(clip, Path.Heading);
                if (_clips.IsDriven && _clips.Clip == clip)
                {
                    _clips.SetHeading(Path.Heading);
                    _clips.SeekFrame(progress * _clips.ResolvedVisual().ClipFrameCount(clip));
                }
            }
            return new Vector3(feet.x, feet.y, z);
        }

        public void End(bool ashore)
        {
            if (_figure != null) _figure.EndLadderForeground(ashore);
            if (_playing && _clips != null) _clips.Stop();
            this = default;
        }
    }
}
