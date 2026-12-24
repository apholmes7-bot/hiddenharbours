using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.App;
using HiddenHarbours.Art;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Environment;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    public sealed class CoastalPlates
    {
        WharfNightStage _stage;
        ISaveService _previous;
        GameClock _clock;
        CoastalFlock _flock;
        CoastalBirdLibrary _library;
        string _out;
        Transform _walker;

        sealed class PlateSave : ISaveService
        {
            public SaveData Current { get; } = new SaveData();
            public bool GetFlag(string key) => key == ArrivalOpening.ArrivedFlagKey;
            public void SetFlag(string key, bool value) { }
            public void Save() { }
        }

        void Aim(Vector2 pos, float height)
        {
            var cam = _stage.Camera;
            cam.transform.position = new Vector3(pos.x,pos.y,cam.transform.position.z);
            cam.aspect=16f/9; cam.orthographicSize = height*.5f;
        }

        IEnumerator Frame(string name, double seconds, Vector2 centre, float height)
        {
            bool jump = System.Math.Abs(_clock.TotalSeconds-seconds)>1;
            Time.timeScale=1; _clock.IsPaused=true;
            _clock.SeekTo(seconds);
            Aim(centre,height);
            for (int i=0;i<(jump?24:3);i++) yield return null;
            _stage.SavePlate(name+".png",_stage.Capture());
            File.AppendAllText(Path.Combine(_out,"frames.txt"),$"{name} {seconds:F3} {centre} {_flock.VisibleCount}\n");
        }

        double Find(int index, double hour, string state=null)
        {
            var place = _library.Places[index];
            var sites = new[] {place.Site};
            var sched = new BirdHabits(GameServices.Environment.WorldSeed,place.Species.Profile,sites,place.Site,0,_flock);
            for(int day=0;day<28;day++)
            for(int i=0;i<(index==2?3000:300);i++)
            {
                double t = day*1800+hour*75+i*.25;
                var p = sched.Schedule(t);
                if(!p.Here || p.Hidden || (p.Wing && state==null) || (state!=null && p.State!=state)) continue;
                if(index==0 && p.X>104) continue;
                if(index<=1 && p.Surface!="wading")continue;
                if(index==0 && p.State!="stand")continue;
                if(index==0 && _flock.Storm(t)>.35)continue;
                if(index==2 && (p.Age>.25 || _flock.Tide(t)>-1 || p.Y<33 || p.X < -64 || p.X > -50))continue;
                return t;
            }
            throw new System.InvalidOperationException("No sighting "+index+" "+hour);
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator Capture()
        {
            WharfNightStage.RequireAGraphicsDevice();
            _out = System.Environment.GetEnvironmentVariable("HH_COASTAL_PLATES");
            if (string.IsNullOrEmpty(_out)) Assert.Ignore("Opt-in camera evidence");
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath);
            Directory.CreateDirectory(_out);
            _previous = GameServices.Save;
            GameServices.Save = new PlateSave();
            _stage = new WharfNightStage("StPeters",_out,360);
            yield return _stage.Load();
            if (ShellFlow.WorldInputBlocked) ShellFlow.Reset();
            InteractionGate.Reset();
            _clock = Object.FindAnyObjectByType<GameClock>();
            GameServices.Clock = _clock;
            GameServices.Config = _clock.Config;
            _clock.IsPaused = true;
            _clock.IsHeld = false;
            _flock = Resources.FindObjectsOfTypeAll<CoastalFlock>().Single(f=>f.gameObject.scene.IsValid());
            _library = Resources.Load<CoastalBirdLibrary>("CoastalBirdLibrary");
            Vector2 track = new(94.6f,53.79f);
            foreach(var follow in Object.FindObjectsByType<CameraFollow>())
                if(follow.TryGetComponent<Camera>(out var camera))camera.aspect=16f/9;
            yield return _stage.FrameOn(track);
            var cam = _stage.Camera;
            cam.GetComponent<CameraFollow>().enabled = false;
            if(cam.GetComponent("PixelPerfectCamera") is Behaviour lens) lens.enabled = false;
            if (OnFootPresences.Active.Count>0) _walker = OnFootPresences.Active[0];
            if (!_walker)
            {
                _walker = _stage.Track(new GameObject("Walking marker")).transform;
                OnFootPresences.Register(_walker);
            }
            File.WriteAllText(Path.Combine(_out,"frames.txt"),$"{_stage.Width}x{_stage.Height} seed {GameServices.Environment.WorldSeed} region {GameServices.CurrentRegionId} walker {_walker.name}\n");
            double morning = Find(0,9);
            foreach(int index in new[]{0,1})
            foreach(int hour in new[]{9,12,19})
            {
                double t=Find(index,hour);
                var site=_library.Places[index];
                var p=new BirdHabits(GameServices.Environment.WorldSeed,site.Species.Profile,new[]{site.Site},site.Site,0,_flock).Schedule(t);
                Vector2 centre=index==0 ? track : new((float)p.X-4,(float)p.Y-1);
                _walker.position = index==0 ? track : new Vector2((float)p.X-8,(float)p.Y-2);
                foreach(float height in new[]{11.25f,16.875f})
                foreach(bool show in new[]{false,true})
                {
                    _flock.enabled = show;
                    yield return Frame($"{(index==0?"Fen":"Marsh")}-{hour:00}-{(height<12?"normal":"wide")}-{(show?"after":"before")}",t,centre,height);
                }
            }
            foreach(bool paths in new[]{true,false})
            {
                _flock.enabled=false;
                _flock.QuietPaths=paths;
                _flock.enabled=true;
                for(int i=0;i<=60;i++)
                {
                    float m=i*.25f;
                    Vector2 pos = m<7.43f ? Vector2.Lerp(new(86,45),new(91.5f,50),m/7.43f)
                        : m<14.54f ? Vector2.Lerp(new(91.5f,50),new(96,55.5f),(m-7.43f)/7.11f)
                        : Vector2.Lerp(new(96,55.5f),new(99,61),(m-14.54f)/6.26f);
                    _walker.position=pos;
                    yield return Frame($"walk-{paths}-{i:000}",morning+i/12d,pos,11.25f);
                }
            }
            _flock.QuietPaths=true;
            double drop=Find(2,8,"drop");
            _walker.position=new Vector2(-54.48f,45.23f);
            var crows = new Vector2(-57,38.5f);
            // A stationary size reference using the shipped gull's actual landed cell and scale.
            var gull=_stage.Track(new GameObject("Landed gull scale reference"));
            var look=Resources.Load<SeagullVisualDef>("SeagullVisualDef");
            gull.transform.position=new Vector3(-55,38,0);
            gull.transform.localScale=Vector3.one*look.GroundScale;
            var landed=gull.AddComponent<SpriteRenderer>();
            landed.sprite=look.Cell(3,"stand",0);
            landed.sortingOrder=YSortSprite.OrderFor(38,SortingBands.DecorBase,SortingBands.OrdersPerMetre,
                SortingBands.DecorFloor,SortingBands.DecorCeiling);
            gull.AddComponent<SpriteShadow>().CastsGroundContact=false;
            _flock.enabled=false;
            yield return Frame("Flats-before",drop,crows,16.875f);
            _flock.enabled=true;
            for(int i=0;i<36;i++) yield return Frame($"Flats-{i:000}",drop-1.5+i/12d,crows,16.875f);

            gull.SetActive(false);
            foreach(var view in new[]{(track,morning,"fen"),(crows,drop,"flats"),(new Vector2(176,1),morning,"wharf")})
            foreach(bool show in new[]{false,true})
            {
                _flock.enabled=show;
                Aim(view.Item1,11.25f);
                _clock.SeekTo(view.Item2);
                Time.timeScale=1; _clock.IsPaused=false;
                for(int i=0;i<30;i++)yield return null;
                var watch=System.Diagnostics.Stopwatch.StartNew();
                for(int i=0;i<120;i++)yield return null;
                watch.Stop();
                _clock.IsPaused=true; Time.timeScale=0;
                File.AppendAllText(Path.Combine(_out,"timing.txt"),$"{view.Item3} {show} {watch.Elapsed.TotalMilliseconds/120:F2} ms\n");
            }
            int seed = GameServices.Environment.WorldSeed;
            for(int day=0;day<28;day++)
            {
                var h = _library.Pass.StartHour(seed,_flock.Day(day*1800));
                if(double.IsInfinity(h))continue;
                double start=day*1800+h*75;
                _flock.enabled=false; yield return Frame("common-before",start+2,new Vector2(24,48),16.875f); _flock.enabled=true;
                for(int i=0;i<60;i++)yield return Frame($"common-{i:000}",start+10+i/12d,new Vector2(24,48),16.875f);
                break;
            }

            yield return DiveComparison();
            var fleet=Object.FindAnyObjectByType<OwnedFleet>(FindObjectsInactive.Include);
            Assert.IsNotNull(fleet);
            var hulls=AssetDatabase.FindAssets("t:BoatHullDef").Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<BoatHullDef>).Where(h=>h).ToArray();
            fleet.gameObject.SetActive(true);
            var boat=fleet.GetComponent<BoatController>();
            fleet.Configure(hulls,boat,boat.GetComponent<ShipHold>(),boat.GetComponent<SpriteRenderer>());
            boat.GetComponent<Rigidbody2D>().simulated=false;
            boat.enabled=true;
            EventBus.Publish(new ControlModeChanged(ControlMode.Aboard));
            GameServices.Helm.SetPilotedHull(boat);
            fleet.OnBoatPurchased(new BoatPurchased("boat.dory",0));
            double raft=Find(3,10);
            for(int i=0;i<96;i++)
            {
                Vector2 at=new Vector2(76,96+i*.32f);
                boat.transform.SetPositionAndRotation(at,Quaternion.identity);
                boat.GetComponent<Rigidbody2D>().rotation=0;
                if(i==20){_flock.enabled=false;yield return Frame("raft-before",raft+i/12d,at+new Vector2(2,2.4f),21);_flock.enabled=true;}
                yield return Frame($"raft-{i:000}",raft+i/12d,at+new Vector2(2,2.4f),21);
            }
        }

        IEnumerator DiveComparison()
        {
            var visuals=Resources.Load<SeagullVisualDef>("SeagullVisualDef");
            var schools=new List<FishSchool>();
            var view=GameServices.FishSchools as IFishSchoolView;
            Vector2 target=new(78,113);
            double t=700;
            if(view!=null && view.SchoolsInView(GameServices.CurrentRegionBounds,t,schools)>0)
                target=schools.OrderBy(s=>s.DepthMetres).First().Centre;
            var go=_stage.Track(new GameObject("Dive comparison"));
            var sprite=go.AddComponent<SpriteRenderer>();
            var shadow=go.AddComponent<SpriteShadow>();
            shadow.CastsGroundContact=false;
            sprite.sortingOrder=SortingBands.AboveDecor;
            foreach(float speed in new[]{2.5f,4,6,9})
            {
                var def=_stage.Track(Object.Instantiate(visuals));
                var dive=def.States.Single(s=>s.State=="dive");
                dive.ClimbMetresPerSecond=-speed;
                // The 340 ms one-shot chains regardless of height. On this throwaway clone,
                // hold its last frame so TryAlight triggers splash at the water for every speed.
                dive.Next="";
                var b=def.Behaviour;
                var p=new SeagullSimBird {State=b.IndexOf("fly"),IntentState=-1,X=target.x-4,Y=target.y,AltitudeMetres=6,Dir=2,Heading=System.Math.PI/2};
                SeagullStateMachine.Enter(ref p,b.IndexOf("dive"),b);
                Assert.IsTrue(SeagullStateMachine.CommandAlight(ref p,b.IndexOf("splash"),target.x,target.y,-System.Math.PI/2,b));
                for(int i=0;i<48;i++)
                {
                    sprite.sprite=def.Cell(p.Dir,b.IdOf(p.State),p.Frame);
                    float rise=(float)p.AltitudeMetres*IsoGround.HeightScale;
                    go.transform.position=new Vector3((float)p.X,(float)p.Y+rise);
                    shadow.FootOffset=rise;
                    shadow.HeightAboveGround=(float)p.AltitudeMetres;
                    yield return Frame($"dive-{speed:0.0}-{i:000}",t+i/16d,target+new Vector2(-2,2),10);
                    SeagullStateMachine.Step(ref p,62.5,b,default,0,0);
                    SeagullStateMachine.TryAlight(ref p,b);
                }
            }
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if(_stage==null)yield break;
            if(_walker)OnFootPresences.Unregister(_walker);
            if(_flock)_flock.QuietPaths=true;
            yield return _stage.TearDown();
            ShellRestart.DestroyPersistentCore();
            ShellFlow.Reset();
            GameServices.Save=_previous;
        }
    }
}
