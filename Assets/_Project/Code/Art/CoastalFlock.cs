using System;
using HiddenHarbours.Core;
using UnityEngine;
using static System.Math;

namespace HiddenHarbours.Art
{
    /// <summary>Independent of the gull audio roster. Decisions are on a quarter-second grid,
    /// with only pose interpolation, clip playback and visibility on the render clock.</summary>
    public sealed partial class CoastalFlock : MonoBehaviour, IBirdWorld, IWildlifePresence, IWildlifePictures
    {
        const double Tick = .25;
        sealed class Bird
        {
            public BirdPlaceDef Place;
            public BirdHabits Schedule;
            public BirdPose Start, End, Origin, Destination;
            public double JoinDuration;
            public BirdFright Fright;
            public BirdPoint Away;
            public SpriteRenderer Sprite, Shell;
            public SpriteShadow Shadow;
            public double Release = double.NegativeInfinity;
            public Vector2 Drop;
            public BirdPose Shown;
        }

        CoastalBirdLibrary _library;
        Bird[] _birds;
        int _seed;
        double _at = double.NaN, _lastFrame;
        float _fog;
        Vector2 _wind;
        Texture2D _texture;
        Sprite _shell;
        public bool QuietPaths { get; set; }
        Bird _eagle;
        BirdPose _overhead;
        public int PoolSize => (_birds?.Length ?? 0) + 1;
        public int VisibleCount { get; private set; }
        public Transform BirdTransform(int index) => (index == _birds.Length ? _eagle : _birds[index]).Sprite.transform;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            var host = new GameObject("CoastalFlock") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(host);
            host.AddComponent<CoastalFlock>();
        }

        void Awake()
        {
            _library = Resources.Load<CoastalBirdLibrary>("CoastalBirdLibrary");
            if (!_library) { enabled = false; return; }
            QuietPaths = _library.QuietPaths;
            for (int w = 0; w < _walkers.Length; w++) _walkers[w] = new Walker();
            _flush = Resources.Load<BirdHauntLibrary>("BirdHauntLibrary")?.Flush ?? GullFlushTuning.Default;
            SpriteShadow.PrewarmExcludedArt(_library.Eagle.Cells);
            var eagle = MakeSprite(_library.Eagle.Id);
            eagle.sprite = _library.Eagle.Cells[0];
            _eagle = new Bird { Sprite = eagle, Shadow = eagle.gameObject.AddComponent<SpriteShadow>() };
            _eagle.Shadow.CastsGroundContact = false;
            int capacity = 0;
            foreach (var place in _library.Places) capacity += place.Site.cap;
            _birds = new Bird[capacity];
            int i = 0;
            // Library order is the reservation order: the raft yields slots first.
            foreach (var place in _library.Places)
            {
                SpriteShadow.PrewarmExcludedArt(place.Species.Cells);
                for (int slot = 0; slot < place.Site.cap; slot++)
                {
                    var sprite = MakeSprite(place.Id);
                    sprite.sprite = place.Species.Cells[0];
                    var shadow = sprite.gameObject.AddComponent<SpriteShadow>();
                    shadow.CastsGroundContact = false;
                    var bird = new Bird { Place=place, Sprite=sprite, Shadow=shadow };
                    if (place.Species.Profile.habit == "forager")
                    {
                        bird.Shell = MakeSprite("Falling mussel");
                        bird.Shell.sprite = Mussel();
                    }
                    _birds[i++] = bird;
                }
            }
        }

        SpriteRenderer MakeSprite(string label)
        {
            var node = new GameObject(label);
            node.SetActive(false);
            node.transform.SetParent(transform,false);
            return node.AddComponent<SpriteRenderer>();
        }

        Sprite Mussel()
        {
            if (_shell) return _shell;
            _texture = new Texture2D(3,3,TextureFormat.RGBA32,false) { filterMode=FilterMode.Point };
            Color32 dark = new(47,63,94,255), blue = new(100,121,158,255), light = new(179,192,214,255);
            _texture.SetPixels32(new Color32[] { default,dark,default, dark,blue,dark, default,light,blue });
            _texture.Apply(false,true);
            return _shell = Sprite.Create(_texture,new Rect(0,0,3,3),new Vector2(.5f,.5f),32);
        }

        void OnDestroy()
        {
            if (_shell) Destroy(_shell);
            if (_texture) Destroy(_texture);
        }

        void OnDisable()
        {
            WildlifePresences.Unregister(this);
            HideAll();
        }

        /// <summary>The birds drawn now, for a camera, where they are drawn: one on the wing is up in the picture, not
        /// on the ground under it.</summary>
        public int Count => VisibleCount;

        public int CopySightings(WildlifeSighting[] into)
        {
            if (into == null || _birds == null) return 0;
            int n = 0;
            for (int i = 0; i <= _birds.Length && n < into.Length; i++)
            {
                Bird bird = i == _birds.Length ? _eagle : _birds[i];
                if (!bird.Sprite.gameObject.activeSelf) continue;
                BirdSpeciesDef species = i == _birds.Length ? _library.Eagle : bird.Place.Species;
                into[n++] = BirdPhotoStates.Sight(species.Photo, bird.Shown.State, bird.Shown.Surface == "air", species.Id,
                                                  bird.Sprite.transform.position, i);
            }
            return n;
        }

        /// <summary>The bird, and the shell it has let fall.</summary>
        public int CopyPictures(string subjectId, int key, Renderer[] into, int count)
        {
            if (_birds == null || key < 0 || key > _birds.Length) return count;
            Bird bird = key == _birds.Length ? _eagle : _birds[key];
            BirdSpeciesDef species = key == _birds.Length ? _library.Eagle : bird.Place.Species;
            if (!string.Equals(species.Id, subjectId, System.StringComparison.Ordinal)) return count;
            if (count < into.Length && bird.Sprite.gameObject.activeSelf) into[count++] = bird.Sprite;
            if (count < into.Length && bird.Shell && bird.Shell.gameObject.activeSelf) into[count++] = bird.Shell;
            return count;
        }

        void HideAll()
        {
            if (_birds == null) return;
            Show(_eagle.Sprite,false);
            foreach (var bird in _birds)
            {
                Show(bird.Sprite,false);
                if (bird.Shell) Show(bird.Shell,false);
            }
            VisibleCount = 0;
            _at = double.NaN;
        }

        static void Show(SpriteRenderer sr, bool active)
        {
            if (sr.gameObject.activeSelf != active) sr.gameObject.SetActive(active);
        }

        void Bind(int seed)
        {
            _seed = seed;
            int i = 0;
            foreach (var place in _library.Places)
            {
                // Both herons have distinct territories. The same-species list keeps ownership
                // deterministic if another place is added to either one's circuit.
                int n = 0;
                foreach (var other in _library.Places) if (other.Species == place.Species) n++;
                var sites = new BirdSite[n];
                n = 0;
                foreach (var other in _library.Places) if (other.Species == place.Species) sites[n++] = other.Site;
                BirdPoint Footing(BirdPoint point, double tide) =>
                    place.Footing(point,(float)tide,GameServices.TidalTerrain,GameServices.StillWater);
                for (int slot = 0; slot < place.Site.cap; slot++)
                    _birds[i++].Schedule = new BirdHabits(seed,place.Species.Profile,sites,place.Site,slot,this,Footing,GameServices.SecondsPerDay);
            }
        }

        public int Season(double t) => (int)GameCalendar.AtSeconds(t,GameServices.Config).Season;
        public int Day(double t)
        {
            var cfg = GameServices.Config;
            return cfg ? (int)Floor(t/cfg.SecondsPerDay)+cfg.StartDayOfYear :
                (int)Floor(t/GameConfig.DefaultSecondsPerDay)+GameConfig.DefaultDaysPerSeason;
        }
        // All slots ask for the same ten-second grid and the same weather look-ahead.
        // Cache only within this decision. No forecast survives a region or time jump.
        readonly (double seconds, double value)[] _tides = new (double,double)[32];
        readonly (double seconds, double value)[] _storms = new (double,double)[32];
        readonly (double seconds, double value)[] _fogs = new (double,double)[32];
        int _tideCount, _stormCount, _fogCount;

        public double Tide(double t)
        {
            for (int i = 0; i < _tideCount; i++) if (_tides[i].seconds == t) return _tides[i].value;
            double h = GameServices.Environment?.TideHeightAt(t) ?? 0;
            if (_tideCount < _tides.Length) _tides[_tideCount++] = (t,h);
            return h;
        }

        public double Storm(double t)
        {
            for (int i = 0; i < _stormCount; i++) if (_storms[i].seconds == t) return _storms[i].value;
            double h = GameServices.Environment?.SeaState01At(t) ?? 0;
            if (_stormCount < _storms.Length) _storms[_stormCount++] = (t,h);
            return h;
        }
        public double Fog(double t)
        {
            if (GameServices.Environment is not IVisibilitySource source) return _fog;
            for (int i = 0; i < _fogCount; i++) if (_fogs[i].seconds == t) return _fogs[i].value;
            double h = 1-source.VisibilityAt(t);
            if (_fogCount < _fogs.Length) _fogs[_fogCount++] = (t,h);
            return h;
        }

        internal BirdFright.Phase Reaction(int index) => _birds[index].Fright.Mode;
        internal BirdPose Decision(int index) => _birds[index].Start;
        internal BirdPose Drawn(int index, double now) => Interpolate(_birds[index],now-_at);

        internal void LateUpdate()
        {
            var clock = GameServices.Clock;
            var env = GameServices.Environment;
            if (clock == null || env == null || !WalkedPaths.IsLive(_library.Places[0].RegionId))
            {
                if (!double.IsNaN(_at)) HideAll();
                return;
            }
            WildlifePresences.Register(this);   // again after a new session has emptied the list
            double now = clock.TotalSeconds;
            double at = Floor(now/Tick)*Tick;
            bool reset = double.IsNaN(_at) || now < _lastFrame ||
                now-_lastFrame > _library.ResetGapSeconds || _seed != env.WorldSeed;
            _lastFrame = now;
            if (_birds[0].Schedule == null || _seed != env.WorldSeed) Bind(env.WorldSeed);
            double hour = now / GameServices.SecondsPerDay * 24;
            _overhead = _library.Pass.At(_library.Eagle.Profile,_seed,Day(now),hour%24,GameServices.SecondsPerDay/24d);
            if (reset || at != _at)
            {
                _at = reset ? at : _at+Tick;
                var sample = env.Sample();
                _wind = sample.WindVector;
                _fog = 1-sample.Visibility;
                // One real transform sample. Replay any missed decisions without
                // pretending the entire displacement happened in one physics tick.
                ReadThreats(reset,now);
                for (;; _at += Tick)
                {
                    _tideCount = _stormCount = _fogCount = 0;
                    for (int i = 0; i < _birds.Length; i++) Decide(_birds[i],i,reset);
                    if (_at == at) break;
                }
            }

            var camera = AmbientGlobals.ResolveCamera();
            if (!camera) { HideAll(); return; }
            Vector2 centre = camera.transform.position;
            float half = camera.orthographicSize;
            int room = _library.CombinedLimit;
            if (GameServices.BirdPresence is GullFlock gulls)
                for (int i = 0; i < gulls.BirdCount; i++)
                    if (gulls.BirdTransform(i).gameObject.activeSelf) room--;
            VisibleCount = 0;
            float eagleLift = (float)_overhead.Z*IsoGround.HeightScale;
            Vector2 eagleAt = new((float)_overhead.X,(float)_overhead.Y+eagleLift);
            bool passing = _overhead.Here && room > 0 && Abs(eagleAt.x-centre.x) < half*camera.aspect+1 &&
                Abs(_overhead.Y-centre.y+eagleLift*.5) < half+eagleLift*.5+2;
            if (passing)
            {
                Draw(_eagle,_overhead,eagleAt,eagleLift,_library.Eagle);
                room--;
                VisibleCount++;
            }
            Show(_eagle.Sprite,passing);
            foreach (var bird in _birds)
            {
                var pose = Interpolate(bird,now-_at);
                if (bird.Shell) DrawShell(bird,pose,now);
                float lift = (float)pose.Z*IsoGround.HeightScale;
                if (pose.Surface == "wading") lift -= bird.Place.Species.Waterline*IsoGround.HeightScale;
                Vector2 atScreen = new((float)pose.X,(float)pose.Y+lift);
                bool visible = room > 0 && pose.Here && !pose.Hidden &&
                    Abs(atScreen.x-centre.x) < half*camera.aspect+1 && Abs(atScreen.y-centre.y) < half+2;
                if (visible)
                {
                    room--;
                    VisibleCount++;
                    Draw(bird,pose,atScreen,lift,bird.Place.Species);
                }
                Show(bird.Sprite,visible);
            }
        }

        static void Draw(Bird bird, BirdPose pose, Vector2 position, float lift, BirdSpeciesDef species)
        {
            var sr = bird.Sprite;
            bird.Shown = pose;
            sr.transform.position = position;
            sr.color = AmbientGlobals.DayNightTint;
            var cell = species.Cell(pose);
            if (sr.sprite != cell) sr.sprite = cell;
            sr.sortingOrder = pose.Wing || pose.Surface == "air" ? SortingBands.AboveDecor :
                YSortSprite.OrderFor((float)pose.Y,SortingBands.DecorBase,SortingBands.OrdersPerMetre,
                    SortingBands.DecorFloor,SortingBands.DecorCeiling);
            bird.Shadow.FootOffset = lift;
            bird.Shadow.HeightAboveGround = (float)pose.Z;
        }

        static BirdPose Interpolate(Bird bird, double dt)
        {
            var a = bird.Start;
            var b = bird.End;
            if (!a.Here || !b.Here) return a;
            var p = a;
            p.Age += dt;
            if ((a.State != b.State || a.Hidden != b.Hidden) && b.Age < Tick && dt >= Tick-b.Age)
            {
                p = b;
                p.Age -= Tick-dt;
            }
            p.Frame = bird.Place.Species.Profile.Clip(p.State).Frame(p.Age);
            double u = dt/Tick;
            p.X = GullSchedule.Lerp(a.X,b.X,u);
            p.Y = GullSchedule.Lerp(a.Y,b.Y,u);
            p.Z = GullSchedule.Lerp(a.Z,b.Z,u);
            if (a.State != b.State && (a.Surface == "air") != (b.Surface == "air"))
            {
                // Ground clips carry their height in the picture, flying ones in the pose.
                // Hand it over at the moment of the change, so the body neither hops nor sinks.
                var sp = bird.Place.Species.Profile;
                double turn = b.Age < Tick ? Tick-b.Age : Tick;
                BirdClip from = sp.Clip(a.State), to = sp.Clip(b.State);
                double hand = from.baked_z[from.Frame(a.Age+turn)]-to.baked_z[to.Frame(b.Age-Tick+turn)];
                if (b.Surface == "air") p.Z = dt < turn ? a.Z : GullSchedule.Lerp(Max(0,hand),b.Z,(dt-turn)/b.Age);
                else p.Z = dt < turn ? GullSchedule.Lerp(a.Z,Max(0,-hand),dt/turn) : b.Z;
            }
            return p;
        }

        void DrawShell(Bird bird, BirdPose pose, double now)
        {
            var sp = bird.Place.Species.Profile;
            if (pose.State == "drop" && pose.Frame >= 1 && now-bird.Release > sp.Clip("drop").Length)
            {
                bird.Release = now-pose.Age+sp.Clip("drop").ms/1000;
                double angle = pose.Dir*PI/4;
                bird.Drop = new Vector2((float)(pose.X+Sin(angle)*_library.BillReach),
                    (float)(pose.Y+Cos(angle)*_library.BillReach+_library.BillHeight));
            }
            double t = now-bird.Release, height = sp.drop_m-.5*_library.ShellGravity*t*t;
            if (height >= 0)
            {
                bird.Shell.transform.position = bird.Drop+Vector2.up*((float)height*IsoGround.HeightScale);
                bird.Shell.sortingOrder = SortingBands.AboveDecor;
            }
            Show(bird.Shell,height >= 0);
        }
    }
}
