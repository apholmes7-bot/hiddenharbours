using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.Art;
using HiddenHarbours.Art.Editor;
using NUnit.Framework;
using Map = System.Collections.Generic.Dictionary<string, object>;
using Rows = System.Collections.Generic.List<object>;
using static System.Math;

namespace HiddenHarbours.Tests.EditMode
{
    public class BirdHabitTests : IBirdWorld
    {
        const string Root = "Assets/Tests/EditMode/Fixtures/BirdHabits/";
        static Map Read(string file) => (Map)MiniJson.Parse(File.ReadAllText(Root+file+".json"));
        static Rows List(Map m, string key) => m.TryGetValue(key,out var v) ? (Rows)v : new Rows();
        static Map Child(Map m, string key) => m.TryGetValue(key,out var v) ? (Map)v : new Map();
        static double[] Numbers(object row) => ((Rows)row).Cast<double>().ToArray();
        static BirdPoint Point(object row)
        {
            var r = (Rows)row;
            return new((double)r[0],(double)r[1]);
        }

        // Merge only matching fields from the kit, with index.js's nesting and defaults.
        static T Merge<T>(params Map[] sources) where T : new()
        {
            object target = new T();
            foreach (var source in sources)
            foreach (var field in typeof(T).GetFields())
            {
                if (!source.TryGetValue(field.Name,out object v) || v == null) continue;
                if (field.FieldType == typeof(double[]) && v is Rows) v = Numbers(v);
                else if (field.FieldType == typeof(BirdPoint)) v = Point(v);
                else if (field.FieldType == typeof(BirdPoint[])) v = ((Rows)v).Select(Point).ToArray();
                else if (field.FieldType == typeof(int)) v = (int)(double)v;
                if (field.FieldType.IsInstanceOfType(v)) field.SetValue(target,v);
            }
            return (T)target;
        }

        static BirdProfile Load(string key)
        {
            var d = Read("data/"+key);
            var hen = Child(d,"hen");
            var sp = Merge<BirdProfile>(d,Child(d,"presence"),Child(d,"flight"),Child(d,"wade"),
                Child(d,"forage"),Child(d,"raft"),hen);
            sp.react = Merge<BirdReaction>(Child(Child(d,"sidecar"),"FLOCK"),Child(d,"react"));
            sp.idle = List(d,"idle").Cast<Rows>().Select(i => new BirdIdle { state=(string)i[0], weight=(double)i[1] }).ToArray();
            var states = Child(Read("gameplay/"+key+"IsoRig.gameplay"),"STATES");
            sp.clips = states.Select(pair => {
                var c = Merge<BirdClip>((Map)pair.Value);
                c.state = pair.Key;
                if (Child(hen,"states").TryGetValue(c.state,out var dress)) c.hen = (string)dress;
                return c;
            }).ToArray();
            return sp;
        }

        static BirdSite Site(Map p, string key)
        {
            var entry = Child(Child(p,"birds"),key);
            var shore = Child(p,"shore");
            var site = Merge<BirdSite>(p,entry,Child(entry,"tide"),shore);
            site.pans = List(entry,"pans").Select(row => new BirdOval { values = Numbers(row) }).ToArray();
            if (entry.ContainsKey("edge"))
            {
                var edge = Child(entry,"edge");
                site.edge = Numbers(edge["u"]);
                site.edgeBelow = (double)edge["below"];
                site.outward = Point(shore["out"]);
                site.rising = List(shore,"knots").Select(Point).OrderBy(k => k.y).ThenBy(k => k.x).ToArray();
            }
            return site;
        }

        public int Day(double t) => (int)Floor(t/1800);
        public int Season(double t) => ((Day(t)%112+112)%112)/28;
        public double Tide(double t)
        {
            double h = t/75, carrier = Sin(PI*2*(h+1)/12.4206), env = .5+.5*Cos(PI*2*h/336);
            return 2.2*(.45+(1-.45)*env)*carrier;
        }

        double Cell(int n, int tag, double t)
        {
            double u = BirdHabits.Unit(1,GullHash.Id("weather"),0,n,0,tag);
            if (tag == 2) return u > .92 ? 1 : u > .86 ? .5 : 0;
            double winter = Season(t) == 3 ? .1 : Season(t) == 2 ? .06 : 0;
            return u > .93-winter ? .85 : u > .80-winter ? .5 : .12+u*.2;
        }
        double Weather(double t, int tag)
        {
            int n = (int)Floor(t/450);
            return GullSchedule.Lerp(Cell(n,tag,t),Cell(n+1,tag,t+450),GullSchedule.Smooth(((t-n*450)/450-.83)/.17));
        }
        public double Storm(double t) => Weather(t,1);
        public double Fog(double t) => Weather(t,2);
        static long Bits(object hex) => Convert.ToInt64((string)hex,16);
        static double Number(object hex) => BitConverter.Int64BitsToDouble(Bits(hex));

        [TestCase("crow"),TestCase("heron"),TestCase("eider")]
        public void Schedule(string key)
        {
            var sp = Load(key);
            var regions = List(Read("data/places"),"regions").Cast<Map>().Select(r => List(r,"places")
                .Cast<Map>().Where(p => Child(p,"birds").ContainsKey(key)).Select(p => Site(p,key)).ToArray()).ToArray();
            var rows = List(Read("recorded/"+key),"schedule");
            Assert.AreEqual(48*regions.Sum(r => r.Length),rows.Count);
            foreach (Map row in rows)
            {
                var args = (Rows)row["in"];
                var region = regions.Single(r => r.Any(p => p.id == (string)args[1]));
                var site = region.Single(p => p.id == (string)args[1]);
                var ctx = new BirdHabits((int)(double)args[0],sp,region,site,(int)(double)args[2],this,secondsPerDay:1800);
                var pose = ctx.Schedule(Number(args[3]));
                var expected = (Rows)row["out"];
                string label = string.Join(" ",args);
                Assert.AreEqual(expected != null,pose.Here,label);
                if (!pose.Here) continue;
                Assert.AreEqual(expected[0],pose.State,label);
                Assert.AreEqual(expected[1],pose.Frame,label);
                Assert.AreEqual(expected[5],pose.Dir,label);
                Assert.AreEqual(expected[6],pose.Hidden ? 1 : 0,label);
                Assert.AreEqual(expected[7],pose.Surface,label);
                int tolerance = pose.Surface == "air" ? 4 : 0;
                int i = 2;
                foreach (double v in new[]{pose.X,pose.Y,pose.Z})
                    Assert.LessOrEqual(Abs(Bits(expected[i++])-BitConverter.DoubleToInt64Bits(v)),tolerance,label);
            }
        }

        [TestCase("crow"),TestCase("heron"),TestCase("eider")]
        public void Walk(string key)
        {
            var k = Load(key).react;
            var state = new BirdFright();
            int index = 0;
            var rows = List(Read("recorded/"+key),"react");
            foreach (int count in new[]{30,12,120})
            {
                var first = (Rows)((Map)rows[index])["in"];
                double start = Number(first[0]), speed = Number(first[1]), wind = Number(first[2]), dt = Number(first[3]);
                for (int i = 0; i < count; i++)
                {
                    state.Step(k,Max(0,start-speed*dt*i),speed,wind,dt);
                    if (i%3 != 0) continue;
                    var expected = (Rows)((Map)rows[index++])["out"];
                    Assert.AreEqual(expected[0],state.Mode.ToString().ToLowerInvariant());
                    Assert.AreEqual(Bits(expected[1]),BitConverter.DoubleToInt64Bits(state.Age));
                    Assert.AreEqual(Bits(expected[2]),BitConverter.DoubleToInt64Bits(state.Calm));
                }
            }
            Assert.AreEqual(rows.Count,index);
        }
    }
}
