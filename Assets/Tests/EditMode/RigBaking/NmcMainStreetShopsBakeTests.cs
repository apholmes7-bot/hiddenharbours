using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.RigBaking
{
    /// <summary>
    /// The chandlery and the two walk-in rooms baked for <c>keyscene.nmc_main_street</c>, held to the contract their bake
    /// wrote (<c>nmcMainStreetShops.contract.json</c>, from <c>docs/art/rigs/nmc-main-street-shops-kit/bake.cjs</c>): the
    /// three pictures are there with their sidecars, each is a PNG of the contract's size with its pivot inside it, a room
    /// has the footprint of the building it belongs to, and the rig sources are the ones the pictures were baked from.
    /// File reads only: no rig host.
    /// </summary>
    public class NmcMainStreetShopsBakeTests
    {
        const string Folder = "Assets/_Project/Art/Sprites/NineMileCreek/MainStreetShops/";
        const string ContractFile = "nmcMainStreetShops.contract.json";
        const int RecordFacing = 4;                      // the key scene stands both buildings with their street side south

        // file, kind, the key scene's building, footprint width and depth in metres (the record's)
        static readonly (string File, string Kind, string Building, float Width, float Depth)[] Expected =
        {
            ("NmcMainStreet_chandlery.png", "building", "structure.nmc_chandlery", 9f, 7f),
            ("NmcMainStreet_chandlery_room.png", "room", "structure.nmc_chandlery", 9f, 7f),
            ("NmcMainStreet_post_office_room.png", "room", "structure.nmc_main_street_post_office", 8.75f, 9.6f),
        };

        [Serializable] class Source { public string path; public string sha256Lf; }
        [Serializable] class Picture
        {
            public string file; public string sidecar; public string kind; public string building; public string piece;
            public int dir; public int w; public int h; public float[] pivotPx; public float footprintWidthMetres; public float footprintDepthMetres;
        }
        [Serializable] class Contract { public int ppu; public int dir; public string scene; public Source[] sources; public Picture[] pictures; }

        Contract _contract;

        [OneTimeSetUp]
        public void Load()
        {
            string path = Folder + ContractFile;
            Assert.IsTrue(File.Exists(path), path + " is missing: run the kit's bake");
            _contract = JsonUtility.FromJson<Contract>(File.ReadAllText(path));
            Assert.IsNotNull(_contract, "the contract did not parse");
        }

        [Test]
        public void TheContractHoldsTheChandleryAndTheTwoRooms_AtTheRecordsFootprints()
        {
            Assert.AreEqual("keyscene.nmc_main_street", _contract.scene);
            Assert.AreEqual(32, _contract.ppu);
            Assert.AreEqual(RecordFacing, _contract.dir);
            Assert.AreEqual(Expected.Length, _contract.pictures.Length, "exactly the three pictures");
            foreach (var want in Expected)
            {
                Picture p = _contract.pictures.SingleOrDefault(q => q.file == want.File);
                Assert.IsNotNull(p, want.File + " is not in the contract");
                Assert.AreEqual(want.Kind, p.kind, want.File + " kind");
                Assert.AreEqual(want.Building, p.building, want.File + " building");
                Assert.AreEqual(RecordFacing, p.dir, want.File + " facing");
                Assert.AreEqual(want.Width, p.footprintWidthMetres, 0.001f, want.File + " footprint width");
                Assert.AreEqual(want.Depth, p.footprintDepthMetres, 0.001f, want.File + " footprint depth");
            }
        }

        [Test]
        public void EveryPictureIsThePngTheContractDescribes_WithItsSidecar()
        {
            foreach (Picture p in _contract.pictures)
            {
                string file = Folder + p.file;
                Assert.IsTrue(File.Exists(file), file + " is missing");
                Assert.IsTrue(File.Exists(file + ".meta"), file + " has no .meta");
                Assert.IsTrue(File.Exists(Folder + p.sidecar), p.sidecar + " is missing");
                (int w, int h) = PngSize(file);
                if (w != 0)   // 0: this checkout holds a Git LFS pointer in the picture's place; the kit's bake --check is the pin there
                {
                    Assert.AreEqual(p.w, w, p.file + " width");
                    Assert.AreEqual(p.h, h, p.file + " height");
                }
                Assert.AreEqual(2, p.pivotPx.Length, p.file + " pivot");
                Assert.IsTrue(p.pivotPx[0] > 0 && p.pivotPx[0] < p.w && p.pivotPx[1] > 0 && p.pivotPx[1] < p.h, p.file + ": the pivot is inside the picture");
            }
        }

        [Test]
        public void TheRigSourcesAreTheOnesThePicturesWereBakedFrom()
        {
            Assert.IsNotEmpty(_contract.sources);
            foreach (Source s in _contract.sources)
            {
                Assert.IsTrue(File.Exists(s.path), s.path + " is missing");
                Assert.AreEqual(s.sha256Lf, Sha256Lf(s.path), s.path + " changed since the bake: re-run the kit's bake");
            }
        }

        static (int, int) PngSize(string file)
        {
            byte[] head = new byte[24];
            using (FileStream f = File.OpenRead(file)) { if (f.Read(head, 0, 24) < 24) return (0, 0); }
            if (!(head[1] == 'P' && head[2] == 'N' && head[3] == 'G')) return (0, 0);
            int w = (head[16] << 24) | (head[17] << 16) | (head[18] << 8) | head[19], h = (head[20] << 24) | (head[21] << 16) | (head[22] << 8) | head[23];
            return (w, h);
        }

        static string Sha256Lf(string file)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(File.ReadAllText(file, Encoding.UTF8).Replace("\r\n", "\n"));
            using (SHA256 sha = SHA256.Create()) return string.Concat(sha.ComputeHash(bytes).Select(b => b.ToString("x2")));
        }
    }
}
