using System;
using System.Globalization;
using System.IO;
using System.Linq;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Tools.RigBaking;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.RigBaking
{
    public class SeatedHelmContractTests
    {
        [Serializable] class WalkPins { public AnchorPins anchors; public Use[] interact; }
        [Serializable] class Use { public string id; public Vector3 reach; }
        [Serializable] class AnchorPins { public Vector3 helm, helmSeat, pilot, wheel; public SidePin[] feet, grips; }
        [Serializable] class SidePin { public string id; public float x, y, z; public Vector3 V => new Vector3(x, y, z); }
        static Vector3 Side(SidePin[] pins, string id) => pins.Single(p => p.id == id).V;
        [TestCase(false)]
        [TestCase(true)]
        public void CommittedSkins_ReplayEveryCalibratedFrameAndContactFromTheSourceRig(bool current)
        {
            var kit = current ? CharacterRigKit.Rig13 : CharacterRigKit.Rig10;
            string path = current ? CharacterSkinAssetBaker.SeatedHelmContractPath13 : CharacterSkinAssetBaker.SeatedHelmContractPath;
            var contract = CharacterSkinAssetBaker.ReadSeatedHelmContract(path);
            Assert.AreEqual(4, contract.rows.Length);
            foreach (var row in contract.rows)
            {
                var a = JsonUtility.FromJson<WalkPins>(File.ReadAllText(Path.Combine(RigCatalog.RepoRoot,row.walk))).anchors;
                Assert.Less(Vector3.Distance(a.helm,row.seat), .00001f);
                if (row.IsAstride)
                {
                    // A saddle: the pivot is under the seat at footwell height, and the rig is handed the
                    // hull's own seat, grips and footwells in that frame (the tool rounds to 0.1 mm).
                    Vector3 o = new Vector3(a.helm.x, a.helm.y + .02f, Side(a.feet, "port").z);
                    Assert.Less(Vector3.Distance(o, row.floorOrigin), .0001f);
                    Assert.Less(Vector3.Distance(a.helm - o, row.saddle.seat), .0001f);
                    Assert.Less(Vector3.Distance(Side(a.grips, "port") - o, row.saddle.gripL), .0001f);
                    Assert.Less(Vector3.Distance(Side(a.grips, "stbd") - o, row.saddle.gripR), .0001f);
                    Assert.Less(Vector3.Distance(Side(a.feet, "port") - o, row.saddle.pegL), .0001f);
                    Assert.Less(Vector3.Distance(Side(a.feet, "stbd") - o, row.saddle.pegR), .0001f);
                    Assert.Less(row.saddle.gripL.x, 0f, "port is the figure's left");
                    continue;
                }
                Assert.Less(Vector3.Distance(a.wheel,row.wheel), .00001f);
                Assert.Less(Vector3.Distance(new Vector3(a.helm.x,a.helm.y+.02f,a.pilot.z),row.floorOrigin), .00001f);
                Assert.AreEqual(a.helm.z-a.pilot.z,row.seatZ,.00001f);
                Assert.AreEqual(a.wheel.z-a.pilot.z,row.wheelZ,.00001f);
                Assert.AreEqual(a.wheel.y-row.floorOrigin.y,row.wheelY,.00001f);
            }
            string hash = CharacterSkinExtractor.LfSha256File(Path.Combine(RigCatalog.RepoRoot, path));
            int skins = 0, frames = 0;
            using var host = RigScriptHostFactory.Create();
            CharacterSkinExtractor.Load9(host, kit);
            foreach (string file in Files(current))
            {
                var skin = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(file.Replace('\\', '/'));
                Assert.AreEqual(contract.rigSha256, skin.SourceRigSha256, file);
                Assert.AreEqual(contract.posesSha256, skin.BaseRigSha256, file);
                var bones = CharacterSkinExtractor.ReadSkeleton9(host, skin.Preset);
                Assert.AreEqual(skin.BoneCount, bones.Length);
                foreach (var row in contract.rows)
                {
                    var raw = CharacterSkinExtractor.ReadClip9(host, skin.Preset, row.Clip, bones, out _, row.OptionsJson);
                    Assert.IsTrue(skin.TryGetClip(row.state, out var clip), file + " " + row.state);
                    Assert.IsTrue(skin.DrawsAsMesh(row.state));
                    Assert.AreEqual(hash, clip.PoseContractSha256);
                    Assert.AreEqual(6, clip.FrameCount);
                    Assert.AreEqual(raw.Frames * bones.Length, clip.Keys.Length);
                    Assert.AreEqual(6, clip.SeatPins.Length);
                    Assert.AreEqual(6, clip.HandLeftPins.Length);
                    Assert.AreEqual(6, clip.HandRightPins.Length);
                    Assert.AreEqual(6, clip.FootLeftPins.Length);
                    Assert.AreEqual(6, clip.FootRightPins.Length);
                    for (int i = 0; i < clip.Keys.Length; i++)
                    {
                        Assert.Less(Vector3.Distance(raw.Pos[i].ToVector3(), clip.Keys[i].Position), .00001f);
                        var q = new Quaternion((float)raw.Rx[i], (float)raw.Ry[i], (float)raw.Rz[i], (float)raw.Rw[i]);
                        var baked = clip.Keys[i].Rotation;
                        Assert.Less(Mathf.Abs(q.x-baked.x), .000001f);
                        Assert.Less(Mathf.Abs(q.y-baked.y), .000001f);
                        Assert.Less(Mathf.Abs(q.z-baked.z), .000001f);
                        Assert.Less(Mathf.Abs(q.w-baked.w), .000001f);
                    }
                    for (int f = 0; f < 6; f++)
                    {
                        string u = (f / 6d).ToString("R", CultureInfo.InvariantCulture);
                        string packed = host.EvaluateString("(function(){var C=" + kit.GlobalName + ",P=C.pinsOf(C.evalClip('" + row.Clip + "'," +
                            u + ",__hhClip.build," + row.OptionsJson + "));return P.handL.concat(P.handR,P.footL,P.footR).join(',');})()");
                        var p = packed.Split(',').Select(v => float.Parse(v, CultureInfo.InvariantCulture)).ToArray();
                        Vector3[] actual = { clip.HandLeftPins[f], clip.HandRightPins[f], clip.FootLeftPins[f], clip.FootRightPins[f] };
                        for (int j = 0; j < 4; j++) Assert.Less(Vector3.Distance(actual[j], new Vector3(p[j*3],p[j*3+1],p[j*3+2])), .00001f);
                        Assert.Less(Vector3.Distance(row.floorOrigin + clip.SeatPins[f], row.seat), .00001f);
                        frames++;
                    }
                }
                skins++;
            }
            // The ten rig presets plus charskin.basil, charskin.hubert and the twenty-nine villagers' outfits:
            // 41 skins x 4 rows x 6 frames (re-counted from the skin folder, 2026-12-19, after the St Peters households' three).
            Assert.AreEqual(current ? 8 : 41, skins);
            Assert.AreEqual(current ? 192 : 984, frames);
        }

        internal static string[] Files(bool current)
        {
            if (!current) return Directory.GetFiles("Assets/_Project/Data/Characters/Skin", "*.asset");
            return CharacterBuilderDef.LoadShipped().Builds
                .Where(b => CharacterBuilder.RefusePreset(CharacterBuilderDef.LoadShipped(), b.Preset, CharacterAudience.Player) == null)
                .Select(b => AssetDatabase.GetAssetPath(b.Visual.Skin)).ToArray();
        }

        [Test]
        public void FourCalibrationsFitSixHelms_StandingAnchorsStayIndependent()
        {
            int enrolled = 0;
            foreach (string file in Directory.GetFiles("Assets/_Project/Data/Boats/Visuals", "*.asset"))
            {
                var v = AssetDatabase.LoadAssetAtPath<BoatVisualDef>(file.Replace('\\', '/'));
                if (v != null && !string.IsNullOrEmpty(v.SeatedHelmState)) enrolled++;
            }
            // The other wheelhouses use the same chair and wheel offsets. Prove
            // those contacts against the source pins before counting it as covered.
            var rows = CharacterSkinAssetBaker.ReadSeatedHelmContract().rows;
            var row = rows.Single(r => r.state == "drive_helm_express_cruiser");
            var redrawn = LobsterVariantFleet.All.Where(v => v.Redrawn).ToArray();
            foreach (var (visual, walk) in new[]
            {
                ("MusselBoatIso", "musselBoatIsoRig.mussel_boat"),
                ("LobsterCarrierIso", "lobsterCarrierIsoRig.lobster_carrier"),
                ("CapeIslanderIso", "capeIslanderIsoRig.cape_islander"),
            }.Concat(redrawn.Select(v => (v.AssetName, "lobsterBoatVariantsIsoRig." + v.HullId))))
            {
                var boat = AssetDatabase.LoadAssetAtPath<BoatVisualDef>($"Assets/_Project/Data/Boats/Visuals/{visual}.asset");
                var sheet = JsonUtility.FromJson<WalkPins>(File.ReadAllText(Path.Combine(RigCatalog.RepoRoot,
                    $"docs/art/rigs/gameplay/{walk}.walk.json")));
                var pins = sheet.anchors;
                Assert.AreEqual(row.state, boat.SeatedHelmState);
                // The carrier's pilot pin locates the feet ahead of the chair.
                // Place the clip origin by its seated contact, at sole height.
                Vector3 origin = boat.SeatedHelmFloorOrigin;
                if (visual == "MusselBoatIso") Assert.AreEqual(pins.pilot, origin);
                Assert.AreEqual(pins.pilot.z, origin.z);
                Assert.Less(Vector3.Distance(pins.helmSeat - origin, row.seat - row.floorOrigin), .00001f);
                Assert.Less(Vector3.Distance(pins.wheel - origin, row.wheel - row.floorOrigin), .00001f);
                Assert.AreEqual(sheet.interact.Single(i => i.id == "helm").reach, boat.Interior.Anchors.Single(a => a.Id == "helm").ReachPoint);
                Assert.IsTrue(boat.HelmUsesRoomDepth);
            }
            Assert.AreEqual(rows.Length + 3 + redrawn.Length, enrolled);
            var ski = AssetDatabase.LoadAssetAtPath<BoatVisualDef>("Assets/_Project/Data/Boats/Visuals/JetSkiIso.asset");
            Assert.AreEqual("astride_helm_jet_ski", ski.SeatedHelmState);
            var gf = AssetDatabase.LoadAssetAtPath<BoatVisualDef>("Assets/_Project/Data/Boats/Visuals/GoFastIso.asset");
            Assert.AreEqual(new Vector3(.42f,-2.18f,.62f), gf.SeatedHelmFloorOrigin);
            Assert.AreEqual(new Vector3(.42f,-1.86f,.62f), gf.Interior.Anchors.Single(a => a.Id == "helm").ReachPoint);
        }
    }
}
