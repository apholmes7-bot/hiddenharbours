using UnityEngine;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;

namespace HiddenHarbours.App
{
    /// <summary>
    /// <b>A skipper going up the ladder from his washboard and standing on the planks</b>, after his lines are on.
    /// The climb is <see cref="WashboardCrossing"/>, the one the player and the pot boats' crews make; the figure
    /// ashore is drawn as theirs is (<see cref="NpcPotLandingWalk"/>), and his figure aboard is hidden meanwhile.
    /// </summary>
    public sealed class SkipperAshore : ICharacterFigureAshoreClipStand
    {
        private readonly GameObject _root;
        private readonly SpriteRenderer _body;
        private readonly IsoCharacterSprite _iso;
        private readonly Transform _pose;
        private readonly WashboardCrossing _path;
        private readonly Vector2 _top, _stand;
        private readonly float _lookSeaward, _walkSpeed;
        private float _seconds;
        private CharacterClip _clip;
        private float _progress;

        public IsoCharacterSprite FigureCharacter => _iso;
        public Transform FigureHull => null;
        public Vector3 FigureStandRigMetres => Vector3.zero;
        public float FigureDeckBearingDegrees => 0f;
        public string FigureKey { get; }
        public Renderer ForegroundAgainst { get; private set; }

        /// <summary>Still between the washboard and the planks, so the ladder is his.</summary>
        public bool OnTheLadder { get; private set; } = true;
        public Transform Figure => _root != null ? _root.transform : null;

        public bool TryGetFigureClip(out CharacterClip clip, out float progress)
        {
            clip = _clip;
            progress = _progress;
            return OnTheLadder && clip != CharacterClip.None;
        }

        public SkipperAshore(string key, CharacterVisualDef looks, Transform parent, Transform posedHull,
                             WashboardCrossing path, Vector2 top, Vector2 stand,
                             float lookSeaward, float walkSpeed)
        {
            FigureKey = key;
            _pose = posedHull;
            _path = path;
            _top = top;
            _stand = stand;
            _lookSeaward = lookSeaward;
            _walkSpeed = Mathf.Max(0.1f, walkSpeed);
            _seconds = path.StepSeconds;              // he is on the washboard already
            ForegroundAgainst = posedHull.GetComponent<MeshRenderer>();

            _root = new GameObject("SkipperAshore");
            _root.transform.SetParent(parent, worldPositionStays: true);
            _body = _root.AddComponent<SpriteRenderer>();
            _iso = _root.AddComponent<IsoCharacterSprite>();
            if (looks != null) _iso.Configure(looks);
            Tick(0f);
            CharacterFigurePresentation.Service?.Attach(_root, this);
        }

        public void Tick(float dt)
        {
            if (_root == null) return;
            _seconds += Mathf.Max(0f, dt);
            if (_seconds < _path.Duration)
            {
                _path.Sample(_seconds, _pose, _top, false, out Vector2 feet, out _clip, out _progress);
                Put(feet, _path.Heading, 0f);
                return;
            }
            OnTheLadder = false;
            ForegroundAgainst = null;
            Vector2 way = _stand - _top;
            float walk = way.magnitude / _walkSpeed, t = _seconds - _path.Duration;
            if (t < walk) Put(Vector2.Lerp(_top, _stand, t / walk), ArrivalPilot.CompassOf(way), _walkSpeed);
            else Put(_stand, _lookSeaward, 0f);
        }

        private void Put(Vector2 at, float heading, float speed)
        {
            _root.transform.position = new Vector3(at.x, at.y, 0f);
            _iso.HoldHeading(Mathf.Repeat(heading, 360f));
            _iso.HoldSpeed(speed);
            _body.sortingOrder = Mathf.Clamp(Mathf.RoundToInt(SortingBands.DecorBase - at.y * SortingBands.OrdersPerMetre),
                                             SortingBands.DecorFloor, SortingBands.DecorCeiling);
        }
    }
}
