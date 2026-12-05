using HiddenHarbours.Tools.RigBaking;
using NUnit.Framework;

namespace HiddenHarbours.Tests.RigBaking
{
    /// <summary>
    /// The owner's ruling of 2026-12-05: no dots of any kind on any art (no ordered dither, no weathering
    /// speckle, no scattered single pixels) and no dark outlines on interiors and props. The room and
    /// prop rigs read it from their own <c>FLAT_TONES</c>; <c>{flat:false}</c> is the A/B and still
    /// draws the dithered, keylined look.
    /// </summary>
    public sealed class BuildingFlatTonesTests
    {
        const int KeyR = 0x1a, KeyG = 0x1c, KeyB = 0x22;   // the retired keyline, #1a1c22

        static IRigScriptHost Host(params string[] rigKeys)
        {
            IRigScriptHost host = RigScriptHostFactory.Create();
            foreach (string key in rigKeys) RigCatalog.Install(host, RigCatalog.Get(key));
            return host;
        }

        [TestCase("bed", "{wood:'walnut',fabric:'sage',fabric2:'cream',weather:0.2}")]
        [TestCase("dresser", "{weather:0.2}")]
        public void PropRig_DrawsFlatByDefault_AndKeepsTheDitherAsTheAB(string prop, string opts)
        {
            using IRigScriptHost host = Host("interiorProp");
            int w = (int)host.EvaluateNumber("PropIso.W"), h = (int)host.EvaluateNumber("PropIso.H");
            string withFlat = opts.Insert(opts.Length - 1, ",flat:false");
            for (int dir = 0; dir < 8; dir += 3)
            {
                byte[] flat = host.EvaluateBytes($"PropIso.render('{prop}',{dir},{opts})");
                byte[] dither = host.EvaluateBytes($"PropIso.render('{prop}',{dir},{withFlat})");
                AssertFlat(flat, dither, w, h, $"{prop} dir {dir}");
            }
        }

        [Test]
        public void RoomRig_DrawsFlatByDefault_AndKeepsTheDitherAsTheAB()
        {
            using IRigScriptHost host = Host("interiorProp", "interior");
            int w = (int)host.EvaluateNumber("InteriorIso.W"), h = (int)host.EvaluateNumber("InteriorIso.H");
            byte[] flat = host.EvaluateBytes("InteriorIso.render(1,{preset:'seasideParlor'})");
            byte[] dither = host.EvaluateBytes("InteriorIso.render(1,{preset:'seasideParlor',flat:false})");
            AssertFlat(flat, dither, w, h, "seasideParlor");
        }

        /// <summary>The wharf rig (water-side wharf, marina floats, the St Peters landing deck): no speckle, no
        /// scattered single pixels, the same silhouette as the A/B arm, and no keyline either way.</summary>
        [TestCase("timberDolphin", 1)]
        [TestCase("concreteFloat", 6)]
        public void WharfRig_DrawsFlatByDefault_AndKeepsTheOldPictureAsTheAB(string preset, int dir)
        {
            using IRigScriptHost host = RigScriptHostFactory.Create();
            RigCatalog.InstallModule(host, RigCatalog.Get("wharfRig2"));
            int w = (int)host.EvaluateNumber($"(globalThis.__fr=WharfRig2.frame('{preset}',{{dir:{dir}}})).w");
            int h = (int)host.EvaluateNumber("__fr.h");
            byte[] flat = host.EvaluateBytes("WharfRig2.relight(__fr,WharfRig2.REF_SKY)");
            host.EvaluateNumber($"(globalThis.__fo=WharfRig2.frame('{preset}',{{dir:{dir},flat:false}})).w");
            byte[] old = host.EvaluateBytes("WharfRig2.relight(__fo,WharfRig2.REF_SKY)");
            Assert.That(host.EvaluateNumber("WharfRig2.FLAT_TONES.on?1:0"), Is.EqualTo(1), "flat tones are the default");
            Assert.That(old.Length, Is.EqualTo(flat.Length), $"{preset}: the cell never changes size");
            Assert.That(Isolated(old, w, h), Is.GreaterThan(0), $"{preset}: the A/B arm still speckles");
            Assert.That(Isolated(flat, w, h), Is.EqualTo(0), $"{preset}: no pixel unlike all eight of its neighbours");
            for (int i = 3; i < flat.Length; i += 4)
                Assert.That(flat[i] > 0, Is.EqualTo(old[i] > 0), $"{preset}: flat tones never move the silhouette");
        }

        static void AssertFlat(byte[] flat, byte[] dither, int w, int h, string what)
        {
            // The dither's mark is the 2x2 checker; stepped geometry can make a few by itself, so the flat
            // render must sit far below the A/B arm rather than at zero.
            int flatCells = Checkerboards(flat, w, h), ditherCells = Checkerboards(dither, w, h);
            Assert.That(ditherCells, Is.GreaterThan(20), $"{what}: the A/B arm still dithers");
            Assert.That(flatCells * 4, Is.LessThan(ditherCells),
                $"{what}: a flat-toned render carries no dither ({flatCells} checker cells vs {ditherCells} dithered)");
            Assert.That(Isolated(flat, w, h), Is.EqualTo(0),
                $"{what}: a flat-toned render carries no pixel unlike all eight of its neighbours");
            Assert.That(Keyline(dither), Is.GreaterThan(0), $"{what}: the A/B arm still keylines");
            Assert.That(Keyline(flat), Is.EqualTo(0), $"{what}: no near-black keyline; the ring is a tone step");
            for (int i = 3; i < flat.Length; i += 4)
                Assert.That(flat[i] > 0, Is.EqualTo(dither[i] > 0), $"{what}: flat tones never move the silhouette");
        }

        /// <summary>Opaque pixels whose colour differs from all eight (opaque) neighbours.</summary>
        static int Isolated(byte[] rgba, int w, int h)
        {
            int n = 0;
            uint At(int x, int y) { int i = (y * w + x) * 4; return rgba[i + 3] == 0 ? 0u : (uint)(rgba[i] | rgba[i + 1] << 8 | rgba[i + 2] << 16 | 0xFF000000); }
            for (int y = 1; y + 1 < h; y++)
                for (int x = 1; x + 1 < w; x++)
                {
                    uint c = At(x, y);
                    if (c == 0) continue;
                    bool alone = true;
                    for (int dy = -1; dy <= 1 && alone; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            if (dx == 0 && dy == 0) continue;
                            uint o = At(x + dx, y + dy);
                            if (o == 0 || o == c) { alone = false; break; }
                        }
                    if (alone) n++;
                }
            return n;
        }

        /// <summary>2x2 cells of the form a b / b a with a != b, all opaque: the ordered dither's mark.</summary>
        static int Checkerboards(byte[] rgba, int w, int h)
        {
            int n = 0;
            uint At(int x, int y) { int i = (y * w + x) * 4; return rgba[i + 3] == 0 ? 0u : (uint)(rgba[i] | rgba[i + 1] << 8 | rgba[i + 2] << 16 | 0xFF000000); }
            for (int y = 0; y + 1 < h; y++)
                for (int x = 0; x + 1 < w; x++)
                {
                    uint a = At(x, y), b = At(x + 1, y), c = At(x, y + 1), d = At(x + 1, y + 1);
                    if (a != 0 && b != 0 && a == d && b == c && a != b) n++;
                }
            return n;
        }

        static int Keyline(byte[] rgba)
        {
            int n = 0;
            for (int i = 0; i < rgba.Length; i += 4)
                if (rgba[i + 3] != 0 && rgba[i] == KeyR && rgba[i + 1] == KeyG && rgba[i + 2] == KeyB) n++;
            return n;
        }
    }
}
