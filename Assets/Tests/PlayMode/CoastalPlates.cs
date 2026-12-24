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
                var route=_library.Pass.Route;
                double lead=BirdHabits.Hyp(route[1].x-route[0].x,route[1].y-route[0].y);
                double start=day*1800+h*75+lead/_library.Eagle.Profile.cruise;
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

        static Vector2 OnTrack(Vector2[] path, float metres)
        {
            for(int i=1;i<path.Length;i++)
            {
                float length=Vector2.Distance(path[i-1],path[i]);
                if(metres<=length) return Vector2.Lerp(path[i-1],path[i],metres/length);
                metres-=length;
            }
            return path[^1];
        }

        void Step(double time, Vector2 person)
        {
            _walker.position=person;
            _clock.SeekTo(time);
            _flock.LateUpdate();
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator StPetersEncounters()
        {
            _out=System.Environment.GetEnvironmentVariable("HH_BIRD_MENDS");
            bool film=!string.IsNullOrEmpty(_out);
            _previous=GameServices.Save;
            GameServices.Save=new PlateSave();
            _stage=new WharfNightStage("StPeters",_out??"CoastalTest",360);
            yield return _stage.Load();
            if(ShellFlow.WorldInputBlocked) ShellFlow.Reset();
            InteractionGate.Reset();
            _clock=Object.FindAnyObjectByType<GameClock>();
            GameServices.Clock=_clock;
            GameServices.Config=_clock.Config;
            _clock.IsPaused=true;
            _clock.IsHeld=false;
            _flock=Resources.FindObjectsOfTypeAll<CoastalFlock>().Single(f=>f.gameObject.scene.IsValid());
            _library=Resources.Load<CoastalBirdLibrary>("CoastalBirdLibrary");
            var path=AssetDatabase.LoadAssetAtPath<HiddenHarbours.World.PathDef>(
                "Assets/_Project/Data/Terrain/StPetersPlan/Path_GinnysTrack.asset").Points;
            var anchor=Object.FindObjectsByType<RegionAnchor>().Single(a=>a.RegionId==_library.Places[0].RegionId);
            Assert.True(WalkedPaths.IsLive(anchor.RegionId),"St Peters paths never entered");
            Assert.True(path.All(WalkedPaths.IsOnPath));
            var cam=Camera.main;
            cam.aspect=16f/9;
            if(film)
            {
                Directory.CreateDirectory(_out);
                yield return _stage.FrameOn(path[0]);
                cam=_stage.Camera;
            }
            cam.GetComponent<CameraFollow>().enabled=false;
            if(cam.GetComponent("PixelPerfectCamera") is Behaviour lens) lens.enabled=false;
            _walker=OnFootPresences.Active.Single();
            _walker.GetComponent<Rigidbody2D>().simulated=false;
            var player=new SerializedObject(_walker.GetComponent<HiddenHarbours.Player.PlayerWalkController>());
            float walk=player.FindProperty("_moveSpeed").floatValue;
            float sprint=player.FindProperty("_sprintSpeed").floatValue;
            var traits=Resources.LoadAll<TraitDef>("Traits");
            float fast=walk*TraitMath.FactorOf(traits.Single(x=>x.Id=="trait.speedwalker"),TraitStat.WalkSpeed);
            Assert.Greater(_library.MaxWalkingSpeed,walk*TraitMath.Combine(TraitStat.WalkSpeed,traits));
            Assert.Less(_library.MaxWalkingSpeed,sprint);
            Assert.AreEqual(.02f,Time.fixedDeltaTime,1e-6f);
            double morning=Find(0,9);
            var far=new Vector2(200,190);
            int first=0;
            for(int site=0;site<4;site++)
            {
                var place=_library.Places[site];
                cam.transform.position=new Vector3(place.Centre.x,place.Centre.y,-10);
                cam.orthographicSize=18;
                double t=Find(site,site==2?8:9,site==2?"drop":null);
                Step(t,far);
                var bird=_flock.BirdTransform(first);
                Debug.Log($"BIRD CHECK {site} t={t} {bird.position} {_flock.VisibleCount}");
                Assert.Greater(_flock.VisibleCount,0,place.Id);
                Assert.True(bird.gameObject.activeSelf,place.Id);
                CollectionAssert.Contains(place.Species.Cells,bird.GetComponent<SpriteRenderer>().sprite);
                first+=place.Site.cap;
            }
            cam.transform.position=new Vector3(103,50,-10);
            int errors=0;
            foreach(float speed in new[]{walk,fast,sprint,sprint*fast/walk})
            {
                int flushed=0;
                foreach(int fps in new[]{25,30,45,60,144})
                foreach(double jitter in new[]{0,.1})
                {
                    _flock.enabled=false;
                    _flock.enabled=true;
                    bool fled=false;
                    double elapsed=0;
                    var random=new System.Random(fps);
                    for(;;)
                    {
                        float m=(float)(System.Math.Floor(elapsed/.02)*.02*speed);
                        var pos=OnTrack(path,m);
                        Step(morning+elapsed,pos);
                        fled|=_flock.Reaction(0)==BirdFright.Phase.Away;
                        if(pos==path[^1])break;
                        elapsed+=(1+jitter*(random.NextDouble()*2-1))/fps;
                    }
                    if(fled)flushed++;
                    if(fled!=(speed>=sprint))errors++;
                }
                Debug.Log($"BIRD CHECK speed={speed} flushed {flushed}/10 morning={morning}");
            }
            Assert.IsTrue(_flock.QuietPaths);
            Step(morning,far);
            var fen=_flock.Decision(0);
            Vector2 near=new((float)fen.X-4,(float)fen.Y);
            for(int i=1;i<=9;i++)Step(morning+i*.25,near);
            Debug.Log($"BIRD CHECK stall {_flock.Reaction(0)}");
            Assert.AreEqual(BirdFright.Phase.Away,_flock.Reaction(0));
            Step(morning+2.75,near);
            Debug.Log($"BIRD CHECK stall after {_flock.Reaction(0)}");
            if(_flock.Reaction(0)!=BirdFright.Phase.Away)errors++;

            if(film)
            {
                File.WriteAllText(Path.Combine(_out,"frames.txt"),"");
                _flock.enabled=false;
                _flock.enabled=true;
                var skin=_walker.GetComponent<IsoCharacterSprite>();
                int savedRate=Time.captureFramerate;
                try
                {
                    // Three rendered frames per picture. Keep the gait on the film clock.
                    Time.captureFramerate=90;
                    if(skin)skin.HoldSpeed(fast);
                    for(int i=0;i<=180;i++)
                    {
                        var pos=OnTrack(path,(float)(System.Math.Floor(i/30d/.02)*.02*fast));
                        _walker.position=pos;
                        yield return Frame($"track-{i:000}",morning+i/30d,pos,11.25f);
                    }
                }
                finally
                {
                    Time.captureFramerate=savedRate;
                    if(skin)skin.ReleaseSpeed();
                }
                var bed=_library.Places[2];
                var schedule=new BirdHabits(GameServices.Environment.WorldSeed,bed.Species.Profile,new[]{bed.Site},bed.Site,0,_flock);
                for(double t=600;t<1400;t+=.25)
                {
                    var a=schedule.Schedule(t);
                    var b=schedule.Schedule(t+6);
                    if(!a.Here||a.Wing||!b.Here||b.Wing||b.State!="peck"||_flock.Tide(t)>-1)continue;
                    var v=new Vector2((float)a.X,(float)a.Y);
                    float gap=Vector2.Distance(v,new Vector2((float)b.X,(float)b.Y));
                    if(gap<1.2f||gap>2.4f)continue;
                    Debug.Log($"BIRD CHECK crow {t} {v} gap {gap}");
                    _flock.enabled=false;
                    _flock.enabled=true;
                    _walker.position=v+Vector2.up*6.6f;
                    for(int i=0;i<=144;i++)
                    {
                        yield return Frame($"crow-{i:000}",t+i/12d,v+Vector2.up*2,10);
                        if(i%6==0)Debug.Log($"BIRD FILM {i} {_flock.Reaction(2)} {_flock.Decision(2).State} {_flock.BirdTransform(2).position}");
                    }
                    break;
                }
                foreach(var shot in new[]{("bed",6403.5,2),("raft",10453.25,14),("fog",4281.75,6),("gust",6051d,16),("return",38686.5,2)})
                {
                    var centre=shot.Item3>6?_library.Places[3].Centre:_library.Places[2].Centre;
                    _walker.position=far;
                    for(int i=-1;i<=1;i++)yield return Frame($"{shot.Item1}-{i+1}",shot.Item2+i*.25,centre,15);
                }
            }
            var prev=new BirdPose[first];
            int jumps=0, feet=0, dry=0, splash=0, patter=0, blink=0;
            double max=0;
            for(double t=0;t<28*GameServices.SecondsPerDay;t+=.25)
            {
                Step(t,far);
                for(int i=0;i<first;i++)
                {
                    var a=prev[i];
                    var b=prev[i]=_flock.Decision(i);
                    if(i>=7)
                    {
                        if(b.State is "land" or "takeoff")dry++;
                        if(b.State=="splash_hen")splash++;
                        if(b.State=="patter_hen")patter++;
                    }
                    if(i>=2&&i<7&&a.Here!=b.Here&&t>0&&!(a.Here?a:b).Wing)blink++;
                    if(!a.Here||!b.Here)continue;
                    double d=BirdHabits.Hyp(a.X-b.X,a.Y-b.Y);
                    if(d>5 && jumps++<5)Debug.Log($"BIRD CHECK jump {i} t={t} {a.State}->{b.State} {d}");
                    max=System.Math.Max(max,d);
                    if(i>=2&&i<7&&a.Wing!=b.Wing)
                    {
                        // The last glide step can still cover a quarter-second of cruise.
                        double reach=a.Surface=="air"?_library.Places[2].Species.Profile.cruise*.25:.5;
                        if(d>reach && feet++<5)Debug.Log($"BIRD CHECK foot {i} t={t} {a.State}->{b.State} {d}");
                    }
                }
            }
            Debug.Log($"BIRD CHECK month jumps={jumps} max={max} feet={feet} dry={dry} splash={splash} patter={patter} blink={blink}");
            CheckWarnings(far);
            cam.transform.position=new Vector3(103,50,-10);
            CheckAllocations(morning,far);
            anchor.enabled=false;
            Step(morning,far);
            Assert.Zero(_flock.VisibleCount);
            Assert.False(WalkedPaths.IsLive(anchor.RegionId));
            Assert.Zero(errors,"track or stall");
            Assert.Zero(jumps,"flight interrupted");
            Assert.Zero(dry,"eider on land");
            Assert.Zero(feet,"dropped footing");
            Assert.Zero(blink,"crow appeared or disappeared on the bed");
            Assert.Positive(splash);
            Assert.Positive(patter);
        }

        void CheckAllocations(double morning, Vector2 far)
        {
            Step(morning,far);
            for(int i=1;i<=8;i++)Step(morning+i*.25,far);
            Assert.Greater(_flock.VisibleCount,0);
            long total=0;
            for(int i=9;i<=72;i++)
            {
                _clock.SeekTo(morning+i*.25);
                long before=System.GC.GetAllocatedBytesForCurrentThread();
                _flock.LateUpdate();
                total+=System.GC.GetAllocatedBytesForCurrentThread()-before;
            }
            Debug.Log($"BIRD CHECK 64 warmed decisions {total} bytes");
            Assert.Zero(total);
        }

        void CheckWarnings(Vector2 far)
        {
            var env=new SerializedObject((EnvironmentService)GameServices.Environment);
            var seed=env.FindProperty("_worldSeed");
            int original=seed.intValue;
            int returns=0, flights=0;
            double worst=0;
            try
            {
                for(int n=0;n<32;n++)
                {
                    seed.intValue=original+n;
                    env.ApplyModifiedPropertiesWithoutUndo();
                    foreach(int slot in new[]{0,1,2,3,4,5,6})
                    {
                        int site=Mathf.Min(slot,2);
                        var sp=_library.Places[site].Species.Profile;
                        double t=600+n*2;
                        Step(t,far);
                        var a=_flock.Decision(slot);
                        if(!a.Here||a.Wing||a.Hidden)continue;
                        Vector2 person=new((float)a.X,(float)a.Y+(float)sp.react.flee_radius_m+1);
                        _flock.enabled=false;
                        _flock.enabled=true;
                        Step(t,person);
                        if(_flock.Reaction(slot)!=BirdFright.Phase.Alert)continue;
                        bool airborne=false;
                        for(int j=1;j<=64;j++)
                        {
                            Step(t+j*.25,person);
                            var b=_flock.Decision(slot);
                            var mode=_flock.Reaction(slot);
                            if(mode==BirdFright.Phase.Away)break;
                            Assert.True(b.Here,"vanished during warning");
                            double d=BirdHabits.Hyp(b.X-a.X,b.Y-a.Y);
                            airborne|=b.Wing;
                            if(!a.Wing&&!b.Wing)worst=System.Math.Max(worst,d);
                            if(mode==BirdFright.Phase.Calm)
                            {
                                returns++;
                                if(airborne)flights++;
                                break;
                            }
                            a=b;
                        }
                    }
                }
            }
            finally
            {
                seed.intValue=original;
                env.ApplyModifiedPropertiesWithoutUndo();
            }
            Debug.Log($"BIRD CHECK 32 seeds returns={returns} flights={flights} largest ground step={worst}");
            Assert.Greater(returns,20);
            Assert.Positive(flights);
            Assert.LessOrEqual(worst,.3);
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
