using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace HiddenHarbours.Tools.RigBaking
{
    /// <summary>
    /// One of Claude Design's character rig kits, as the v9 reader reads it: rig 9 (9.2, under
    /// <c>character/rig9/</c>) or rig 10 (10.3, under <c>character/rig10/</c>: 10.2 landed by the rig 10
    /// intake on 2026-10-02, 10.3 over it on 2026-10-03). Rig 10 keeps rig 9's API (skeleton, bindMesh,
    /// clip, shadingContract, BLINK, LOOK, render) and adds four fields to its faces, so one reader reads
    /// both and this names what differs: the files, the global, the revision, the table of presets the
    /// game bakes, whether the face is drawn as point marks, and whether the rig exports the numbers its
    /// paint and its gates use.
    ///
    /// <para>A script host holds ONE kit: <see cref="CharacterSkinExtractor.Load9(IRigScriptHost, CharacterRigKit)"/>
    /// installs it and every reader asks the host which (<see cref="CharacterSkinExtractor.KitOf"/>).
    /// A host nobody loaded reads as rig 9, as before rig 10 existed.</para>
    /// </summary>
    public sealed class CharacterRigKit
    {
        /// <summary>Rig 9.2: the kit the cast is baked from until the rig 10 intake's Phase B
        /// (<see cref="CharacterSkinAssetBaker.LiveRig"/>). Its folder stays as 9.2's record.</summary>
        public static readonly CharacterRigKit Rig9 = new CharacterRigKit(
            CharacterSkinExtractor.V9CatalogKey, CharacterSkinExtractor.V9RigName,
            CharacterSkinExtractor.V9Revision, CharacterSkinExtractor.V9Pass, "v9", "CAST", faceMarks: false,
            exportsNumbers: false);

        /// <summary>Rig 10.3. Its <c>CAST</c> is the ten presets and the twenty NPCs; the game bakes
        /// <c>CAST10</c> alone (owner, 10-01: the twenty NPCs come with the wardrobe). Since 10.3 it
        /// exports <c>TOL</c>, <c>DITHER</c>, <c>INK</c> and <c>AIM</c> (<see cref="ExportsNumbers"/>).</summary>
        public static readonly CharacterRigKit Rig10 = new CharacterRigKit(
            "characterRig10", "characterIsoRig10", "10.3", 10, "v10", "CAST10", faceMarks: true,
            exportsNumbers: true, clipAddOns: new[] { CharacterClipAddOn.Stow10 });

        /// <summary>Rig 11.0: the next-iteration proposal (2026-11-11), a copy of rig 10.3 with a key
        /// that leans left, a larger head and hands and a higher tone gain. It is no one's live rig:
        /// <see cref="CharacterSkinAssetBaker.BakeVariant"/> bakes named presets from it into their own
        /// folder under their own ids, beside the shipped skins, and nothing in the game reads them.
        /// Same API and exports as rig 10, so the same reader reads it.</summary>
        public static readonly CharacterRigKit Rig11 = new CharacterRigKit(
            "characterRig11", "characterIsoRig11", "11.0", 11, "v11", "CAST10", faceMarks: true,
            exportsNumbers: true);

        /// <summary>Rig 12.4 (the character rig 12 intake, 2026-12-08): rig 10.3 with head size and stance as
        /// person data beside the twenty build fields (<c>PERSON_FIELDS</c>; the saved character is still
        /// the twenty), a child's proportions by rule, six new clips, and the two darkest skins lifted by ramp.
        /// Same API and exports as rig 10, so the same reader reads it, with two additions: its copy of the
        /// stow add-on, and the person row each preset bakes with (<see cref="PersonRowsFile"/>,
        /// <see cref="CharacterPersonRows"/>). No one's live rig yet: <see cref="CharacterSkinAssetBaker.BakeVariant"/>
        /// bakes named presets from it beside the shipped skins.</summary>
        public static readonly CharacterRigKit Rig12 = new CharacterRigKit(
            "characterRig12", "characterIsoRig12", "12.4", 12, "v12", "CAST10", faceMarks: true,
            exportsNumbers: true, clipAddOns: new[] { CharacterClipAddOn.Stow12 },
            personRowsFile: "builds/presets.json",
            // 12.4's idleCap shows eyes 'down' while the hand tugs the cap (poses, idleCap) and the face has
            // no eyes.down group, so the rig's own render draws no eyes on those frames and the bake would
            // refuse the clip. Until the art adds the state or changes the clip, the bake reads it as
            // half-lidded, the nearest state the face has. Pinned by CharacterRig12KitTests.
            faceStandIns: new Dictionary<string, string> { { "eyes.down", "eyes.half" } });

        /// <summary>Every kit the reader knows, oldest first.</summary>
        public static readonly CharacterRigKit[] All = { Rig9, Rig10, Rig11, Rig12 };

        /// <summary>The kit whose body script is <paramref name="scriptPath"/> (repo-relative, as a
        /// skin def records it), or null when no kit's is.</summary>
        public static CharacterRigKit ForScriptPath(string scriptPath)
        {
            foreach (CharacterRigKit kit in All)
                if (string.Equals(kit.ScriptPath, scriptPath, StringComparison.Ordinal)) return kit;
            return null;
        }

        /// <summary>The <see cref="RigCatalog"/> key of the rig's body script.</summary>
        public readonly string CatalogKey;

        /// <summary>What the rig says it is (<c>G.rig</c>).</summary>
        public readonly string RigName;

        /// <summary>The revision the reader is written for (<c>G.revision</c>).</summary>
        public readonly string Revision;

        /// <summary>The rig's pass (<c>G.pass</c>).</summary>
        public readonly int Pass;

        /// <summary>The tag in the kit's build and options file names (<c>builds/fisher.v9.json</c>).</summary>
        public readonly string FileTag;

        /// <summary>The rig's table of the presets the game bakes: <c>CAST</c> for rig 9, whose cast
        /// is the ten; <c>CAST10</c> for rig 10, whose <c>CAST</c> adds the twenty NPCs.</summary>
        public readonly string PresetTable;

        /// <summary>True when the rig draws its face as point marks and lights its smooth parts on
        /// their own normals: rig 10's paint, whose bind faces carry <c>pt</c>, <c>az</c>, <c>oh</c>
        /// and <c>sn</c> and no <c>minT</c>.</summary>
        public readonly bool FaceMarks;

        /// <summary>True when the rig exports the numbers its paint and its gates use, so the bake reads
        /// each there and copies none: rig 10 since 10.3 (<c>TOL</c>, which its paint reads its
        /// tolerances from; <c>DITHER</c>; <c>INK</c> with <c>INK_ROLES</c> and <c>EYE_WHITE</c>;
        /// <c>AIM</c>). Rig 9.2 exports none: its tolerances are read off its paint's own literals and
        /// its dither is the canonical matrix. Such a kit writes every number through the rig's own
        /// <c>R7</c> (7 decimals), and the sidecar check prints the rig's sidecars through it too.</summary>
        public readonly bool ExportsNumbers;

        /// <summary>The clip add-ons the skin bake loads between the rig and its pose library, in order
        /// (<see cref="CharacterClipAddOn"/>). Never empty-null; empty for a kit with none. Only the skin
        /// bake and the guards that replay it load them (<see cref="CharacterSkinExtractor.Load9ForSkins"/>):
        /// the rig's own checks and exports are read on the rig alone.</summary>
        public readonly CharacterClipAddOn[] ClipAddOns;

        /// <summary>The kit's table of the person row each preset bakes with (head size and stance: person
        /// data, never build fields), kit-relative; null for a kit with no person data (rigs 9 to 11). Rig 12's
        /// is <c>builds/presets.json</c>, whose <c>builds.&lt;preset&gt;.person</c> is the row its own sidecars
        /// were written from. Installed into a host's copy of the rig by <see cref="CharacterPersonRows"/>.</summary>
        public readonly string PersonRowsFile;

        /// <summary>True when the kit carries person data beside its build (<see cref="PersonRowsFile"/>).</summary>
        public bool HasPersonRows => PersonRowsFile != null;

        /// <summary>Face states the kit's clips show that its face has no group for, each read as a named
        /// state it does have (<c>"eyes.down"</c> to <c>"eyes.half"</c>). Empty for every kit without such an
        /// art defect; an entry is a stand-in until the art fixes the clip or adds the state, never a design
        /// choice, and the kit's tests pin that the source is still missing and the target present.</summary>
        public readonly IReadOnlyDictionary<string, string> FaceStandIns;

        CharacterRigKit(string catalogKey, string rigName, string revision, int pass, string fileTag,
                        string presetTable, bool faceMarks, bool exportsNumbers,
                        CharacterClipAddOn[] clipAddOns = null, string personRowsFile = null,
                        IReadOnlyDictionary<string, string> faceStandIns = null)
        {
            ClipAddOns = clipAddOns ?? Array.Empty<CharacterClipAddOn>();
            PersonRowsFile = personRowsFile;
            FaceStandIns = faceStandIns ?? new Dictionary<string, string>();
            CatalogKey = catalogKey;
            RigName = rigName;
            Revision = revision;
            Pass = pass;
            FileTag = fileTag;
            PresetTable = presetTable;
            FaceMarks = faceMarks;
            ExportsNumbers = exportsNumbers;
        }

        /// <summary>"rig 9" or "rig 10", for messages.</summary>
        public string Name => "rig " + Pass.ToString(CultureInfo.InvariantCulture);

        /// <summary>"Rig 9" or "Rig 10", for messages that open with it.</summary>
        public string Title => "Rig " + Pass.ToString(CultureInfo.InvariantCulture);

        public RigEntry Entry => RigCatalog.Get(CatalogKey);

        /// <summary>The rig's body script, repo-relative.</summary>
        public string ScriptPath => Entry.ScriptPath;

        /// <summary>The global the rig defines (<c>CharacterIso9</c>, <c>CharacterIso10</c>).</summary>
        public string GlobalName => Entry.GlobalName;

        /// <summary>The pose library, which must run after the body.</summary>
        public string PosesPath => Sidecar("poses");

        /// <summary>The rig's own checks (<c>runChecks</c>), for the guards; never loaded by the bake.</summary>
        public string ChecksPath => Sidecar("checks");

        /// <summary>The folder the kit was landed in, repo-relative: the parent of the folder that
        /// holds the rig script.</summary>
        public string KitFolder =>
            Path.GetDirectoryName(Path.GetDirectoryName(ScriptPath)).Replace('\\', '/');

        public string KitRoot => Path.Combine(RigCatalog.RepoRoot, KitFolder);

        /// <summary>The kit's export of <paramref name="preset"/> (<c>exportBuild</c> under the kit's
        /// header), kit-relative.</summary>
        public string BuildFile(string preset) => $"builds/{preset}.{FileTag}.json";

        /// <summary>The kit's gameplay sidecar of <paramref name="preset"/>, kit-relative.</summary>
        public string GameplayFile(string preset) =>
            $"gameplay/{Path.GetFileNameWithoutExtension(ScriptPath)}.{preset}.gameplay.json";

        /// <summary>The builder's options file, kit-relative.</summary>
        public string OptionsFile => $"data/options.{FileTag}.json";

        /// <summary>The prefix of the mesh names this kit's bake writes (<c>CharSkin9_fisher_bind</c>).</summary>
        public string MeshPrefix => "CharSkin" + Pass.ToString(CultureInfo.InvariantCulture);

        string Sidecar(string part)
        {
            string body = ScriptPath;
            if (!body.EndsWith(".js", StringComparison.Ordinal))
                throw new InvalidOperationException($"{Title}'s body '{body}' is not a .js file.");
            return body.Substring(0, body.Length - 3) + "." + part + ".js";
        }

        public override string ToString() => $"{RigName} {Revision}";
    }
}
