#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using HiddenHarbours.App;
using HiddenHarbours.Art;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    // Staged positions, real cast presenter and game camera. No region edits.
    public class WeatherOutfitPlates
    {
        class Stand : ICharacterFigureAshoreStand, IFigureShelter
        {
            public IsoCharacterSprite FigureCharacter { get; set; }
            public Transform FigureHull { get; set; }
            public Vector3 FigureStandRigMetres { get; set; }
            public float FigureDeckBearingDegrees { get; set; }
            public string FigureKey => FigureCharacter.Visual.Id;
            public bool Indoors { get; set; }
            public CharacterFigurePresenter Presenter => FigureCharacter.GetComponent<CharacterFigurePresenter>();
        }

        sealed class StagedStand : Stand, IAttireWeather
        {
            public Reading Weather;
            public bool Cold => Weather.Cold;
            public bool Raining => Weather.Raining;
        }

        sealed class Reading
        {
            public bool Cold { get; set; }
            public bool Raining { get; set; }
        }

        sealed class PlateSave : ISaveService
        {
            public SaveData Current { get; } = new SaveData();
            public bool GetFlag(string key) => key == ArrivalOpening.ArrivedFlagKey;
            public void SetFlag(string key, bool value) { }
            public void Save() { }
        }

        WharfNightStage _stage;
        ISaveService _before;
        bool _intro;
        string _path;
        readonly Reading _reading = new Reading();
        int _day = 56;
        float _hour = 13f;

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (_stage == null) yield break;
            LocalWeather.Clear();
            GameServices.Save = _before;
            Time.timeScale = 1;
            Time.captureFramerate = 0;
            yield return _stage.TearDown();
            GameServices.Reset();
            GameServices.OpeningCinematicRunning = _intro;
            LogAssert.ignoreFailingMessages = false;
        }

        Stand Place(CharacterVisualDef visual, Vector2 at, float heading, float speed = 0, bool ashore = true)
        {
            var go = _stage.Track(new GameObject(visual.Id));
            go.transform.position = at;
            go.AddComponent<SpriteRenderer>();
            if (ashore) go.AddComponent<YSortSprite>().Dynamic = true;
            var sprite = go.AddComponent<IsoCharacterSprite>();
            sprite.Configure(visual);
            sprite.HoldHeading(heading);
            sprite.HoldSpeed(speed);
            Stand stand = ashore ? new StagedStand { Weather = _reading } : new Stand();
            stand.FigureCharacter = sprite;
            CharacterFigurePresentation.Service.Attach(go, stand);
            return stand;
        }

        IEnumerator Settle(int frames = 4)
        {
            for (int f = 0; f < frames; ++f)
            {
                GameServices.Clock.SeekTo((_day + _hour / 24.0) * GameServices.Config.SecondsPerDay);
                yield return null;
            }
        }

        IEnumerator Aim(Vector2 at, float zoom=11.25f)
        {
            if (!_stage.Camera) yield return _stage.FrameOn(at);
            var follow = _stage.Camera.GetComponent<CameraFollow>();
            var anchor = _stage.Track(new GameObject("Framing"));
            anchor.transform.position = at;
            follow.Target = anchor.transform;
            follow.Smooth = 1000;
            follow.SetFraming(zoom, 0);
            Time.timeScale = 1;
            yield return Settle(20);
        }

        Texture2D Panel(int w, int h) => _stage.Track(new Texture2D(w, h, TextureFormat.RGBA32, false));
        void Tile(Texture2D panel, byte[] pixels, Vector2 centre, int col, int row, int w, int h)
        {
            Vector3 p = _stage.Camera.WorldToScreenPoint(centre);
            int x = Mathf.RoundToInt(p.x) - w / 2, y = Mathf.RoundToInt(p.y) - h / 2;
            var tile = new Color32[w*h];
            for (int j=0; j<h; ++j)
                for (int i=0; i<w; ++i)
                {
                    int index = 4*((j+y)*_stage.Width+i+x);
                    tile[j*w+i] = new Color32(pixels[index],pixels[index+1],pixels[index+2],255);
                }
            panel.SetPixels32(col*w, panel.height-(row+1)*h, w,h,tile);
        }
        void Write(Texture2D panel, string name)
        {
            panel.Apply();
            File.WriteAllBytes(Path.Combine(_path,name+".png"),panel.EncodeToPNG());
        }

        [UnityTest, Timeout(1200000)]
        public IEnumerator CastDoorStreetAndDeck()
        {
            WharfNightStage.RequireAGraphicsDevice();
            _path = System.Environment.GetEnvironmentVariable("HH_ATTIRE_PATH");
            if (string.IsNullOrEmpty(_path)) Assert.Ignore("Opt-in weather plates");
            Assert.AreNotEqual(Path.GetFullPath(SaveStore.DefaultPath), Path.GetFullPath(SaveStore.ActivePath));
            _before = GameServices.Save;
            _intro = GameServices.OpeningCinematicRunning;
            GameServices.Save = new PlateSave();
            _stage = new WharfNightStage("StPeters", "weather");
            yield return _stage.Load();
            ShellFlow.ContinueGame();
            foreach (var opening in Object.FindObjectsByType<ArrivalOpening>(FindObjectsSortMode.None)) opening.enabled = false;
            if (ShellFlow.WorldInputBlocked) ShellFlow.Reset();
            InteractionGate.Reset();
            Time.captureFramerate = 60;
            GameServices.Clock.IsPaused = GameServices.Clock.IsHeld = false;
            var tavern = Object.FindObjectsByType<BuildingInterior>(FindObjectsSortMode.None)
                .First(b=>b.GetComponent<TavernDoor>());
            Vector2 door = tavern.DoorWorld;
            var fp = tavern.Footprint;
            Vector2 outward = fp.ModelToWorld(fp.WorldToModel(door) + Vector2.up * Mathf.Sign(fp.DoorSign)) - door;
            Vector2 street = door + 5 * outward;
            var player = GameServices.PlayerTransform;
            Assert.IsNotNull(player);
            var body = player.GetComponent<Rigidbody2D>();
            void MovePlayer(Vector2 p)
            {
                if (body) { body.linearVelocity = Vector2.zero; body.position = p; }
                player.position = p;
                foreach (var r in player.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = true;
            }
            MovePlayer(street + Vector2.right*10);

            var cast = AssetDatabase.FindAssets("t:CharacterVisualDef",new[]{"Assets/_Project/Data/Characters"})
                .Select(g=>AssetDatabase.LoadAssetAtPath<CharacterVisualDef>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(v=>v && v.WinterOutfit).OrderBy(v=>v.name).ToArray();
            Assert.IsNotEmpty(cast);
            CharacterVisualDef Who(string stem) => cast.First(v=>v.name==stem+"Iso");
            bool doorsOnly = System.Environment.GetEnvironmentVariable("HH_ATTIRE_DOORS_ONLY") == "1";
            foreach (bool close in doorsOnly ? System.Array.Empty<bool>() : new[] {false,true})
            {
                yield return Aim(street+Vector2.up*0.7f,close?6.75f:11.25f);
                int w = close ? 168 : 108;
                int h = close ? 300 : 188;
                Debug.Log($"[wardrobe] Close={close} pixels/m={_stage.Height / (2*_stage.Camera.orthographicSize)}");
                for (int start=0; start<cast.Length; start+=6)
                {
                    var page = cast.Skip(start).Take(6).ToArray();
                    var sheet = Panel(6*w,page.Length*h);
                    // The last two positions along the verge are behind the flowers.
                    // Use the same two unobstructed marks on the path for every pair.
                    for (int first=0; first<page.Length; first+=2)
                    {
                        var group = page.Skip(first).Take(2)
                            .Select((v,i)=>Place(v,street+Vector2.right*((i-1.5f)*1.45f),180)).ToArray();
                        for (int col=0; col<6; ++col)
                        {
                            _reading.Cold = col>=2;
                            _reading.Raining = col>=4;
                            foreach (var s in group) s.FigureCharacter.HoldHeading(col%2==0 ? 180 : 0);
                            yield return Settle();
                            byte[] frame = _stage.Capture();
                            for (int row=0; row<group.Length; ++row)
                            {
                                var s=group[row];
                                var v=s.FigureCharacter.Visual;
                                Assert.IsNotNull(s.Presenter.AshoreFigure, s.FigureKey+" "+s.Presenter.WhyNot);
                                Assert.AreSame(col<2?null:col<4?v.WinterOutfit:v.RainOutfit, s.Presenter.AshoreFigure.Attire);
                                Tile(sheet, frame, (Vector2)s.FigureCharacter.transform.position+Vector2.up*0.76f,col,first+row,w,h);
                            }
                        }
                        foreach (var s in group) s.FigureCharacter.gameObject.SetActive(false);
                        yield return Settle();
                    }
                    Write(sheet, (close?"Close-":"Cast-")+(start/6+1));
                }
            }
            _reading.Cold = true;
            _reading.Raining = false;
            _hour = 13f;
            Vector2 focus = door + Vector2.up * 0.55f;
            yield return Aim(focus, 6.75f);
            Assert.AreSame(_stage.Camera, Camera.main);
            foreach (bool entering in new[] { false, true })
            {
                Vector2 inside = door - 2 * outward, outside = door + 2 * outward;
                var route = new RoutinePlan(new[] { 0f }, entering ? new[] { outside, inside } : new[] { inside, outside },
                    new[] { 0 }, new[] { 2 }, new[] { 4f }, new[] { RoutineActivity.Home }, new[] { 180f },
                    entering ? null : new[] { 2f }, entering ? new[] { 2f } : null, 1f);
                var walker = Place(Who("Basil"), entering ? outside : inside, entering ? 0 : 180, 1.4f);
                var visual = walker.FigureCharacter.Visual;
                var crossing = Panel(3 * 260, 2 * 360);
                var threshold = Panel(2 * 390, 480);
                float[] distances = { 0.6f, 1.4f, 1.9f, 2.1f, 2.6f, 3.4f };
                for (int j = 0; j < distances.Length; j++)
                {
                    RoutinePose pose = route.SampleAt(distances[j], 1f);
                    MovePlayer(pose.Position + Vector2.right * 0.36f);
                    walker.FigureCharacter.transform.position = pose.Position;
                    walker.Indoors = pose.Shelter != RoutineShelter.Outdoors;
                    yield return Settle(14);
                    Assert.AreEqual(j < 3 ? !entering : entering, walker.Indoors);
                    Assert.AreSame(entering ? visual.WinterOutfit : null, walker.Presenter.AshoreFigure.Attire,
                        "Keep the approach outfit through a visible crossing.");
                    var frame = _stage.Capture();
                    Vector2 centre = pose.Position + Vector2.up * 0.85f;
                    Tile(crossing, frame, centre, j % 3, j / 3, 260, 360);
                    if (j == 2 || j == 3) Tile(threshold, frame, centre, j - 2, 0, 390, 480);
                }
                Write(crossing, entering ? "Tavern-entry" : "Tavern-exit");
                Write(threshold, entering ? "Threshold-entry" : "Threshold-exit");
                Vector3 last = walker.FigureCharacter.transform.position;
                walker.FigureCharacter.transform.position = _stage.Camera.ViewportToWorldPoint(
                    new Vector3(2f, 0.5f, _stage.Camera.WorldToViewportPoint(last).z));
                yield return Settle();
                Assert.AreSame(entering ? null : visual.WinterOutfit, walker.Presenter.AshoreFigure.Attire);
                walker.FigureCharacter.transform.position = last;
                yield return Settle();
                Assert.AreSame(entering ? null : visual.WinterOutfit, walker.Presenter.AshoreFigure.Attire);
                walker.FigureCharacter.gameObject.SetActive(false);
            }

            MovePlayer(street+Vector2.right*10);
            if (doorsOnly) yield break;
            _hour = 19.5f;
            yield return Aim(street + Vector2.up*1.25f);
            var friends = new[] { "AuntGinny","JuniorPoirier","RoseMacIsaac","Hubert" }
                .Select((s,k)=>Place(Who(s),street+Vector2.right*((k-1.5f)*1.7f)+Vector2.up*(k%2)*0.6f,135,1.4f)).ToArray();
            var road = Panel(800,3*420);
            for (int j=0; j<3; j++)
            {
                _reading.Cold=j>0;
                if (j==2) foreach(var s in friends) s.FigureCharacter.transform.position+=Vector3.right*0.65f;
                yield return Settle(12);
                Tile(road,_stage.Capture(),street+Vector2.up*1.3f,0,j,800,420);
            }
            Write(road,"Tavern-street");
            foreach (var s in friends) s.FigureCharacter.gameObject.SetActive(false);

            // The skipper and hand use the live calendar and rain emitter.
            // Start on a dry winter noon, then let the squall take precedence.
            _hour=12f;
            int days = GameServices.DaysPerSeason;
            _day = (int)Season.HardWinter * days - GameServices.Config.StartDayOfYear;
            if (_day < 0) _day += 4 * days;
            Vector2 sea=door + Vector2.down*120f;
            MovePlayer(sea);
            var go=_stage.Track(new GameObject("Lobster boat"));
            go.SetActive(false);
            go.transform.position=sea;
            var boat=go.AddComponent<MooredBoat>();
            boat.Configure(AssetDatabase.LoadAssetAtPath<BoatOwnerDef>("Assets/_Project/Data/Boats/Owners/ArsenaultLeo.asset"),90f);
            go.SetActive(true);
            yield return Aim(sea+Vector2.up);
            var skipper=(ICharacterFigureStand)boat;
            Assert.IsNotNull(skipper.FigureHull,"skipper hull");
            var hand=Place(Who("JuniorPoirier"),sea,180,ashore:false);
            hand.FigureHull=skipper.FigureHull;
            hand.FigureDeckBearingDegrees=95;
            int hint=-1;
            Vector2 deck=boat.Visual.Deck.ClampToWalkable(new Vector2(0,-3),ref hint,out float height);
            hand.FigureStandRigMetres=new Vector3(deck.x,deck.y,height);
            var boatStrip=Panel(960,3*390);
            for(int j=0;j<3;j++)
            {
                if (j==0)
                {
                    for (int d=1; d<days && VisibleRain.Intensity01>0; ++d)
                    {
                        ++_day;
                        yield return Settle(36);
                    }
                }
                if(j==1)
                {
                    LocalWeather.SetSquall(new LocalSquall(0,Vector2.right,0,0,Color.white,1,new Vector2(1.6f,1.5f)));
                }
                hand.FigureDeckBearingDegrees=j==2?140:90;
                yield return Settle(j==1 ? 150 : 36);
                var leo=skipper.FigureCharacter.GetComponent<CharacterFigurePresenter>();
                if (j==0)
                {
                    Assert.AreSame(hand.FigureCharacter.Visual.WinterOutfit,hand.Presenter.Figure.Attire);
                    Assert.AreSame(skipper.FigureCharacter.Visual.WinterOutfit,leo.Figure.Attire);
                }
                Debug.Log($"[wardrobe] Leo {leo.WhyNot} {leo.Figure?.Attire?.Id} Junior {hand.Presenter.WhyNot} {hand.Presenter.Figure?.Attire?.Id}");
                Tile(boatStrip,_stage.Capture(),sea+Vector2.up*1.2f,0,j,960,390);
            }
            Write(boatStrip,"Rain-on-deck");
            Assert.AreSame(hand.FigureCharacter.Visual.RainOutfit,hand.Presenter.Figure.Attire);
            Assert.AreSame(skipper.FigureCharacter.Visual.RainOutfit,
                skipper.FigureCharacter.GetComponent<CharacterFigurePresenter>().Figure.Attire);
        }
    }
}
#endif
