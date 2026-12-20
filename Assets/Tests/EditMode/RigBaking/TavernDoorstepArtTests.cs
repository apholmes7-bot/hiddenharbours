using System.IO;
using HiddenHarbours.Art;
using HiddenHarbours.Tools.RigBaking;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;

namespace HiddenHarbours.Tests.RigBaking
{
    /// <summary>
    /// <b>The tavern's doorstep in boards</b> (12-19): the house rig's planked entry (<c>opts.entrySteps:'planked'</c>,
    /// <c>plankedEntry</c> in <c>docs/art/rigs/village-return/houses-kit/Art/houseIsoRig.js</c>) dresses the same deck
    /// and treads the plain entry draws, so only the entry's own tones change: the coverage, depth and normals the
    /// light channels are packed from stay the plain entry's, nothing outside the entry moves, and a house not dialled
    /// draws as before. The tavern's shell is dialled with it, and its light through the open door starts at the door.
    /// </summary>
    public sealed class TavernDoorstepArtTests
    {
        /// <summary>The tavern shell's dials as the art drop bakes them (its sidecar's optionsJs, less the new one).</summary>
        const string Tavern = "{era:'plain',shape:'gable',siding:'shingle',body:'greyShingle',roof:'asphaltBrown',size:1.2," +
                              "windows:'twoOverTwo',winDensity:0.75,attic:'gable',porch:'none',upperWindows:true,dormers:0," +
                              "chimneys:1,shutters:'none',doorPaint:'red',stovepipe:true,roofPatches:3,weather:0.6}";

        static string Planked => Tavern.Insert(Tavern.Length - 1, ",entrySteps:'planked'");

        static IRigScriptHost Host()
        {
            IRigScriptHost host = RigScriptHostFactory.Create();
            RigCatalog.Install(host, RigCatalog.Get("house"));
            return host;
        }

        /// <summary>Three facings that show the eave door full on and from either side: the coverage, depth and normals (what the mask
        /// and normal sheets are packed from) are the plain entry's texel for texel; only texture tones differ, and some do.</summary>
        [TestCase(5)]
        [TestCase(6)]
        [TestCase(7)]
        public void PlankedEntry_KeepsThePlainEntrysShape_AndChangesOnlyItsTones(int dir)
        {
            using IRigScriptHost host = Host();
            host.EvaluateNumber($"(globalThis.__a=HouseIso.frame({dir},{Tavern}),globalThis.__b=HouseIso.frame({dir},{Planked}),0)");
            Assert.That(host.EvaluateNumber("__a.W*__a.H"), Is.EqualTo(host.EvaluateNumber("__b.W*__b.H")), "the frame never changes size");
            double shape = host.EvaluateNumber(
                "(()=>{const A=__a.gb,B=__b.gb,n=__a.W*__a.H;let k=0;for(let i=0;i<n;i++){" +
                "if(A.a[i]!==B.a[i]){k++;continue;}if(!A.a[i])continue;" +
                "if(A.d[i]!==B.d[i]||A.nx[i]!==B.nx[i]||A.ny[i]!==B.ny[i]||A.nz[i]!==B.nz[i])k++;}return k;})()");
            Assert.That(shape, Is.EqualTo(0), $"dir {dir}: the planked entry moves coverage, depth or a normal");
            double tones = host.EvaluateNumber(
                "(()=>{const A=__a.gb,B=__b.gb,n=__a.W*__a.H;let k=0;for(let i=0;i<n;i++)if(A.a[i]&&A.sb[i]!==B.sb[i])k++;return k;})()");
            Assert.That(tones, Is.GreaterThan(200), $"dir {dir}: the boards, seams, nosings and wear draw nothing");
        }

        /// <summary>Every texel the planked entry changes in the lit picture lies inside the entry as the camera sees it:
        /// the portico's ground rectangle from the ground to its deck, projected; nothing else on the house moves.</summary>
        [TestCase(5)]
        [TestCase(6)]
        [TestCase(7)]
        public void PlankedEntry_ChangesNothingOutsideTheEntry(int dir)
        {
            using IRigScriptHost host = Host();
            byte[] plain = host.EvaluateBytes($"HouseIso.render({dir},{Tavern})");
            byte[] planked = host.EvaluateBytes($"HouseIso.render({dir},{Planked})");
            int w = (int)host.EvaluateNumber("HouseIso.W");
            Assert.That(planked.Length, Is.EqualTo(plain.Length));
            // the projected box of the portico rectangle between the ground and 0.6 m (its deck is the foundation's height)
            host.EvaluateNumber($"(globalThis.__r=HouseIso.footprint({Tavern}).find(q=>q.id==='portico'),0)");
            Assert.That(host.EvaluateNumber("__r?1:0"), Is.EqualTo(1), "the tavern's eave door has a portico");
            string corners = $"[[__r.x0,__r.y0],[__r.x1,__r.y0],[__r.x1,__r.y1],[__r.x0,__r.y1]].flatMap(p=>[0,0.6].map(z=>HouseIso.project({dir},[p[0],p[1],z])))";
            int x0 = (int)System.Math.Floor(host.EvaluateNumber($"Math.min(...{corners}.map(q=>q.x))")) - 1;
            int x1 = (int)System.Math.Ceiling(host.EvaluateNumber($"Math.max(...{corners}.map(q=>q.x))")) + 1;
            int y0 = (int)System.Math.Floor(host.EvaluateNumber($"Math.min(...{corners}.map(q=>q.y))")) - 1;
            int y1 = (int)System.Math.Ceiling(host.EvaluateNumber($"Math.max(...{corners}.map(q=>q.y))")) + 1;
            int inside = 0, outside = 0, alpha = 0;
            for (int i = 0; i < plain.Length; i += 4)
            {
                if (plain[i + 3] != planked[i + 3]) alpha++;
                if (plain[i] == planked[i] && plain[i + 1] == planked[i + 1] && plain[i + 2] == planked[i + 2]) continue;
                int px = (i / 4) % w, py = (i / 4) / w;
                if (px >= x0 && px <= x1 && py >= y0 && py <= y1) inside++; else outside++;
            }
            Assert.That(alpha, Is.EqualTo(0), $"dir {dir}: the silhouette moved");
            Assert.That(outside, Is.EqualTo(0), $"dir {dir}: {outside} texels changed outside the entry ({x0}..{x1}, {y0}..{y1})");
            Assert.That(inside, Is.GreaterThan(200), $"dir {dir}: the entry looks the same planked as plain");
        }

        /// <summary>The plain entry is one flat tone of wood on its top seen full on (facing 6; the fault: a flat
        /// slab); the planked one shows boards, seams, nosings and the worn middle: at least four tones.</summary>
        [Test]
        public void PlankedEntry_ReadsAsBoards_WhereThePlainOneWasOneTone()
        {
            using IRigScriptHost host = Host();
            int Tones(string opts) => (int)host.EvaluateNumber(
                $"(()=>{{const fr=HouseIso.frame(6,{opts}),gb=fr.gb,s=new Set();" +
                $"const q=HouseIso.footprint({opts}).find(q=>q.id==='portico');" +
                "const P=(x,y,z)=>HouseIso.project(6,[x,y,z]);const c=[P(q.x0,q.y0,0.6),P(q.x1,q.y1,0)];" +
                "const X0=Math.ceil(Math.min(c[0].x,c[1].x))+2,X1=Math.floor(Math.max(c[0].x,c[1].x))-2,Y0=Math.ceil(Math.min(c[0].y,c[1].y))+2,Y1=Math.floor(Math.max(c[0].y,c[1].y))-2;" +
                "for(let y=Y0;y<=Y1;y++)for(let x=X0;x<=X1;x++){const i=y*fr.W+x;if(gb.a[i])s.add(gb.sb[i]);}return s.size;})()");
            Assert.That(Tones(Tavern), Is.LessThanOrEqualTo(1), "the plain entry was expected to be one tone (the fault)");
            Assert.That(Tones(Planked), Is.GreaterThanOrEqualTo(4), "the planked entry should show boards, seams, nosings and wear");
        }

        /// <summary>The tavern shell is dialled planked: the shell's dials, the art drop's bake script and the committed
        /// sidecar beside the sheets all say so (a re-bake from any of them draws the boards).</summary>
        [Test]
        public void TheTavernShell_IsDialledPlanked_Everywhere()
        {
            Assert.That(StPetersTavernShell.Dialled.TryGetValue("entrySteps", out object v) ? v : null, Is.EqualTo("planked"));
            string root = Directory.GetCurrentDirectory();
            string sidecar = File.ReadAllText(Path.Combine(root, StPetersTavernShell.SidecarPath));
            StringAssert.Contains("entrySteps:'planked'", sidecar, "the committed sheets' sidecar");
            string bake = File.ReadAllText(Path.Combine(root, "docs/art/st-peters-tavern/bake_tavern.mjs"));
            StringAssert.Contains("entrySteps:'planked'", bake, "the art drop's bake script");
        }

        /// <summary>The light out of the open door starts at the door as drawn and fades past the foot of the steps: its
        /// foot stands back inside the threshold (a window glow lights only the ground in front of its foot, and the
        /// step's top is drawn above its ground), and it reaches further than the steps run out, so its edge falls on
        /// the ground beyond them and not along the step's outline.</summary>
        [Test]
        public void TheLightThroughTheDoor_StartsAtTheDoor_AndFadesPastTheSteps()
        {
            var def = AssetDatabase.LoadAssetAtPath<TavernDef>("Assets/_Project/Data/Regions/StPetersVillage/tavern.st_peters.asset");
            Assert.That(def, Is.Not.Null);
            using IRigScriptHost host = Host();
            double depth = host.EvaluateNumber($"(q=>q.x1-q.x0)(HouseIso.footprint({Planked}).find(q=>q.id==='portico'))");
            Assert.That(depth, Is.GreaterThan(1f), "the portico runs out from the wall");
            Assert.That(def.DoorSpillOutMetres, Is.LessThan(0f), "the light's foot stands back inside the doorway");
            Assert.That(def.DoorSpillReachMetres, Is.GreaterThan(depth * SpriteLightMath.GroundDepthScale - def.DoorSpillOutMetres * SpriteLightMath.GroundDepthScale),
                "the light reaches past the foot of the steps");
        }
    }
}
