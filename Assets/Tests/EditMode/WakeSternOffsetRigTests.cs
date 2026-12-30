using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using HiddenHarbours.Core;
using HiddenHarbours.Tools.RigBaking;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// Where every hull actually sheds her churn, re-derived from HER OWN RIG rather than from the
    /// number in the def beside it.
    ///
    /// <para><b>Why this exists.</b> PR 11a authored <c>HullMeshDef.WakeSternOffsetMeters</c> at
    /// LOA/2 on all 34 hulls, and LOA/2 is exact <i>only</i> for a hull whose origin sits amidships.
    /// This test settles both halves of that: it scrapes each rig's own loft to check the origin IS
    /// amidships (every rig places station <c>u</c> at <c>y = −L/2 + u·L</c>, so the transom at
    /// <c>u = 0</c> is exactly <c>L/2</c> astern), and then compares the def against the rig's own
    /// <c>L</c>.</para>
    ///
    /// <para><b>It found three.</b> A def is only as good as the length it was written from, and
    /// three were written from a length that is not the loft's: the cape from her BoatDef's 12.9 m
    /// where the rig lofts 12.8, and both zodiacs from the label length over their TUBES (7.28 /
    /// 6.66) where the rig lofts the hull at 7.00 / 6.40. Small on the cape (5 cm), a seventh of a
    /// metre on the RHIBs — and all three are the kind of drift that only ever gets worse, because
    /// the def and the rig had no test between them until now.</para>
    ///
    /// <para><b>Two independent sources, on purpose.</b> The def is data the game reads; the rig is
    /// the artwork's own source of truth. Comparing a transcription against itself would prove
    /// nothing (<c>bit-equality-is-unattainable-between-two-transcriptions</c>), so this reads the rig
    /// text at test time.</para>
    /// </summary>
    public class WakeSternOffsetRigTests
    {
        const string DefRoot = "Assets/_Project/Data/Boats/HullMeshes";
        const string RigRoot = "docs/art/rigs";

        /// <summary>A hull's def, the rig that lofts her, and how to find that hull's loft length in
        /// it. Multi-hull rigs key off the variant's own id so a reordering cannot silently swap two
        /// boats' sterns.</summary>
        static readonly (string Def, string Rig, string Pattern)[] Fleet =
        {
            ("MotorYacht84IsoHullMesh", "motorYacht84IsoRig.js", @"\bL\s*=\s*([0-9.]+)"),
            ("ExpeditionYacht120IsoHullMesh", "expeditionYacht120IsoRig.js", @"\bconst L\s*=\s*([0-9.]+),\s*yT\s*=\s*-L\s*/\s*2"),
            // This tender's station ends are +/-2.55; L and LOA also include different overhangs.
            ("YachtTenderIsoHullMesh", "yachtTenderIsoRig.js", @"\byT\s*=\s*(-[0-9.]+)"),
            ("BowriderIsoHullMesh",      "bowriderIsoRig.js",      @"\bconst L\s*=\s*([0-9.]+)"),
            ("JetSkiIsoHullMesh",        "jetSkiIsoRig.js",        @"\bconst L\s*=\s*([0-9.]+)"),
            ("ExpressCruiserIsoHullMesh", "cruiserIsoRig.js",      @"\bconst L\s*=\s*([0-9.]+)"),
            ("GoFastIsoHullMesh",        "goFastIsoRig.js",        @"\bconst L\s*=\s*([0-9.]+)"),
            ("CapeIslanderIsoHullMesh",  "capeIslanderIsoRig.js",  @"\bconst L\s*=\s*([0-9.]+)"),
            ("CoastalPacketIsoHullMesh", "coastalPacketIsoRig.js", @"\bconst L\s*=\s*([0-9.]+)"),
            ("ConsoleIsoHullMesh",       "consoleIsoRig.js",       @"\bconst L\s*=\s*([0-9.]+)"),
            ("DoryIsoHullMesh",          "doryIsoRig.js",          @"\bconst L\s*=\s*([0-9.]+)"),
            ("LobsterBoatIsoHullMesh",   "lobsterBoatIsoRig.js",   @"\bconst L\s*=\s*([0-9.]+)"),
            ("PuntIsoHullMesh",          "puntIsoRig.js",          @"\bconst L\s*=\s*([0-9.]+)"),
            // New hulls, bake 1. The paddle craft rig lofts the kayak first (its own L, TH 0.012).
            ("LeaseScowIsoHullMesh",     "leaseScowIsoRig.js",     @"\bconst L\s*=\s*([0-9.]+)"),
            ("OysterSkiffIsoHullMesh",   "oysterSkiffIsoRig.js",   @"\bconst L\s*=\s*([0-9.]+)"),
            ("SeaKayakIsoHullMesh",      "paddleCraftIsoRig.js",   @"\bconst L\s*=\s*([0-9.]+),\s*TH\s*=\s*0\.012"),
            ("CanoeIsoHullMesh",         "paddleCraftIsoRig.js",   @"\bconst L\s*=\s*([0-9.]+),\s*TH\s*=\s*0\.02;"),
            ("SailingDinghyIsoHullMesh", "dinghyIsoRig.js",        @"\bconst L\s*=\s*([0-9.]+),\s*TH\s*=\s*0\.012"),
            // New hulls, bake 3. The lifeboat and the tug loft their length on deck (L), not overall.
            ("PurseSeinerIsoHullMesh",   "purseSeinerIsoRig.js",   @"\bconst L\s*=\s*([0-9.]+)"),
            ("CoastGuardLifeboatIsoHullMesh", "lifeboatIsoRig.js", @"\bconst L\s*=\s*([0-9.]+)"),
            ("ScallopDraggerIsoHullMesh", "scallopDraggerIsoRig.js", @"\bconst L\s*=\s*([0-9.]+)"),
            ("MusselBoatIsoHullMesh", "musselBoatIsoRig.js", @"\bconst L\s*=\s*([0-9.]+)"),
            ("LobsterCarrierIsoHullMesh", "lobsterCarrierIsoRig.js", @"\bconst L\s*=\s*([0-9.]+)"),
            ("DeckBargeIsoHullMesh", "deckBargeIsoRig.js", @"\bconst LOA\s*=\s*([0-9.]+)"),
            ("HarbourTugIsoHullMesh",    "harbourTugIsoRig.js",    @"\bconst L\s*=\s*([0-9.]+)"),
            ("SideDraggerIsoHullMesh",   "sideDraggerIsoRig.js",   @"\bconst L\s*=\s*([0-9.]+)"),
            ("SportSkiffIsoHullMesh",    "sportSkiffIsoRig.js",    @"\bconst L\s*=\s*([0-9.]+)"),
            ("SportSkiffMk2IsoHullMesh", "sportSkiffMk2IsoRig.js", @"\bconst L\s*=\s*([0-9.]+)"),
            ("SternTrawlerIsoHullMesh",  "sternTrawlerIsoRig.js",  @"\bconst L\s*=\s*([0-9.]+)"),
            ("SternTrawlerMk2IsoHullMesh", "sternTrawlerMk2IsoRig.js", @"\bconst L\s*=\s*([0-9.]+)"),
            ("TankerIsoHullMesh",        "tankerIsoRig.js",        @"\bconst L\s*=\s*([0-9.]+)"),
            ("SportFisherConvertibleIsoHullMesh", "sportFisherIsoRig2.js",
                @"id:'convertible'[\s\S]{0,1500}?\bL:\s*([0-9.]+)"),
            ("SportFisherSkybridgeIsoHullMesh", "sportFisherIsoRig2.js",
                @"id:'skybridge'[\s\S]{0,1500}?\bL:\s*([0-9.]+)"),
            // ⚠️ The RHIBs carry two lengths: L is the LOFT (the hull the water sees) and loa is the
            // label length over the tubes. The wake is shed at the transom, so it is L.
            ("ZodiacHurricaneIsoHullMesh", "zodiacIsoRig.js", @"id:'hurricane'[\s\S]{0,200}?\bL:\s*([0-9.]+)"),
            ("ZodiacFrcIsoHullMesh",       "zodiacIsoRig.js", @"id:'frc'[\s\S]{0,200}?\bL:\s*([0-9.]+)"),
            // The sail rig kit's two sloops (S1, feat/sloops-on-the-dev-key). Their rigs live in the kit's
            // own folder, so this column carries the path under docs/art/rigs rather than a bare file name.
            ("SloopIsoHullMesh",   "sail-rig-kit/sloop-30/sloopIsoRig.js",   @"\bconst L\s*=\s*([0-9.]+)"),
            ("Sloop88IsoHullMesh", "sail-rig-kit/sloop-88/sloop88IsoRig.js", @"\bconst L\s*=\s*([0-9.]+)"),
        };

        static IEnumerable<(string Def, string Rig, string Pattern)> AllHulls()
        {
            foreach (var row in Fleet) yield return row;
            // The lobster variants: one rig, three grades, and six defs each (hardtop/open x three
            // regions) that share a grade's loft. Their L is the grade's own loa (the rig assigns
            // const L = Z.loa), so the grade id is the key.
            foreach (var grade in new[] { ("Inshore", "inshore"), ("Standard", "standard"),
                                          ("Offshore", "offshore") })
                foreach (string top in new[] { "Hardtop", "Open" })
                    foreach (string region in new[] { "Fundy", "Newfoundland", "Northumberland" })
                        yield return ($"Lobster{grade.Item1}{top}{region}IsoHullMesh",
                                      "lobsterBoatVariantsIsoRig.js",
                                      $@"id:'{grade.Item2}'[\s\S]{{0,200}}?loa:\s*([0-9.]+)");
        }

        /// <summary>
        /// 🔴 <b>THE PREMISE.</b> <c>L/2</c> is the transom only because every hull rig lofts its
        /// stations about the ORIGIN — <c>y = −L/2 + u·L</c>, so <c>u = 0</c> is exactly half a hull
        /// astern. If a rig ever moves its origin, every offset derived from L/2 becomes wrong
        /// silently, so the premise is checked before the numbers are.
        /// </summary>
        [Test]
        public void EveryHullRig_LoftsHerStationsAboutTheOrigin_SoHalfHerLengthIsTheTransom()
        {
            var seen = new HashSet<string>();
            var failures = new StringBuilder();
            foreach (var hull in AllHulls())
            {
                if (!seen.Add(hull.Rig)) continue;
                string path = Path.Combine(RigRoot, hull.Rig);
                Assert.IsTrue(File.Exists(path), $"{hull.Rig} is missing — {hull.Def} has no rig.");
                string src = File.ReadAllText(path);
                if (hull.Def == "MotorYacht84IsoHullMesh")
                {
                    // Her loft is offset and raked: the waterline transom is not L/2.
                    float stern = MotorYachtSternAtDwl(src);
                    var length = Regex.Match(src, hull.Pattern);
                    Assert.IsTrue(length.Success);
                    Assert.Greater(stern, 0f);
                    Assert.Less(stern, float.Parse(length.Groups[1].Value, CultureInfo.InvariantCulture) / 2f);
                    continue;
                }
                // y : -L/2 + u*L   ·   y : (-0.5 + u) * B.L   ·   yOf = (u) => -L/2 + u*L
                bool amidships = Regex.IsMatch(
                    src, @"y\s*(?::|Of\s*=\s*\(u\)\s*=>)\s*\(?\s*-\s*(?:0\.5|[A-Za-z0-9_.]+\s*/\s*2)");
                // y : -HALF + u*L with HALF = L/2 (the lease scow's spelling of the same law).
                amidships |= Regex.IsMatch(src, @"\bHALF\s*=\s*L\s*/\s*2\b") &&
                             Regex.IsMatch(src, @"y\s*:\s*-\s*HALF\s*\+\s*u\s*\*\s*L\b");
                if (hull.Rig == "expeditionYacht120IsoRig.js" || hull.Rig == "sportFisherIsoRig2.js")
                {
                    // Both loft from yT = -L/2 to yB = L/2 through their published station law.
                    amidships = Regex.IsMatch(src, @"yT\s*=\s*-L\s*/\s*2,\s*yB\s*=\s*L\s*/\s*2") &&
                        Regex.IsMatch(src, @"yS\s*=\s*(?:\(s\)\s*=>\s*)?yT\s*\+\s*s\s*\*\s*\(yB\s*-\s*yT\)");
                }

                if (hull.Def == "YachtTenderIsoHullMesh")
                {
                    var ends = Regex.Match(src, @"yT\s*=\s*(-[0-9.]+),\s*yBow\s*=\s*([0-9.]+)");
                    amidships = ends.Success && Mathf.Abs(float.Parse(ends.Groups[1].Value, CultureInfo.InvariantCulture) +
                        float.Parse(ends.Groups[2].Value, CultureInfo.InvariantCulture)) < 0.001f;
                }
                if (hull.Def == "DeckBargeIsoHullMesh")
                    amidships = src.Contains("Y=LOA/2") && src.Contains("a=-Y+r*1.3, b=Y-r*2");
                if (!amidships)
                    failures.AppendLine(
                        $"  {hull.Rig}: no station law of the form y = -L/2 + u*L. If this rig has " +
                        "moved its origin off amidships, LOA/2 is no longer her transom and " +
                        "WakeSternOffsetMeters has to be measured from the loft instead.");
            }
            Assert.IsEmpty(failures.ToString(), "\n" + failures);
        }

        /// <summary>
        /// Every hull's <c>WakeSternOffsetMeters</c> is exactly half the length her own rig lofts.
        /// The whole fleet is reported in one message rather than failing on the first, because the
        /// interesting thing about a drift like this is always how many hulls share it.
        /// </summary>
        [Test]
        public void EveryHullsSternOffset_IsHalfTheLengthHerOwnRigLofts()
        {
            var report = new StringBuilder();
            var failures = new StringBuilder();
            int checkedHulls = 0;

            foreach (var hull in AllHulls())
            {
                string assetPath = $"{DefRoot}/{hull.Def}.asset";
                var def = AssetDatabase.LoadAssetAtPath<HullMeshDef>(assetPath);
                Assert.IsNotNull(def, $"{assetPath} is missing or is not a HullMeshDef.");

                string src = File.ReadAllText(Path.Combine(RigRoot, hull.Rig));
                Match m = Regex.Match(src, hull.Pattern);
                if (!m.Success)
                {
                    failures.AppendLine($"  {hull.Def}: could not find her loft length in {hull.Rig}.");
                    continue;
                }
                float loft = float.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);

                if (hull.Def == "YachtTenderIsoHullMesh") loft *= -2f; // measured station span, not overall fittings
                float want = loft * 0.5f;
                if (hull.Def == "DeckBargeIsoHullMesh")
                    want -= (1f - def.RestingDraftMeters / 1.48f) * 1.3f; // raked stern at DWL
                if (hull.Def == "MotorYacht84IsoHullMesh") want = MotorYachtSternAtDwl(src);
                Assert.AreEqual(hull.Def == "LobsterCarrierIsoHullMesh" || hull.Def == "MusselBoatIsoHullMesh"
                                || hull.Def == "CapeIslanderIsoHullMesh" || hull.Def == "SailingDinghyIsoHullMesh"
                                || LobsterVariantFleet.All.Any(v => v.Redrawn && hull.Def == v.AssetName + "HullMesh"),
                    def.WakeRequiresGroundMotion, hull.Def);
                checkedHulls++;
                report.AppendLine($"  {hull.Def,-46} rig {loft,7:0.00} m  transom {want,6:0.00} m  " +
                                  $"def {def.WakeSternOffsetMeters,6:0.00} m");
                if (Mathf.Abs(def.WakeSternOffsetMeters - want) > 0.005f)
                    failures.AppendLine(
                        $"  {hull.Def}: sheds her churn {want:0.00} m astern ({hull.Rig} lofts her " +
                        $"at {loft:0.00} m) but the def says {def.WakeSternOffsetMeters:0.00} m — a " +
                        $"root error of {Mathf.Abs(def.WakeSternOffsetMeters - want):0.00} m on every " +
                        "frame she is under way.");
            }

            TestContext.WriteLine(report.ToString());
            Assert.AreEqual(55, checkedHulls, "39 fleet hulls plus the expedition yacht, her tender, the motor yacht 84, the jetski, the lease scow, the sea kayak, the oyster skiff, the canoe, the sailing dinghy, the purse seiner, the rescue lifeboat, the scallop dragger, the harbour tug, the deck barge, the mussel boat and the lobster carrier; this table must cover every mesh.");
            Assert.IsEmpty(failures.ToString(), "\n" + failures);
        }

        static float MotorYachtSternAtDwl(string source)
        {
            using var host = RigScriptHostFactory.Create();
            host.Execute(source);
            return -(float)host.EvaluateNumber("MotorYacht84Iso.loft.transomY(MotorYacht84Iso.DWL)");
        }

        /// <summary>
        /// 🔴 <b>WHAT UNITY LOADS MUST BE WHAT THE FILE SAYS.</b> The offsets are hand-appended text in
        /// a YAML asset, and an append can land somewhere the deserializer never reads — in which case
        /// the field silently keeps its default and every downstream number is quietly wrong while the
        /// file looks right to anyone who opens it.
        ///
        /// <para><b>It has already happened once.</b> PR 11a appended
        /// <c>WakeSternOffsetMeters</c> to the end of three assets whose MonoBehaviour block is LAST in
        /// the file (the mesh comes first in those three). Two got no trailing newline;
        /// <c>SportSkiffIsoHullMesh</c> also got a BLANK LINE before the key — and a blank line ENDS a
        /// block mapping, so Unity dropped the key and loaded 0.00 m while the file plainly read 3.5.
        /// The rig guard above caught the wrong number; this one names why, which is the difference
        /// between "the data is wrong" and "the data never arrived".</para>
        /// </summary>
        [Test]
        public void EveryHullsSternOffset_SurvivesSerialization_TheFileAndTheObjectAgree()
        {
            var failures = new StringBuilder();
            foreach (string guid in AssetDatabase.FindAssets("t:HullMeshDef", new[] { DefRoot }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var def = AssetDatabase.LoadAssetAtPath<HullMeshDef>(path);
                if (def == null) continue;

                string text = File.ReadAllText(path);
                Match m = Regex.Match(text, @"WakeSternOffsetMeters:\s*([0-9.]+)");
                if (!m.Success)
                {
                    failures.AppendLine($"  {Path.GetFileName(path)}: the key is not in the file at all.");
                    continue;
                }
                float onDisk = float.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
                if (Mathf.Abs(onDisk - def.WakeSternOffsetMeters) > 1e-4f)
                    failures.AppendLine(
                        $"  {Path.GetFileName(path)}: the file says {onDisk:0.00} m but the loaded " +
                        $"object says {def.WakeSternOffsetMeters:0.00} m — the append did not reach " +
                        "the deserializer. Check for a blank line before the key (it ends the block " +
                        "mapping) or a missing trailing newline.");

                // The two shapes that caused it, caught BEFORE they cost a wrong number.
                string[] lines = text.Replace("\r\n", "\n").Split('\n');
                int at = System.Array.FindIndex(lines, l => l.Contains("WakeSternOffsetMeters"));
                if (at > 0 && lines[at - 1].Trim().Length == 0)
                    failures.AppendLine(
                        $"  {Path.GetFileName(path)}: a BLANK LINE sits immediately before " +
                        "WakeSternOffsetMeters, which ends the YAML mapping and drops the key.");
                if (!text.EndsWith("\n"))
                    failures.AppendLine(
                        $"  {Path.GetFileName(path)}: the file does not end with a newline, which is " +
                        "what makes the next hand-append land on the same line or after a blank one.");
            }
            Assert.IsEmpty(failures.ToString(), "\n" + failures);
        }

        /// <summary>Nothing in <c>HullMeshes</c> may sit outside the table above — a hull added
        /// without a rig mapping would keep whatever offset somebody typed, unchecked.</summary>
        [Test]
        public void NoHullDef_EscapesTheRigCheck()
        {
            var mapped = new HashSet<string>();
            foreach (var hull in AllHulls()) mapped.Add(hull.Def);

            var stray = new StringBuilder();
            foreach (string guid in AssetDatabase.FindAssets("t:HullMeshDef", new[] { DefRoot }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string name = Path.GetFileNameWithoutExtension(path);
                if (!mapped.Contains(name))
                    stray.AppendLine($"  {name} has no rig mapped, so her stern offset is unchecked.");
            }
            Assert.IsEmpty(stray.ToString(), "\n" + stray);
        }
    }
}
