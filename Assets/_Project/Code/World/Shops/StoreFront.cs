using System.Collections.Generic;
using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>One store's front</b>: its name board and lamps on the face above the awning, shown except while the
    /// player is inside (the wall is taken away then), and its displays, out only while the store is open.
    /// A lamp's light is asked of the village's lamp look through Core (<see cref="GroundPropPresentation"/>),
    /// so it comes on with the dark exactly as every other village lamp does.
    /// Built once under the building (so it moves and unloads with it) by <see cref="StoreFrontsDirector"/>.
    /// It looks at the clock every <see cref="StoreFrontDef.CheckRealSeconds"/> and only touches the displays
    /// when the open state changes, so it costs nothing between the two changes a day. No state is saved:
    /// open or closed is worked out from the hour each time (rule 5).
    /// </summary>
    public sealed class StoreFront : MonoBehaviour
    {
        private StoreFrontDef _def;
        private readonly List<GameObject> _displays = new List<GameObject>();
        private readonly List<GameObject> _closedOnly = new List<GameObject>();
        private readonly List<GameObject> _onWall = new List<GameObject>();
        private readonly List<GameObject> _lamps = new List<GameObject>();
        private readonly List<GameObject> _openLamps = new List<GameObject>();
        private readonly List<GameObject> _nightPictures = new List<GameObject>();
        private readonly List<GameObject> _nightWhileOpen = new List<GameObject>();
        // Per night picture: its renderer, its shut picture and its open picture (null when it has none).
        private readonly List<(SpriteRenderer renderer, Sprite shut, Sprite open)> _nightSwaps =
            new List<(SpriteRenderer, Sprite, Sprite)>();
        private int _night = -1;   // -1 not yet decided, 0 day, 1 night
        private readonly List<GameObject> _nightUntil = new List<GameObject>();
        private readonly List<float> _nightUntilHour = new List<float>();
        private float _hour = -1f;   // the hour last looked at, for the pictures put out early; -1 not yet
        private BuildingInterior _building;
        private float _sinceCheck;
        private int _shown = -1;   // -1 not yet decided, 0 put away, 1 out
        private int _wallShown = -1;   // -1 not yet decided, 0 hidden (he is inside), 1 shown

        /// <summary>The front's definition.</summary>
        public StoreFrontDef Def => _def;

        /// <summary>True while the displays are out.</summary>
        public bool DisplaysOut => _shown == 1;

        /// <summary>True once the hour has been looked at and the store is shut: the pieces out only while
        /// closed are up (unless the wall is away), the displays in.</summary>
        public bool ShowsClosed => _shown == 0;

        /// <summary>True while the pieces on the wall (the board, its lamps) show: whenever the player is not inside.</summary>
        public bool WallPiecesShown => _wallShown != 0;

        /// <summary>The lamps' light points, one per lamp, each a child of its lamp.</summary>
        public IReadOnlyList<GameObject> LampLights => _lamps;

        /// <summary>Builds the front's pieces under <paramref name="building"/>. Public so a test can build one.</summary>
        public static StoreFront Build(StoreFrontDef def, Transform building)
        {
            var go = new GameObject("StoreFront");
            go.transform.SetParent(building, false);
            var front = go.AddComponent<StoreFront>();
            front.Configure(def);
            return front;
        }

        private void Configure(StoreFrontDef def)
        {
            _def = def;
            _building = GetComponentInParent<BuildingInterior>();
            if (def == null || def.Pieces == null) return;
            foreach (StoreFrontPiece piece in def.Pieces)
            {
                if (piece == null) continue;
                var go = new GameObject(string.IsNullOrEmpty(piece.Id) ? "piece" : piece.Id);
                go.transform.SetParent(transform, false);
                go.transform.localPosition = piece.Offset;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = piece.Sprite;
                sr.sortingOrder = piece.SortingOrder;
                if (def.Material != null) sr.sharedMaterial = def.Material;
                if (piece.OnlyWhileOpen) _displays.Add(go);
                // Until the hour is first looked at the front reads as open (the displays stand), so a piece
                // out only while shut starts put away rather than showing beside its open twin.
                if (piece.OnlyWhileClosed) { _closedOnly.Add(go); go.SetActive(false); }
                if (piece.HideWhileInside) _onWall.Add(go);
                if (piece.Glows)
                {
                    GameObject light = Light(go, piece);
                    _lamps.Add(light);
                    if (piece.GlowsOnlyWhileOpen) _openLamps.Add(light);
                }
                if (piece.NightSprite != null)
                {
                    var lit = new GameObject(go.name + ".night");
                    lit.transform.SetParent(go.transform, false);
                    var litRenderer = lit.AddComponent<SpriteRenderer>();
                    litRenderer.sprite = piece.NightSprite;
                    litRenderer.sortingOrder = def.NightSortingOrder;
                    lit.SetActive(false);
                    _nightPictures.Add(lit);
                    if (piece.NightOnlyWhileOpen) _nightWhileOpen.Add(lit);
                    if (piece.NightUntilHour > 0f) { _nightUntil.Add(lit); _nightUntilHour.Add(piece.NightUntilHour); }
                    if (piece.NightSpriteWhileOpen != null)
                        _nightSwaps.Add((litRenderer, piece.NightSprite, piece.NightSpriteWhileOpen));
                }
            }
        }

        /// <summary>True while the lit night pictures show.</summary>
        public bool NightPicturesShown => _night == 1;

        /// <summary>Shows the lit night pictures when <paramref name="night"/> and hides them otherwise. Returns
        /// true when that changed anything. Public so a test drives it without a clock.</summary>
        public bool ApplyNight(bool night)
        {
            int want = night ? 1 : 0;
            if (want == _night) return false;
            _night = want;
            ShowNightPictures();
            return true;
        }

        /// <summary>Each night picture shows at night; one put out with the lamps (<see
        /// cref="StoreFrontPiece.NightOnlyWhileOpen"/>) also needs the place open.</summary>
        private void ShowNightPictures()
        {
            for (int i = 0; i < _nightPictures.Count; i++)
            {
                GameObject picture = _nightPictures[i];
                if (picture == null) continue;
                bool want = _night == 1 && (_shown != 0 || !_nightWhileOpen.Contains(picture));
                int early = _nightUntil.IndexOf(picture);
                if (early >= 0 && _hour >= 0f && StoreFrontPiece.PutOutAt(_hour, _nightUntilHour[early])) want = false;
                if (picture.activeSelf != want) picture.SetActive(want);
            }
        }

        /// <summary>Tells the front the hour, for the night pictures put out early in the morning (<see
        /// cref="StoreFrontPiece.NightUntilHour"/>). Public so a test drives it without a clock.</summary>
        public void ApplyLateHour(float hourOfDay)
        {
            _hour = hourOfDay;
            if (_nightUntil.Count > 0 && _night != -1) ShowNightPictures();
        }

        private static GameObject Light(GameObject lamp, StoreFrontPiece piece)
        {
            var at = new GameObject(lamp.name + ".light");
            at.transform.SetParent(lamp.transform, false);
            at.transform.localPosition = piece.GlowOffset;
            // The light hangs at the bulb (no lift), so its glow falls on the board under it. Visual only, never saved.
            GroundPropPresentation.Service?.Dress(at, null, new GroundGlow
            {
                Lit = true,
                Color = piece.GlowColor,
                RangeMetres = piece.GlowRangeMetres,
                Intensity = piece.GlowIntensity,
                Flicker01 = 0f,
                HeightMetres = 0f,
            });
            return at;
        }

        /// <summary>Puts the displays out or away for <paramref name="hourOfDay"/>. Returns true when that
        /// changed anything.</summary>
        public bool ApplyHour(float hourOfDay)
        {
            if (_def == null) return false;
            int open = _def.IsOpenAt(hourOfDay) ? 1 : 0;
            if (open == _shown) return false;
            _shown = open;
            for (int i = 0; i < _displays.Count; i++)
                if (_displays[i] != null) ShowAsDecided(_displays[i]);
            for (int i = 0; i < _closedOnly.Count; i++)
                if (_closedOnly[i] != null) ShowAsDecided(_closedOnly[i]);
            for (int i = 0; i < _openLamps.Count; i++)
                if (_openLamps[i] != null) _openLamps[i].SetActive(open == 1);
            // A night picture with an open version wears it while the store is open (windows lit after dark).
            for (int i = 0; i < _nightSwaps.Count; i++)
                if (_nightSwaps[i].renderer != null)
                    _nightSwaps[i].renderer.sprite = open == 1 ? _nightSwaps[i].open : _nightSwaps[i].shut;
            if (_nightWhileOpen.Count > 0 && _night != -1) ShowNightPictures();
            return true;
        }

        /// <summary>The picture each night picture wears now, in piece order (for a test).</summary>
        public IEnumerable<Sprite> NightPictureSprites
        {
            get
            {
                for (int i = 0; i < _nightPictures.Count; i++)
                    if (_nightPictures[i] != null) yield return _nightPictures[i].GetComponent<SpriteRenderer>().sprite;
            }
        }

        /// <summary>A piece is shown when every rule allows it: a display only while open, a closed-only piece
        /// only once the hour says shut, a wall piece only while the player is outside. A piece that is both (the
        /// tavern's lit windows, the card on the door) answers to both, so the hour turning never brings back a
        /// piece the wall took away, nor stepping out one the hour put away.</summary>
        private void ShowAsDecided(GameObject piece)
        {
            bool open = _shown != 0 || !_displays.Contains(piece);
            bool shut = _shown == 0 || !_closedOnly.Contains(piece);
            bool outside = _wallShown != 0 || !_onWall.Contains(piece);
            bool want = open && shut && outside;
            if (piece.activeSelf != want) piece.SetActive(want);
        }

        /// <summary>Hides the wall pieces while <paramref name="inside"/> and shows them otherwise. Returns true
        /// when that changed anything. Public so a test drives it without an occupant.</summary>
        public bool ApplyInside(bool inside)
        {
            int shown = inside ? 0 : 1;
            if (shown == _wallShown) return false;
            _wallShown = shown;
            for (int i = 0; i < _onWall.Count; i++)
                if (_onWall[i] != null) ShowAsDecided(_onWall[i]);
            return true;
        }

        private void OnEnable()
        {
            _sinceCheck = 0f;
            Check();
        }

        private void Update()
        {
            if (_def == null) return;
            // One bool a frame: the wall comes away the moment he steps in, so the sign must too.
            if (_onWall.Count > 0) ApplyInside(_building != null && _building.IsInside);
            _sinceCheck += Time.unscaledDeltaTime;
            if (_sinceCheck < _def.CheckRealSeconds) return;
            _sinceCheck = 0f;
            Check();
        }

        private void Check()
        {
            IGameClock clock = GameServices.Clock;
            if (clock != null)
            {
                ApplyHour(clock.HourOfDay);
                if (_nightUntil.Count > 0) ApplyLateHour(clock.HourOfDay);
                // The board is lit over the same hours as the village's windows (the shared sky's sunset to
                // sunrise), or from the front's own dusk hour when it names one (the tavern's windows).
                if (_nightPictures.Count > 0)
                    ApplyNight(_def.IsLitAt(clock.HourOfDay, WatchFaceState.NightAt(clock.HourOfDay)));
            }
            if (_onWall.Count > 0) ApplyInside(_building != null && _building.IsInside);
        }
    }
}
