using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.App;
using HiddenHarbours.Art;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Environment;
using HiddenHarbours.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using Is = NUnit.Framework.Is;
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

        Vector2[] _track;
        RegionAnchor _anchor;
        float _walk, _sprint, _trait;

        // The shipped scene with its own weather. The three speeds come from the data the game reads.
        IEnumerator Enter()
        {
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
            _track=AssetDatabase.LoadAssetAtPath<HiddenHarbours.World.PathDef>(
                "Assets/_Project/Data/Terrain/StPetersPlan/Path_GinnysTrack.asset").Points;
            _anchor=Object.FindObjectsByType<RegionAnchor>().Single(a=>a.RegionId==_library.Places[0].RegionId);
            Assert.True(WalkedPaths.IsLive(_anchor.RegionId),"St Peters paths never entered");
            Assert.True(_track.All(WalkedPaths.IsOnPath));
            // The title screen parks her legs. She has them back the frame after it lets go.
            for(int i=0;i<60&&OnFootPresences.Active.Count==0;i++) yield return null;
            _walker=OnFootPresences.Active.Single();
            var player=new SerializedObject(_walker.GetComponent<PlayerWalkController>());
            _walk=player.FindProperty("_moveSpeed").floatValue;
            _sprint=player.FindProperty("_sprintSpeed").floatValue;
            _trait=TraitMath.FactorOf(Resources.LoadAll<TraitDef>("Traits").Single(x=>x.Id==Speedwalker),TraitStat.WalkSpeed);
        }

        const string Speedwalker="trait.speedwalker";

        /// <summary>The player's own body: held input, physics steps, trait and frames on the running
        /// game clock. Rate zero is this machine's own uneven frame time.</summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator PlayersOwnWalkLeavesTheHeronFishingAndHerSprintSendsHimOff()
        {
            yield return Enter();
            double morning=Find(0,9);
            var body=_walker.GetComponent<Rigidbody2D>();
            var held=new HeldWalkIntents();
            _walker.GetComponent<PlayerWalkController>().ConfigureWalkInput(held);
            int savedRate=Time.captureFramerate, wrong=0;
            try
            {
                foreach(var (trait,run,rate) in new[]{
                    (false,false,30),(true,false,25),(true,false,30),(true,false,60),(false,false,0),(true,false,0),
                    (false,true,30),(true,true,30),(false,true,0)})
                {
                    Assert.True(GameServices.Traits.SetPlayerTraits(trait?new[]{Speedwalker}:new string[0],out string refusal),refusal);
                    Time.captureFramerate=rate;
                    Time.timeScale=1;
                    _clock.TimeScale=1;
                    _clock.IsPaused=true;
                    held.Set(WalkIntents.None);
                    _walker.position=body.position=_track[0];
                    body.linearVelocity=Vector2.zero;
                    _flock.enabled=false;
                    yield return null;
                    _clock.SeekTo(morning);
                    _flock.enabled=true;
                    yield return null;
                    _clock.IsPaused=false;
                    double start=_clock.TotalSeconds, before=start, longest=0;
                    float covered=0;
                    int frames=0;
                    bool fled=false;
                    Vector2 last=_walker.position;
                    for(int leg=1;leg<_track.Length;)
                    {
                        Vector2 at=_walker.position;
                        if(Vector2.Dot(_track[leg]-at,_track[leg]-_track[leg-1])<=0 || Vector2.Distance(at,_track[leg])<.1f)
                        {
                            leg++;
                            continue;
                        }
                        held.Set(new WalkIntents((_track[leg]-at).normalized,run,false,false));
                        yield return null;
                        fled|=_flock.Reaction(0)==BirdFright.Phase.Away;
                        covered+=Vector2.Distance(last,_walker.position);
                        last=_walker.position;
                        longest=System.Math.Max(longest,_clock.TotalSeconds-before);
                        before=_clock.TotalSeconds;
                        frames++;
                        Assert.Less(before-start,40,$"held up at {last}");
                    }
                    double seconds=before-start, speed=covered/seconds;
                    float meant=(run?_sprint:_walk)*(trait?_trait:1);
                    Debug.Log($"BIRD CHECK own walk trait={trait} sprint={run} rate={rate} frames={frames} longest={longest*1000:F0} ms speed={speed:F2} of {meant:F2} heron={(fled?"left":"stayed")}");
                    // A stalled machine drops physics steps, so only the held rates promise a pace.
                    if(rate>0)Assert.That(speed,Is.EqualTo(meant).Within(5).Percent);
                    Assert.Greater(held.Reads,0);
                    if(fled!=run)wrong++;
                }
            }
            finally
            {
                Time.captureFramerate=savedRate;
                _clock.IsPaused=true;
            }
            Assert.Zero(wrong);
        }

        // Every hour of the first month, then the hours of the year whose wind would carry a stranger's
        // approach past the track. Both ways, with the faster trait, at thirty uneven frames a second.
        void CheckTrackThroughTheYear()
        {
            var place=_library.Places[0];
            var k=place.Species.Profile.react;
            var plan=new BirdHabits(GameServices.Environment.WorldSeed,place.Species.Profile,
                _library.Places.Where(p=>p.Species==place.Species).Select(p=>p.Site).ToArray(),place.Site,0,_flock,
                secondsPerDay:GameServices.SecondsPerDay);
            var back=_track.Reverse().ToArray();
            int walks=0, windy=0, scared=0, sprints=0, stayed=0;
            for(double t=0;t<12*28*GameServices.SecondsPerDay;t+=GameServices.SecondsPerDay/24d)
            {
                double hour=t%GameServices.SecondsPerDay/GameServices.SecondsPerDay*24;
                if(hour<6||hour>20)continue;
                bool fishing=true;
                for(double s=0;s<=12&&fishing;s+=.5)
                {
                    var p=plan.Schedule(t+s);
                    fishing=p.Here&&!p.Wing&&p.X<104;
                }
                if(!fishing)continue;
                var bird=plan.Schedule(t);
                var near=_track.OrderBy(q=>BirdHabits.Hyp(q.x-bird.X,q.y-bird.Y)).First();
                _clock.SeekTo(t+5);
                var wind=GameServices.Environment.Sample().WindVector;
                bool carries=BirdHabits.Hyp(near.x-bird.X,near.y-bird.Y)<BirdFright.FleeRadius(k,k.slow_ms,
                    BirdFright.WindAlong(bird.X-near.x,bird.Y-near.y,wind.x,wind.y,_library.FullWindSpeed));
                if(carries)windy++;
                else if(t>=28*GameServices.SecondsPerDay)continue;
                foreach(var line in new[]{_track,back})
                {
                    walks++;
                    if(Pass(line,_walk*_trait,t,30,.1))scared++;
                    sprints++;
                    if(!Pass(line,_sprint,t,30,.1))stayed++;
                }
            }
            Debug.Log($"BIRD CHECK year walks={walks} scared={scared} hours with a carrying wind={windy} sprints={sprints} stayed={stayed}");
            Assert.Greater(walks,100);
            Assert.Positive(windy);
            Assert.Zero(scared,"walk along the track");
            Assert.Zero(stayed,"sprint along the track");
        }

        // One passage in 0.02 s body steps sampled by uneven frames. True when the Fen heron left.
        bool Pass(Vector2[] line, float speed, double from, int fps, double jitter)
        {
            _flock.enabled=false;
            _flock.enabled=true;
            var random=new System.Random(fps+(int)from);
            bool fled=false;
            for(double elapsed=0;;elapsed+=(1+jitter*(random.NextDouble()*2-1))/fps)
            {
                var pos=OnTrack(line,(float)(System.Math.Floor(elapsed/Time.fixedDeltaTime)*Time.fixedDeltaTime*speed));
                Step(from+elapsed,pos);
                fled|=_flock.Reaction(0)==BirdFright.Phase.Away;
                if(pos==line[^1])return fled;
            }
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator StPetersEncounters()
        {
            _out=System.Environment.GetEnvironmentVariable("HH_BIRD_MENDS");
            bool film=!string.IsNullOrEmpty(_out);
            yield return Enter();
            var path=_track;
            var anchor=_anchor;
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
            _walker.GetComponent<Rigidbody2D>().simulated=false;
            var traits=Resources.LoadAll<TraitDef>("Traits");
            float walk=_walk, fast=_walk*_trait, sprint=_sprint;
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
                    bool fled=Pass(path,speed,morning,fps,jitter);
                    if(fled)flushed++;
                    if(fled!=(speed>=sprint))errors++;
                }
                Debug.Log($"BIRD CHECK speed={speed} flushed {flushed}/10 morning={morning}");
            }
            // The eagle overhead sends him off by design, whoever walks below. She is no part of what a walk does.
            double passes=_library.Pass.Chance;
            _library.Pass.Chance=0;
            try { CheckTrackThroughTheYear(); }
            finally { _library.Pass.Chance=passes; }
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
                yield return HenComingDown();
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
            CheckHomecomings(far);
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

        // One brown hen settling on the raft by daylight, for the camera.
        IEnumerator HenComingDown()
        {
            var water=_library.Places[3];
            for(int slot=0;slot<water.Site.cap;slot++)
            {
                var hen=new BirdHabits(GameServices.Environment.WorldSeed,water.Species.Profile,new[]{water.Site},water.Site,slot,_flock,
                    secondsPerDay:GameServices.SecondsPerDay);
                for(double t=0;t<28*GameServices.SecondsPerDay;t+=.25)
                {
                    double hour=t%GameServices.SecondsPerDay/GameServices.SecondsPerDay*24;
                    if(hour<6.5||hour>20)continue;
                    var p=hen.Schedule(t);
                    if(p.State!="splash_hen")continue;
                    var at=new Vector2((float)p.X,(float)p.Y);
                    Debug.Log($"BIRD CHECK hen {slot} t={t} {at}");
                    for(int i=0;i<12;i++)yield return Frame($"hen-{i:00}",t-.75+i/8d,at,10);
                    yield break;
                }
            }
            Assert.Fail("no hen comes down by daylight");
        }

        /// <summary>Two minutes of eighth-second frames in the real scene: decisions, drawing and the
        /// scene's own weather, with the birds at rest and with somebody standing beside the heron.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator AWarmedFlockDoesNotAllocate()
        {
            yield return Enter();
            _walker.GetComponent<Rigidbody2D>().simulated=false;
            var cam=Camera.main;
            cam.GetComponent<CameraFollow>().enabled=false;
            cam.transform.position=new Vector3(103,50,-10);
            double t=Find(0,9);
            var far=new Vector2(200,190);
            // A long session, or the tests before this one, shows thousands of other sprites first.
            var texture=_stage.Track(new Texture2D(2,2));
            for(int i=0;i<=SpriteShadow.ExcludedSpriteCacheBound;i++)
                SpriteShadow.IsExcludedSprite(_stage.Track(Sprite.Create(texture,new Rect(0,0,1,1),Vector2.zero)));
            foreach(var species in _library.Species)
                Assert.True(species.Cells.All(SpriteShadow.HasExcludedArtVerdict),species.Id);
            Step(t,far);
            Assert.Greater(_flock.VisibleCount,0);
            var heron=_flock.Decision(0);
            // The recorder has to count here before its silence means anything. The byte counter of the
            // current thread always reads zero in this editor.
            Assert.That(()=>{System.GC.KeepAlive(new byte[1024]);},UnityEngine.TestTools.Constraints.Is.AllocatingGCMemory());
            TestDelegate frame=_flock.LateUpdate;
            foreach(var person in new[]{far,new Vector2((float)heron.X,(float)heron.Y+2)})
            {
                for(int i=0;i<16;i++)Step(t+=.125,person);
                for(int i=0;i<480;i++)
                {
                    _clock.SeekTo(t+=.125);
                    Assert.That(frame,Is.Not.AllocatingGCMemory(),$"frame {i} at {t}");
                }
                Debug.Log($"BIRD CHECK 480 warmed frames, 240 decisions, no GC.Alloc, heron {_flock.Reaction(0)}");
            }
        }
        void CheckWarnings(Vector2 far)
        {
            var env=new SerializedObject((EnvironmentService)GameServices.Environment);
            var seed=env.FindProperty("_worldSeed");
            int original=seed.intValue;
            int returns=0, flights=0;
            double worst=0, settling=0;
            int snapped=0, spins=0, followed=0, deserted=0, dives=0;
            try
            {
                for(int n=0;n<32;n++)
                {
                    seed.intValue=original+n;
                    env.ApplyModifiedPropertiesWithoutUndo();
                    // One start at eight, then four spread over the day. Slots from 7 on are eiders.
                    foreach(double t in new[]{600d+n*2,(6.5+n%4)*75,(9+n%4)*75,(12+n%4)*75,(15+n%4)*75})
                    foreach(int slot in new[]{0,1,2,3,4,5,6,8,12,17})
                    {
                        var plan=Plan(slot,out var place);
                        var sp=place.Species.Profile;
                        Step(t,far);
                        var a=_flock.Decision(slot);
                        if(!a.Here||a.Wing||a.Hidden)continue;
                        Vector2 person=new((float)a.X,(float)a.Y+(float)sp.react.flee_radius_m+1);
                        _flock.enabled=false;
                        _flock.enabled=true;
                        Step(t,person);
                        if(_flock.Reaction(slot)!=BirdFright.Phase.Alert)continue;
                        bool airborne=false, under=false, walked=false;
                        var warned=BirdFright.Phase.Alert;
                        for(int j=1;j<=160;j++)
                        {
                            Step(t+j*.25,person);
                            var b=_flock.Decision(slot);
                            var mode=_flock.Reaction(slot);
                            if(mode==BirdFright.Phase.Away)
                            {
                                // Without a crouch nothing scared him. He may only go if his own day goes too.
                                if(warned!=BirdFright.Phase.Crouch)
                                {
                                    bool leaves=false;
                                    for(double s=0;s<=20&&!leaves;s+=.5)leaves=!plan.Schedule(t+j*.25+s).Here;
                                    if(leaves)followed++;
                                    else deserted++;
                                    var goal=plan.Schedule(t+j*.25+3);
                                    Debug.Log($"BIRD CHECK seed+{n} slot {slot} leaves unscared at t={t+j*.25} from ({a.X:F1}, {a.Y:F1}), {warned}. His day in 3 s: {goal.State} {goal.Hidden} ({goal.X:F1}, {goal.Y:F1}), leaves too={leaves}");
                                }
                                break;
                            }
                            Assert.True(b.Here&&!b.Hidden,"vanished during warning");
                            under|=mode==BirdFright.Phase.Rejoin&&plan.Schedule(t+j*.25).Hidden;
                            double d=BirdHabits.Hyp(b.X-a.X,b.Y-a.Y);
                            airborne|=b.Wing;
                            // The last beat of a real walk may cover less than a millimetre.
                            bool stepping=warned==BirdFright.Phase.Rejoin&&a.State is "walk" or "walk_dry" or "stalk";
                            if(stepping&&d<.001&&!walked)spins++;
                            walked|=stepping&&d>=.001;
                            if(warned==BirdFright.Phase.Alert&&mode!=warned)
                            {
                                settling=System.Math.Max(settling,d);
                                if(d>1)snapped++;
                            }
                            warned=mode;
                            if(!a.Wing&&!b.Wing)worst=System.Math.Max(worst,d);
                            if(mode==BirdFright.Phase.Calm)
                            {
                                returns++;
                                if(airborne)flights++;
                                if(under)dives++;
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
            Debug.Log($"BIRD CHECK 32 seeds returns={returns} flights={flights} largest ground step={worst} at the moment he settles={settling:F2} over a metre={snapped} steps on the spot={spins} waited out a dive={dives} left with his day={followed} left for nothing={deserted}");
            Assert.Zero(deserted,"flew off although nothing scared him and his day stays");
            Assert.Greater(returns,20);
            Assert.Positive(flights);
            Assert.Positive(dives);
            Assert.LessOrEqual(worst,.3);
            Assert.Zero(snapped);
            Assert.Zero(spins);
        }

        BirdHabits Plan(int slot, out BirdPlaceDef place)
        {
            foreach(var p in _library.Places)
            {
                place=p;
                if(slot<p.Site.cap)
                    return new BirdHabits(GameServices.Environment.WorldSeed,p.Species.Profile,
                        _library.Places.Where(o=>o.Species==p.Species).Select(o=>o.Site).ToArray(),p.Site,slot,_flock,
                        secondsPerDay:GameServices.SecondsPerDay);
                slot-=p.Site.cap;
            }
            throw new System.ArgumentOutOfRangeException(nameof(slot));
        }

        double Body(int slot, BirdPose p)
        {
            foreach(var place in _library.Places)
            {
                if(slot<place.Site.cap)return p.Z+place.Species.Profile.Clip(p.State).baked_z[p.Frame];
                slot-=place.Site.cap;
            }
            throw new System.ArgumentOutOfRangeException(nameof(slot));
        }

        // Scare a bird, leave him alone, and follow the drawn body at sixty frames a second
        // through take-off, the way home, touch-down and the first second of his day.
        void CheckHomecomings(Vector2 far)
        {
            var env=new SerializedObject((EnvironmentService)GameServices.Environment);
            var seed=env.FindProperty("_worldSeed");
            int original=seed.intValue, launches=0, returns=0, aloft=0, snaps=0;
            double rise=0, touch=0, slide=0;
            string where="";
            try
            {
                for(int n=0;n<12;n++)
                {
                    seed.intValue=original+n;
                    env.ApplyModifiedPropertiesWithoutUndo();
                    foreach(int slot in new[]{0,1,2,3,4,7,8,9})
                    {
                        double t=600+n*3;
                        Step(t,far);
                        var a=_flock.Decision(slot);
                        if(!a.Here||a.Wing||a.Hidden)continue;
                        var person=new Vector2((float)a.X,(float)a.Y+2);
                        _flock.enabled=false;
                        _flock.enabled=true;
                        Step(t,person);
                        bool home=false, was=true;
                        double calm=0;
                        for(int i=0;i<2500;i++)
                        {
                            var mode=_flock.Reaction(slot);
                            bool close=mode!=BirdFright.Phase.Away||_flock.Decision(slot).Here;
                            t+=close?1/60d:.25;
                            Step(t,mode==BirdFright.Phase.Away?far:i<240?person:far);
                            var next=_flock.Reaction(slot);
                            var b=_flock.Drawn(slot,t);
                            if(mode==BirdFright.Phase.Away&&next==BirdFright.Phase.Back){home=true;returns++;was=false;}
                            if(was&&a.Here&&b.Here&&close)
                            {
                                double step=System.Math.Abs(Body(slot,b)-Body(slot,a)), side=BirdHabits.Hyp(b.X-a.X,b.Y-a.Y);
                                if(home)
                                {
                                    if(step>touch)
                                    {
                                        touch=step;
                                        where=$"{slot} {a.State}->{b.State}";
                                    }
                                    slide=System.Math.Max(slide,side);
                                    if(side>.3)snaps++;
                                }
                                else rise=System.Math.Max(rise,step);
                            }
                            was=true;
                            if(!home&&mode==BirdFright.Phase.Crouch&&next==BirdFright.Phase.Away)launches++;
                            if(home&&mode==BirdFright.Phase.Back&&next==BirdFright.Phase.Calm){calm=t;if(b.Wing)aloft++;}
                            a=b;
                            if(calm>0&&t>calm+1)break;
                        }
                    }
                }
            }
            finally
            {
                seed.intValue=original;
                env.ApplyModifiedPropertiesWithoutUndo();
            }
            Debug.Log($"BIRD CHECK homecomings={returns} of {launches} met aloft={aloft} body step at take-off={rise:F3} coming home={touch:F3} ({where}) sideways={slide:F3} snaps={snaps}");
            Assert.Greater(returns,20);
            // The clips themselves move the body up to 0.18 m between two pictures.
            Assert.LessOrEqual(rise,.25);
            Assert.LessOrEqual(touch,.25);
            Assert.Zero(snaps);
        }

        // Is she nearer than the distance at which he would flee from somebody standing still?
        bool TooNear(BirdPlaceDef place, BirdPose at, Vector2 person)
        {
            var wind=GameServices.Environment.Sample().WindVector;
            double radius=BirdFright.FleeRadius(place.Species.Profile.react,0,
                BirdFright.WindAlong(at.X-person.x,at.Y-person.y,wind.x,wind.y,_library.FullWindSpeed));
            // The wind may shift a little in the quarter second since he last looked.
            return BirdHabits.Hyp(at.X-person.x,at.Y-person.y)<radius*.95;
        }

        static List<Vector2> PlacesToStand(BirdSite site)
        {
            var spots=new List<Vector2>();
            if(site.pans!=null)foreach(var pan in site.pans)spots.Add(new((float)pan.values[0],(float)pan.values[1]));
            if(site.bank!=null)foreach(var p in site.bank)spots.Add(new((float)p.x,(float)p.y));
            if(site.bed is {Length:>0})
                foreach(int x in new[]{-1,0,1})foreach(int y in new[]{-1,1})
                    spots.Add(new((float)(site.bed[0]+x*site.bed[2]*.7),(float)(site.bed[1]+y*site.bed[3]*.6)));
            return spots.Distinct().ToList();
        }

        /// <summary>By his timetable, after a warning or after a fright: a bird never comes down where
        /// somebody stands. If the spot is taken he flies on past, without a jump.</summary>
        [UnityTest, Timeout(1800000)]
        public IEnumerator NoBirdComesDownWhereSomebodyStands()
        {
            _out=System.Environment.GetEnvironmentVariable("HH_BIRD_MENDS");
            bool film=!string.IsNullOrEmpty(_out);
            yield return Enter();
            _walker.GetComponent<Rigidbody2D>().simulated=false;
            if(film)yield return TakenLanding();
            var far=new Vector2(200,190);

            // She scares him, stays up to four minutes, walks to another of his places and stands there.
            var random=new System.Random(7);
            int back=0, taken=0, again=0;
            double nearest=double.PositiveInfinity;
            foreach(int slot in new[]{1,2,3,4})
            {
                Plan(slot,out var place);
                var spots=PlacesToStand(place.Site);
                for(double t0=600;t0<28*GameServices.SecondsPerDay;t0+=61)
                {
                    double hour=t0%GameServices.SecondsPerDay/GameServices.SecondsPerDay*24;
                    if(hour<6||hour>20)continue;
                    Restart();
                    Step(t0,far);
                    var a=_flock.Decision(slot);
                    if(!a.Here||a.Wing||a.Hidden)continue;
                    var goal=spots[random.Next(spots.Count)];
                    double linger=random.NextDouble()*240;
                    var from=new Vector2((float)a.X,(float)a.Y+2);
                    if(Vector2.Distance(goal,new((float)a.X,(float)a.Y))<(slot<2?14:9.8f))continue;
                    Restart();
                    double t=t0, landed=double.PositiveInfinity;
                    for(;t<t0+4+linger;t+=.25)Step(t,from);
                    var was=_flock.Reaction(slot);
                    a=_flock.Decision(slot);
                    float walk=_walk/Vector2.Distance(from,goal);
                    for(double s=0;s<240&&t+s<landed+3;s+=.25)
                    {
                        var person=Vector2.Lerp(from,goal,(float)s*walk);
                        Step(t+s,person);
                        var b=_flock.Decision(slot);
                        var mode=_flock.Reaction(slot);
                        if(landed>t+s&&a.Surface=="air"&&b.Here&&b.Surface!="air")
                        {
                            landed=t+s;
                            back++;
                            nearest=System.Math.Min(nearest,BirdHabits.Hyp(b.X-person.x,b.Y-person.y));
                            if(TooNear(place,b,person)&&taken++<5)
                                Debug.Log($"BIRD CHECK slot {slot} scared at t={t0}, she waits {linger:F2} s and stands at {goal}: lands on ({b.X:F2}, {b.Y:F2}) at t={t+s}");
                        }
                        if(mode==BirdFright.Phase.Crouch&&was!=mode&&t+s>=landed)again++;
                        was=mode;
                        a=b;
                    }
                }
            }
            Debug.Log($"BIRD CHECK person at the next place: landings={back} where she stands={taken} scared again at once={again} nearest={nearest:F2} m");

            // She stands at each of his places in turn for the first week.
            int landings=0, stood=0, past=0;
            double side=0, hop=0;
            foreach(int group in new[]{1,2})
            {
                Plan(group,out var place);
                int last=group==1?1:6;
                foreach(var spot in PlacesToStand(place.Site))
                {
                    Restart();
                    var before=new BirdPose[last+1];
                    var drawn=new BirdPose[last+1];
                    var modes=new BirdFright.Phase[last+1];
                    for(double t=0;t<7*GameServices.SecondsPerDay;t+=.25)
                    {
                        if(t>0)for(int i=group;i<=last;i++)drawn[i]=_flock.Drawn(i,t);
                        Step(t,spot);
                        for(int i=group;i<=last;i++)
                        {
                            var a=before[i];
                            var b=_flock.Decision(i);
                            var mode=_flock.Reaction(i);
                            if(a.Here&&b.Here&&a.Surface=="air"&&b.Surface!="air")
                            {
                                landings++;
                                if(TooNear(place,b,spot)&&stood++<5)Debug.Log($"BIRD CHECK {modes[i]} slot {i} lands on ({b.X:F2}, {b.Y:F2}) at t={t} beside {spot}");
                            }
                            if(b.Surface=="air"&&mode==BirdFright.Phase.Away&&modes[i]!=mode&&drawn[i].Here)
                            {
                                past++;
                                side=System.Math.Max(side,BirdHabits.Hyp(b.X-drawn[i].X,b.Y-drawn[i].Y));
                                hop=System.Math.Max(hop,System.Math.Abs(Body(i,b)-Body(i,drawn[i])));
                            }
                            modes[i]=mode;
                            before[i]=b;
                        }
                    }
                }
            }
            Debug.Log($"BIRD CHECK a week at each place: landings={landings} where she stands={stood} flew on past={past} step={side:F3} m body step={hop:F3} m");
            Assert.Greater(back,20);
            Assert.Zero(taken,"came home to where she stands");
            Assert.Zero(again,"scared again within three seconds of landing");
            Assert.Greater(landings,20);
            Assert.Zero(stood,"came down where she stands");
            Assert.Positive(past);
            Assert.LessOrEqual(side,.05);
            Assert.LessOrEqual(hop,.25);
        }

        void Restart()
        {
            _flock.enabled=false;
            _flock.enabled=true;
        }

        // For the camera. The marsh heron flushed from his western pan while she waits at his dry bank,
        // and an eider that was warned just before its own dive.
        IEnumerator TakenLanding()
        {
            Directory.CreateDirectory(_out);
            Vector2 goal=new(0,70), away=new(200,190);
            yield return _stage.FrameOn(goal);
            var cam=_stage.Camera;
            cam.GetComponent<CameraFollow>().enabled=false;
            if(cam.GetComponent("PixelPerfectCamera") is Behaviour lens) lens.enabled=false;
            double t=44337;
            Restart();
            Step(t,away);
            var a=_flock.Decision(1);
            var from=new Vector2((float)a.X,(float)a.Y+2);
            Restart();
            for(;t<44461;t+=.25)Step(t,from);
            for(;t<44573;t+=.25)Step(t,Vector2.MoveTowards(from,goal,(float)(t-44461)*_walk));
            for(int i=0;i<=32;i++)
            {
                _walker.position=goal;
                yield return Frame($"taken-{i:00}",t+i*.25,goal+Vector2.up*2,11.25f);
                Debug.Log($"BIRD FILM taken {i} {_flock.Reaction(1)} {_flock.Decision(1).State} {_flock.Decision(1).X:F2} {_flock.Decision(1).Y:F2}");
            }
            for(double start=9*75;start<17*75;start+=5)
            foreach(int slot in new[]{8,12,17})
            {
                var plan=Plan(slot,out _);
                Restart();
                Step(start,away);
                a=_flock.Decision(slot);
                if(!a.Here||a.Wing||a.Hidden)continue;
                var person=new Vector2((float)a.X,(float)a.Y-9);
                Restart();
                Step(start,person);
                double end=start;
                while(_flock.Reaction(slot)==BirdFright.Phase.Alert&&end<start+30)Step(end+=.25,person);
                if(!plan.Schedule(end).Hidden||!plan.Schedule(end+3).Hidden)continue;
                Debug.Log($"BIRD FILM dive slot {slot} t={start} settles {end} at ({a.X:F2}, {a.Y:F2}) {_flock.Reaction(slot)}");
                Restart();
                for(t=start;t<end-1;t+=.25)Step(t,person);
                for(int i=0;i<=56;i++)
                {
                    _walker.position=person;
                    yield return Frame($"eider-{i:00}",t+i*.5,new Vector2((float)a.X,(float)a.Y+2.5f),11.25f);
                    Debug.Log($"BIRD FILM dive {i} {_flock.Reaction(slot)} {_flock.Decision(slot).State} {_flock.Decision(slot).X:F2} {_flock.Decision(slot).Y:F2}");
                }
                yield break;
            }
            Assert.Fail("no warned eider whose day dives");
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
