#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Tests.Support;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    public partial class WharfBuildingPass2PlatePlayTests
    {
        // Pin foliage independently of the weather, water and daylight for like-for-like captures.
        static void PlantDate(Season season, int day, float cover, PlantField field)
        {
            FoliageSnowBridge.OverrideCoverage(cover);
            TreeSeasonBridge.OverrideDay(TreeSeasonClock.DayOfYear(season, day, .5, TreeSeasonBridge.DaysPerSeason));
            field.RefreshAppearance();
            Assert.AreEqual((int)season, field.CurrentSeason);
            Assert.Zero(field.MissingCells);
        }

        void PlantFrame(Vector2 center, int width, int height, int ppu)
        {
            if (_rt == null || width != _w || height != _h)
            {
                _cam.targetTexture = null;
                if (_rt != null) { _rt.Release(); Object.DestroyImmediate(_rt); }
                _w = width; _h = height;
                _rt = new RenderTexture(width,height,24,RenderTextureFormat.ARGBHalf);
                _rt.Create(); _cam.targetTexture = _rt;
            }
            _cam.orthographic = true;
            _cam.aspect = (float)width / height;
            _cam.orthographicSize = height / (2f * ppu);
            _cam.transform.position = new Vector3(center.x,center.y,_cam.transform.position.z);
        }

        static void PlantPng(string file, byte[] pixels, int width, int height)
        {
            var tex = new Texture2D(width,height,TextureFormat.RGBA32,false);
            tex.LoadRawTextureData(pixels); tex.Apply();
            File.WriteAllBytes(file,tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator PlantYearVillage()
        {
            RequireAGraphicsDevice();
            string folder = System.Environment.GetEnvironmentVariable("HH_PLANT_CAPTURE");
            if (string.IsNullOrEmpty(folder)) Assert.Ignore("Set HH_PLANT_CAPTURE to the output directory.");
            yield return LoadRegion(StPeters); EnsureTheFollow(); HoldTheMood();
            var field = Object.FindAnyObjectByType<PlantField>();
            var pixel = _cam.GetComponents<Behaviour>().FirstOrDefault(b => b.GetType().Name == "PixelPerfectCamera");
            bool pixelOn = pixel != null && pixel.enabled;
            var clock = GameServices.Clock;
            var config = GameServices.Config;
            string output = Path.Combine(folder,"pictures");
            Directory.CreateDirectory(output);
            try
            {
                _follow.enabled = false;
                if (pixel != null) pixel.enabled = false;
                clock.SeekTo((PlateCalendar.ElapsedDay(config,Season.HighSummer,14)+.5)*config.SecondsPerDay);
                clock.TimeScale = 0;
                Time.timeScale = 1;
                PlantFrame(new Vector2(-19,6),768,432,32);
                for(int i=0;i<45;i++) yield return null;
                yield return ShadersReady();
                Time.timeScale = 0;
                var sprites = Object.FindObjectsByType<SpriteRenderer>()
                    .Where(r=>r.sprite != null && r.enabled).ToArray();
                var subjects = sprites.Where(r=>r.sprite.name.StartsWith("Yard_") ||
                    r.sprite.name.StartsWith("TavernStreet_") || r.sprite.name.StartsWith("AppleTree") || r.sprite.name.StartsWith("IslandYard_garden")).ToArray();
                File.WriteAllLines(Path.Combine(folder,"placements.txt"),
                    subjects.Select(r=>r.name+" "+r.sprite.name+" "+r.bounds.center));
                Vector2 At(string key, Vector2 fallback)
                {
                    var sr = subjects.Where(r=>r.sprite.name.StartsWith(key)).OrderBy(r=>Vector2.Distance(r.bounds.center, fallback)).FirstOrDefault();
                    return sr == null ? fallback : (Vector2)sr.bounds.center;
                }
                var views = new Dictionary<string,Vector2> {
                    ["Tavern"] = new Vector2(-12,7), ["Basil"] = new Vector2(-23,5),
                    ["VegetableRows"] = new Vector2(-16.4f,19),
                    ["Ginny"] = new Vector2(83.6f,22),
                    ["Dunes"] = new Vector2(-54,7), ["ReedBank"] = new Vector2(108,49)
                };
                var close = new Dictionary<string,Vector2> {
                    ["Hedge"] = At("TavernStreet_hedge100Run",new Vector2(-26,4)),
                    ["Clump"] = At("TavernStreet_flowerClumpLupin",new Vector2(-21,5)),
                    ["WallBed"] = At("TavernStreet_flowerBedWall",new Vector2(-12,6)),
                    ["Barrel"] = At("Yard_barrelPlanter",new Vector2(-9,6)),
                    ["Dory"] = At("Yard_doryPlanter",new Vector2(-24,37)),
                    ["Border"] = At("Yard_borderBed",new Vector2(-20,16)),
                    ["Rows"] = At("Yard_vegRows",new Vector2(-12,21.5f)),
                    ["Kitchen"] = new Vector2(83.6f,18.64f),
                    ["Apple"] = At("AppleTree",new Vector2(-27,-1))
                };
                var ground = field.GroundSource as IPlantFieldGround;
                foreach(var kind in new[]{"MarramGrass","Cattail","MeadowGrass","BeakedHazelnut","WildRose","Lupin","SoftRush"})
                {
                    int code = field.Species.First(s=>s.SpeciesKey==kind).Code;
                    var site = field.Definition.Authored.First(s=>s.Species==code && s.Stage==0);
                    Vector2 foot = site.At;
                    foot.y += ground.Sample(foot.x,foot.y).Elevation*field.HeightProjection + .55f;
                    close.Add(kind,foot);
                }
                bool cottageOnly = System.Environment.GetEnvironmentVariable("HH_PLANT_COTTAGE") == "1";
                bool gardens = System.Environment.GetEnvironmentVariable("HH_PLANT_GARDENS") == "1";
                if (gardens)
                {
                    foreach (string resource in new[] { "GardenYear", "GardenPalette" })
                    {
                        var texture = Resources.Load<Texture2D>(resource);
                        Debug.Log($"Garden texture {resource} {texture.width}x{texture.height} {texture.graphicsFormat} " +
                                  $"mips={texture.mipmapCount} readable={texture.isReadable}");
                    }
                    views = views.Where(p => p.Key == "Basil" || p.Key == "Ginny")
                        .ToDictionary(p => p.Key, p => p.Value);
                    close = close.Where(p => p.Key == "Hedge" || p.Key == "Dory" || p.Key == "Kitchen" ||
                        p.Key == "Rows" || p.Key == "Border" || p.Key == "WallBed")
                        .ToDictionary(p => p.Key, p => p.Value);
                }
                if (cottageOnly)
                {
                    var cottage = views["Ginny"];
                    views.Clear(); views.Add("Ginny",cottage);
                    close.Clear();
                }
                var dates = new[] {
                    ("summer",Season.HighSummer,14,0f), ("turn",Season.TheTurn,15,0f),
                    ("thaw",Season.HardWinter,14,0f), ("snow",Season.HardWinter,14,.72f),
                    ("spring",Season.EarlySpring,21,0f)
                };
                if (System.Environment.GetEnvironmentVariable("HH_PLANT_PROPS") == "1")
                {
                    yield return PlantLibrary(field,dates,output,true);
                    yield break;
                }
                const int w=192,h=128;
                var pages = close.ToDictionary(p=>p.Key,p=>new byte[w*5*h*2*4]);
                var summerLock = new Dictionary<string,byte[]>();
                var originals = subjects.Select(s=>s.sprite).ToArray();
                var materials = subjects.Select(s=>s.sharedMaterial).ToArray();
                int switched = 0;
                // Warm both comparison views before locking the first summer
                // reference. The distant cottage can request new shader variants.
                if (gardens)
                {
                    foreach (var view in views)
                    {
                        PlantFrame(view.Value,768,432,32);
                        for (int i=0;i<4;i++) yield return null;
                        yield return ShadersReady();
                    }
                }
                for (int d=0;d<dates.Length;d++)
                {
                    var (label,season,day,snow)=dates[d];
                    PlantDate(season,day,snow,field);
                    for(int i=0;i<4;i++) yield return null;
                    for(int pass=0;pass<2;pass++)
                    {
                        PlantYear.Baseline = pass==0;
                        PlantYear.Apply();
                        for(int i=0;i<4;i++) yield return null;
                        foreach(var view in views)
                        {
                            if (gardens && d != 0 && (pass == 0 || label != "snow")) continue;
                            PlantFrame(view.Value,768,432,32);
                            for(int i=0;i<3;i++) yield return null;
                            byte[] pixels = Capture();
                            if (d == 0)
                            {
                                if (pass == 0) summerLock[view.Key] = pixels;
                                else Assert.IsTrue(summerLock[view.Key].SequenceEqual(pixels),view.Key+" changed in summer");
                            }
                            if (gardens && d == 0) continue;
                            string name = Path.Combine(output,view.Key+"-"+label);
                            PlantPng(name+(pass==0?"-before":"")+".png",pixels,_w,_h);
                        }
                    }
                    int count = subjects.Where((s,i)=>s.sprite!=originals[i]).Count();
                    File.AppendAllText(Path.Combine(folder,"placements.txt"),label+" changed "+count+"\n");
                    if(d==0) Assert.Zero(count);
                    if(d==2) switched=count;
                    foreach(var p in close)
                    for(int zoom=0;zoom<2;zoom++)
                    {
                        PlantFrame(p.Value,w,h,(p.Key=="Apple"?16:32)*(zoom+1));
                        for(int i=0;i<3;i++) yield return null;
                        var bytes = Capture();
                        for (int y=0;y<h;y++)
                            Buffer.BlockCopy(bytes,y*w*4,pages[p.Key],((y+(1-zoom)*h)*w*5+d*w)*4,w*4);
                    }
                }
                foreach(var page in pages) PlantPng(Path.Combine(output,"sheet-"+page.Key+".png"),page.Value,w*5,h*2);
                Assert.IsFalse(UnityEditor.ShaderUtil.ShaderHasError(Resources.Load<Shader>("GardenYearSprite")),
                    "The garden shader failed to compile on the capture device.");
                if (gardens)
                {
                    Assert.Positive(switched);
                    PlantDate(Season.HighSummer,14,0,field);
                    for(int i=0;i<3;i++) yield return null;
                    Assert.IsTrue(subjects.Select(s=>s.sprite).SequenceEqual(originals));
                    Assert.IsTrue(subjects.Select(s=>s.sharedMaterial).SequenceEqual(materials));
                }
                if (cottageOnly || gardens)
                {
                    yield return PlantLibrary(field,dates,output,true);
                    yield break;
                }
                PlantDate(Season.HardWinter,14,.85f,field);
                PlantFrame(new Vector2(-19,5),960,540,32);
                yield return MeasurePlantYear(folder);
                PlantDate(Season.HighSummer,14,0,field);
                for(int i=0;i<3;i++) yield return null;
                Assert.IsTrue(subjects.Select(s=>s.sprite).SequenceEqual(originals));
                Assert.Positive(switched,"No village props switched");
                yield return PlantLibrary(field,dates,output);
            }
            finally
            {
                PlantYear.Baseline = false; TreeSeasonBridge.ClearOverride(); FoliageSnowBridge.ClearOverride();
                _follow.enabled = true;
                if(pixel != null) pixel.enabled = pixelOn;
            }
        }

        // Isolate the same meshes on a temporary camera layer. Includes the species for which
        // the region has no authored mature placement. The source field and save are never edited.
        IEnumerator PlantLibrary(PlantField field, (string,Season,int,float)[] dates, string output, bool propsOnly = false)
        {
            const int size=192, layer=31, cols=5, rows=2;
            var rig = new GameObject("Year proof");
            var def = Object.Instantiate(field.Definition);
            int mask = _cam.cullingMask;
            var flags = _cam.clearFlags;
            var background = _cam.backgroundColor;
            try
            {
                _cam.cullingMask = 1 << layer;
                _cam.clearFlags = CameraClearFlags.SolidColor;
                _cam.backgroundColor = new Color(.32f,.36f,.34f);
                var species = def.Species.OrderBy(s=>s.Code).ToArray();
                def.HeightProjection = 0;
                def.Width = def.Height = 1;
                def.SunShadowStrength = 0;
                def.UnderWater = false;
                def.Authored = species.Select((s,i) => new PlantFieldSite {
                    Id=s.Id, At=new Vector2((i%cols)*6,(i/cols)*6), Species=s.Code
                }).ToArray();
                var proof = rig.AddComponent<PlantField>();
                proof.GroundSource = rig.AddComponent<PlantYearPlateGround>();
                proof.Definition = def;
                yield return null;
                Assert.AreEqual(species.Length,proof.PlantCount);
                var names=species.Select(s=>s.SpeciesKey).ToList();
                // The other kits live on neighbouring islands. Pose their actual imported
                // sprites beside the field, including low evergreen and hanging baskets.
                foreach(string source in new[] {
                    "Yard/YardAndLane/YardLane_hedgeEW", "Yard/Yard_potatoDrills",
                    "TavernStreet/TavernStreet_flowerClumpRose", "TavernStreet/TavernStreet_flowerClumpDaisy",
                    "Wharf/Decor/drumPlanter", "Wharf/Decor/planterBox",
                    "NineMileCreek/KeyScenes/TownBridge/nmc_boardwalkLamp_a",
                    "NineMileCreek/Town/gardenBed_112011", "NineMileCreek/Town/raisedBeds_5d45ff",
                    "NineMileCreek/Town/planterBench_0d9234", "NineMileCreek/Town/flowerRack_839b01",
                    "NineMileCreek/Town/gardenBed_00ce2e", "NineMileCreek/Town/raisedBeds_415102"
                })
                {
                    var sprite=UnityEditor.AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/Sprites/"+source+".png")
                        .OfType<Sprite>().OrderBy(s=>s.name,StringComparer.Ordinal).First();
                    var go=new GameObject(source) { layer=layer };
                    go.transform.SetParent(rig.transform,false);
                    var sr=go.AddComponent<SpriteRenderer>(); sr.sprite=sprite;
                    int stride = names.Count>=species.Length+cols*rows ? 12 : 6;
                    go.transform.position=new Vector3(names.Count%cols*stride,names.Count/cols*6+1)-sprite.bounds.center;
                    PlantYear.RegisterForPlate(sr);
                    names.Add(Path.GetFileName(source));
                }
                int first = propsOnly ? species.Length : 0;
                // The last group includes double-depth beds over six metres across.
                int wideStart = species.Length + cols*rows;
                int Width(int i) => i>=wideStart ? size*2 : size;
                var pages = names.Select((s,i)=>new byte[Width(i)*size*4*10]).ToArray();
                for(int d=0;d<dates.Length;d++)
                {
                    var (_,season,day,snow) = dates[d];
                    PlantDate(season,day,snow,proof);
                    foreach (var child in rig.GetComponentsInChildren<MeshRenderer>()) child.gameObject.layer=layer;
                    for(int zoom=0;zoom<2;zoom++)
                    {
                        int ppu=32+16*zoom;
                        int side=6*ppu;
                        for (int start=first;start<names.Count;start+=cols*rows)
                        {
                            int cellWidth = Width(start);
                            int pitch = side*cellWidth/size;
                            PlantFrame(new Vector2(12*cellWidth/size,start/cols*6+4),pitch*cols,side*rows,ppu);
                            for(int i=0;i<3;i++) yield return null;
                            byte[] frame=Capture();
                            for(int k=0;k<cols*rows && start+k<names.Count;k++)
                            {
                                int ox=k%cols*pitch+(pitch-cellWidth)/2, oy=k/cols*side+(side-size)/2;
                                for(int y=0;y<size;y++)
                                    Buffer.BlockCopy(frame,((oy+y)*_w+ox)*4,pages[start+k],
                                        ((y+(1-zoom)*size)*cellWidth*5+d*cellWidth)*4,cellWidth*4);
                            }
                        }
                    }
                }
                string library=Path.Combine(output,"species");
                Directory.CreateDirectory(library);
                for(int i=first;i<names.Count;i++)
                    PlantPng(Path.Combine(library,names[i]+".png"),pages[i],Width(i)*5,size*2);
            }
            finally
            {
                _cam.cullingMask=mask; _cam.clearFlags=flags; _cam.backgroundColor=background;
                Object.Destroy(rig); Object.Destroy(def);
            }
        }

        IEnumerator MeasurePlantYear(string folder)
        {
            string path=Path.Combine(folder,"timing.csv");
            File.WriteAllText(path,"block,baseline,mainNs,renderNs,draws\n");
            using var main = ProfilerRecorder.StartNew(ProfilerCategory.Internal,"Main Thread");
            using var render = ProfilerRecorder.StartNew(ProfilerCategory.Internal,"Render Thread");
            using var draws = ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count");
            var rows = new List<string>();
            for(int b=0;b<16;b++)
            {
                PlantYear.Baseline = b%2==0;
                PlantYear.Apply();
                for(int i=0;i<10;i++) yield return null;
                for(int i=0;i<60;i++)
                {
                    yield return null;
                    long calls = draws.Valid && draws.LastValue > 0 ? draws.LastValue : UnityEditor.UnityStats.drawCalls;
                    rows.Add($"{b},{b%2==0},{main.LastValue},{render.LastValue},{calls}");
                }
            }
            File.AppendAllLines(path,rows);
        }
    }
}
#endif
