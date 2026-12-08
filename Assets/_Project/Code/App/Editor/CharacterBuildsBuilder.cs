#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.Core;
using HiddenHarbours.World;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>Gives the cast bodies.</b> Two jobs, in order:
    ///
    /// <list type="number">
    ///   <item>One <see cref="CharacterBuildDef"/> per baked preset, wired to that preset's
    ///   <see cref="CharacterVisualDef"/> — so the world layer asks an NpcDef who it is and never
    ///   holds an art path (rule 2).</item>
    ///   <item>The default CAST MAPPING onto the <see cref="NpcDef"/> assets: who wears which build.</item>
    /// </list>
    ///
    /// <para><b>The mapping lives HERE, in one table, and that is on purpose.</b> It could have lived
    /// on the NpcDef assets alone, but then "who is the storekeeper" would be spread across nine YAML
    /// files and the owner's veto would be nine edits. One table, one re-run, one line in the PR body
    /// for the owner to argue with. ⚠️ Consequently a hand edit to <c>NpcDef.Build</c> in the
    /// inspector is OVERWRITTEN by the next run — change the table, not the asset.</para>
    ///
    /// <para><b>Why the assignments are what they are:</b> the rig's cast is nine bodies and the
    /// island's cast is eight people, but they do not line up by sex — the rig has three grown men
    /// (skipper · deckboss · hand) and the world has four. Basil and Hector therefore share the
    /// <c>skipper</c> body; Basil wears it in his own outfit (<c>basil</c>, owner 2026-11-25), Hector
    /// in the skipper's oilskins. The two child
    /// builds (<c>boy</c> · <c>girl</c>) go unworn: there are no children in the M1 cast yet, and
    /// inventing one to use a preset would be content the roadmap has not asked for.</para>
    /// </summary>
    public static class CharacterBuildsBuilder
    {
        const string MenuPath = "Hidden Harbours/Art/Import (after a new drop)/Build Character Builds + Cast Mapping";
        const string BuildsFolder = "Assets/_Project/Data/Characters/Builds";
        const string VisualsFolder = "Assets/_Project/Data/Characters";
        const string DataNpcs = "Assets/_Project/Data/NPCs";

        /// <summary>One baked preset → one build asset. Mirrors the bake menu's cast, and the player's
        /// own body: <c>char_build.fisher</c> is the builder's default (character PR 2b, ADR 0051),
        /// worn by nobody in the cast mapping below.</summary>
        public static readonly (string preset, string stem)[] Presets =
        {
            ("fisher", "Fisher"),
            ("ginny", "Ginny"), ("skipper", "Skipper"), ("nan", "Nan"),
            ("deckboss", "DeckBoss"), ("packer", "Packer"), ("cutter", "Cutter"),
            ("hand", "Hand"), ("boy", "Boy"), ("girl", "Girl"),

            // A cast member's own outfit over a preset's body (CharacterOutfits): its own skin, its
            // own visual def, its own build.
            ("basil", "Basil"),
            ("hubert", "Hubert"),
        };

        /// <summary>
        /// <b>THE CAST MAPPING — the owner's to veto.</b> Which of the island's people wears which of
        /// the rig's bodies, and the one-line reason. Matched on role and bearing, not on names:
        /// what makes a schoolhouse read as a schoolhouse is a woman in a shawl standing at it, and
        /// what makes a wharf read as a working wharf is an old man in oilskins watching the water.
        /// </summary>
        public static readonly (string npcAsset, string preset, string why)[] CastMapping =
        {
            ("AuntGinny", "aunt_ginny",
             "the rig's own preset is named for her — she is why the cast has a face at all. Her own outfit " +
             "(aunt_ginny): the same rust, moss and navy hood, the bib overalls cut as a pinafore"),

            ("RoseMacIsaac", "rose_macisaac",
             "the young neighbour on the green — the first face you meet, and someone who plainly works " +
             "for a living. Her own outfit (rose_macisaac): a wine pinafore over a cream blouse"),

            ("MargueriteLeBlanc", "marguerite_leblanc",
             "the storekeeper: a grown woman in an apron and a kerchief, dressed to stand behind a " +
             "counter all day. Her own outfit (marguerite_leblanc): a white apron over a plum long " +
             "skirt and a cream blouse, an oat kerchief"),

            ("EileenDoiron", "eileen_doiron",
             "the schoolteacher — the one woman in the cast NOT dressed for the wet, in a skirt and " +
             "shawl. A one-room school reads as a school the moment she is at its door. Her own outfit " +
             "(eileen_doiron): a moss skirt, a white blouse and a navy beret"),

            ("JuniorPoirier", "junior_poirier",
             "Junior digs clams, so he wears what a clam digger coming up off the flats wears. His own " +
             "outfit (junior_poirier): khaki chest waders, a red shirt and a charcoal toque"),

            ("BasilSamson", "basil",
             "up the wharf with a rod, in a cream knit jumper, charcoal trousers and a navy peaked " +
             "cap over the skipper's body (owner, 2026-11-25: outfit A). Ashore by choice, so dressed " +
             "for the wharf, not the wet"),

            ("WendellArsenault", "wendell_arsenault",
             "the fish buyer at his truck, the one person on the wharf not dressed to get wet because he " +
             "never leaves it. His own outfit (wendell_arsenault): a charcoal pea jacket and a rust flat cap"),

            ("HectorBernard", "hector_bernard",
             "the old boat-yard man among his tired outboards. His own outfit (hector_bernard): olive " +
             "drab oilskins (a cast-only ramp), a cream collar and a charcoal flat cap. Basil wears " +
             "the same body in his own clothes (the basil outfit), so the two no longer read as one man"),

            ("HubertGaudet", "hubert",
             "the tavern keeper: the skipper's elder body, salt-grey crop and full beard, in a white " +
             "shirt and a canvas bar apron, bareheaded (the hubert outfit), dressed to stand behind a " +
             "counter until midnight. The third man on the skipper's body: Hector wears the flat cap " +
             "and drab oilskins, Basil the navy cap and cream jumper, Hubert no hat at all"),

            ("ClaudetteBoudreau", "claudette_boudreau",
             "the mainland storekeeper. She shares the packer body with Marguerite, and her own outfit " +
             "(claudette_boudreau) tells them apart: a moss vest over a skirt and a white blouse, " +
             "bareheaded, where Marguerite wears her apron, long skirt and kerchief"),
        };

        [MenuItem(MenuPath, priority = 233)]
        public static void Build()
        {
            EnsureFolder(BuildsFolder);

            // ---- 1. a build per baked preset ---------------------------------------------------
            var builds = new Dictionary<string, CharacterBuildDef>(StringComparer.Ordinal);
            int bodied = 0;
            foreach (var (preset, stem) in Presets)
            {
                var def = BuildOne(preset, stem);
                builds[preset] = def;
                if (def.HasBakedBody) bodied++;
            }

            // ---- 1b. a villager's own outfit wears the villager's own build ----------------------
            // An outfit that is not in Presets is a villager's (CharacterOutfits, the villager-outfits kit). Its
            // build already exists under its own id in VillagerBuilds, written by the kit; it is found here, never
            // created, so no id is made twice and none is reused.
            foreach (var (preset, build) in VillagerOutfitBuilds())
                builds[preset] = build;

            // ---- 2. the cast mapping -------------------------------------------------------------
            var wore = new List<string>();
            var missing = new List<string>();
            foreach (var (npcAsset, preset, _) in CastMapping)
            {
                var npc = AssetDatabase.LoadAssetAtPath<NpcDef>($"{DataNpcs}/{npcAsset}.asset");
                if (npc == null) { missing.Add(npcAsset); continue; }

                if (!builds.TryGetValue(preset, out var build))
                    throw new InvalidOperationException(
                        $"The cast mapping sends '{npcAsset}' to preset '{preset}', which is not in " +
                        $"Presets. Known: {string.Join(", ", Presets.Select(p => p.preset))}. A " +
                        "mapping to a body that does not exist would leave that person invisible.");

                npc.Build = build;
                EditorUtility.SetDirty(npc);
                wore.Add($"{npc.DisplayName} → {preset}");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[CharacterBuildsBuilder] {Presets.Length} builds in {BuildsFolder} " +
                      $"({bodied} with baked sheets behind them). Dressed {wore.Count}/" +
                      $"{CastMapping.Length}: {string.Join(" · ", wore)}. " +
                      "Commit the build assets AND the NpcDef assets they were written onto.");

            if (missing.Count > 0)
                Debug.LogWarning(
                    $"[CharacterBuildsBuilder] No NpcDef for {string.Join(", ", missing)} under " +
                    $"{DataNpcs} — those people keep whatever drew them before. That is the safe " +
                    "outcome, not a silent one: a build wired onto nothing would place an invisible " +
                    "person.");

            if (bodied < Presets.Length)
                Debug.LogWarning(
                    $"[CharacterBuildsBuilder] {Presets.Length - bodied} build(s) have no sheets yet. " +
                    "Run Hidden Harbours ▸ Art ▸ Bake Character Sheets — the cast, then ▸ Import " +
                    "(after a new drop) ▸ Build Character Visual Defs, then re-run this.");
        }

        /// <summary>The villagers' builds folder: one build per villager, written by the villager-outfits kit.</summary>
        public const string VillagerBuildsFolder = "Assets/_Project/Data/Characters/VillagerBuilds";

        /// <summary>Every outfit of <see cref="Tools.RigBaking.CharacterOutfits"/> that is not one of
        /// <see cref="Presets"/>, paired with the villager build that wears it
        /// (<c>VillagerBuilds/&lt;Stem&gt;Build.asset</c>, id <c>char_build.&lt;key&gt;</c>, Preset the outfit key).
        /// Throws on a missing or mismatched build rather than making one.</summary>
        public static IEnumerable<(string preset, CharacterBuildDef build)> VillagerOutfitBuilds()
        {
            var core = new HashSet<string>(Presets.Select(p => p.preset), StringComparer.Ordinal);
            foreach (var outfit in Tools.RigBaking.CharacterOutfits.All)
            {
                if (core.Contains(outfit.Key)) continue;
                string path = $"{VillagerBuildsFolder}/{outfit.Stem}Build.asset";
                var build = AssetDatabase.LoadAssetAtPath<CharacterBuildDef>(path);
                if (build == null)
                    throw new InvalidOperationException(
                        $"Outfit '{outfit.Key}' is a villager's, and there is no build at {path}. The villager-outfits " +
                        "kit writes it (docs/art/rigs/villager-outfits-kit/data.cjs); this builder never makes one.");
                if (build.Id != $"char_build.{outfit.Key}")
                    throw new InvalidOperationException($"{path} has id '{build.Id}', not 'char_build.{outfit.Key}'.");
                yield return (outfit.Key, build);
            }
        }

        static CharacterBuildDef BuildOne(string preset, string stem)
        {
            string path = $"{BuildsFolder}/{stem}Build.asset";
            var def = AssetDatabase.LoadAssetAtPath<CharacterBuildDef>(path);
            bool created = def == null;
            if (created) def = ScriptableObject.CreateInstance<CharacterBuildDef>();

            def.Id = $"char_build.{preset}";
            def.Preset = preset;
            def.Visual = AssetDatabase.LoadAssetAtPath<CharacterVisualDef>(
                $"{VisualsFolder}/{CharacterVisualLibraryBuilder.CastAssetName(stem)}.asset");

            // Colour is left EMPTY on every generated build, and that is the correct default rather
            // than an omission: an empty key means "the preset's own", so each of these reads exactly
            // as the art director drew them. The colour fields exist for the wardrobe and the
            // creator to write into — a recolour is a runtime ramp swap, which is the whole point of
            // ADR 0029's split.

            if (created) AssetDatabase.CreateAsset(def, path);
            else EditorUtility.SetDirty(def);
            return def;
        }

        /// <summary>
        /// Headless entry for <c>-executeMethod</c>: the full character data chain in dependency
        /// order — ramps, visual defs, then builds + the mapping (which needs the defs to point at).
        ///
        /// <para>⚠️ Stops short of the SCENE builders, which must run in a real editor.</para>
        /// </summary>
        public static void BuildCharacterDataFromCommandLine()
        {
            try
            {
                CharacterRampsBuilder.Build();
                CharacterVisualLibraryBuilder.Build();
                Build();
                AssetDatabase.SaveAssets();
                EditorApplication.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[CharacterBuildsBuilder] headless character data build failed: {ex}");
                EditorApplication.Exit(1);
            }
        }

        static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = System.IO.Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(folder));
        }
    }
}
#endif
