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
    /// The five Nine Mile Creek main street shop fronts and their ground floor rooms, held to the contract their
    /// bake wrote (<c>nmcMainStreetShops.contract.json</c>, from <c>docs/art/rigs/nmc-main-street-shops-kit/bake.cjs</c>):
    /// every sheet is a PNG of the contract's size, its grid holds eight cells, the pivot is inside the cell, a shell
    /// has its sidecar, a room has the same footprint as its shell, and the rig sources are the ones the pictures
    /// were baked from. File reads only: no rig host.
    /// </summary>
    public class NmcMainStreetShopsBakeTests
    {
        const string Folder = "Assets/_Project/Art/Sprites/NineMileCreek/MainStreetShops/";
        const string ContractFile = "nmcMainStreetShops.contract.json";
        const int Facings = 8;

        static readonly string[] Street = { "nmcChandlery", "nmcTideTable", "nmcGrocer", "nmcHardware", "nmcPostOffice" };

        [Serializable] class Source { public string path; public string sha256Lf; }
        [Serializable] class Entry
        {
            public string key; public string level; public string sheet; public string trade; public string preset;
            public int facings; public int cols; public int rows; public int cellW; public int cellH;
            public float pivotX; public float pivotY; public int sheetW; public int sheetH;
            public float footprintWidthMetres; public float footprintLengthMetres; public float[] doorX; public float[] doorY;
        }
        [Serializable] class Contract { public int ppu; public int facings; public int importSizeCap; public string[] street; public Source[] sources; public Entry[] shells; public Entry[] levels; }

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
        public void TheContractHoldsTheFiveFrontsInStreetOrder_EachWithItsGroundFloor()
        {
            CollectionAssert.AreEqual(Street, _contract.street);
            CollectionAssert.AreEqual(Street, _contract.shells.Select(e => e.key).ToArray());
            CollectionAssert.AreEqual(Street, _contract.levels.Select(e => e.key).ToArray());
            Assert.IsTrue(_contract.levels.All(e => e.level == "ground"), "every room here is a ground floor");
            Assert.AreEqual(32, _contract.ppu);
            Assert.AreEqual(Facings, _contract.facings);
        }

        [Test]
        public void EverySheetIsThePngTheContractDescribes()
        {
            foreach (Entry e in _contract.shells.Concat(_contract.levels))
            {
                string file = Folder + e.sheet;
                Assert.IsTrue(File.Exists(file), file + " is missing");
                Assert.IsTrue(File.Exists(file + ".meta"), file + " has no .meta");
                (int w, int h) = PngSize(file);
                if (w != 0)   // 0: this checkout holds a Git LFS pointer in the picture's place; the kit's bake --check is the pin there
                {
                    Assert.AreEqual(e.sheetW, w, e.sheet + " width");
                    Assert.AreEqual(e.sheetH, h, e.sheet + " height");
                }
                Assert.AreEqual(e.cols * e.cellW, e.sheetW, e.sheet + ": cols x cellW");
                Assert.AreEqual(e.rows * e.cellH, e.sheetH, e.sheet + ": rows x cellH");
                Assert.AreEqual(Facings, e.facings, e.sheet + " facings");
                Assert.GreaterOrEqual(e.cols * e.rows, Facings, e.sheet + ": the grid holds eight cells");
                Assert.LessOrEqual(Math.Max(e.sheetW, e.sheetH), _contract.importSizeCap, e.sheet + " is over the import cap");
                Assert.IsTrue(e.pivotX > 0 && e.pivotX < e.cellW && e.pivotY > 0 && e.pivotY < e.cellH, e.sheet + ": the pivot is inside the cell");
                Assert.AreEqual(e.cellW / 2f, e.pivotX, 0.01f, e.sheet + ": the pivot is the middle of the cell across");
                Assert.AreEqual(Facings, e.doorX.Length, e.sheet + " door anchors");
                Assert.AreEqual(Facings, e.doorY.Length, e.sheet + " door anchors");
            }
        }

        [Test]
        public void EveryShellHasItsSidecar_AndItsRoomSharesItsFootprint()
        {
            foreach (Entry shell in _contract.shells)
            {
                string sidecar = Folder + Path.GetFileNameWithoutExtension(shell.sheet) + ".json";
                Assert.IsTrue(File.Exists(sidecar), sidecar + " is missing");
                Entry room = _contract.levels.Single(l => l.key == shell.key);
                Assert.AreEqual(shell.footprintWidthMetres, room.footprintWidthMetres, 0.001f, shell.key + ": room and shell width");
                Assert.AreEqual(shell.footprintLengthMetres, room.footprintLengthMetres, 0.001f, shell.key + ": room and shell length");
                Assert.AreEqual(shell.trade, room.trade, shell.key + ": room and shell trade");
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
