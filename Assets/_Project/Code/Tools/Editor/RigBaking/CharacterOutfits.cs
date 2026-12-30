using System;
using System.Text;

namespace HiddenHarbours.Tools.RigBaking
{
    /// <summary>
    /// <b>A cast member's own clothes over a preset's body</b>: one of the rig's cast builds with its
    /// garment, hat and colours changed, baked into a skin of its own under its own id
    /// (<c>charskin.basil</c>). The rig already draws every garment and hat named here; an outfit is a
    /// choice among the rig's own options, so it needs a bake and no art pass.
    ///
    /// <para><b>The rig's bytes are never touched.</b> The outfit is installed into a script host's
    /// copy of the rig's <c>BUILDS</c> table when the kit loads (<see cref="Install"/>), and only into
    /// that host. The rig's <c>CAST10</c> is left as it ships, so every guard that walks the rig's own
    /// presets walks exactly what it walked before, and the committed skins keep their pins.</para>
    ///
    /// <para><b>An outfit takes its base preset's face, body, proportions and gameplay sidecar.</b> It
    /// changes clothes, not the person: the base's sidecar (blink and look) is the one its bake is
    /// checked against (<see cref="SidecarPresetFor"/>).</para>
    ///
    /// <para><b>Every value is checked against the rig's own OPTIONS</b> before it is installed. The
    /// rig's <c>normBuild</c> answers an unknown value with the fisher's, so a typo here would bake the
    /// player's overalls under Basil's name without a sound.</para>
    /// </summary>
    public static class CharacterOutfits
    {
        /// <summary>One outfit: the key it bakes under, the preset whose body it wears, and the
        /// fields it changes (the rig's own field names and option values).</summary>
        public sealed class Outfit
        {
            public readonly CharacterRigKit Kit;
            public readonly string Key;
            public readonly string Stem;
            public readonly string BasePreset;
            public readonly string BaseStem;
            public readonly string Label;
            public readonly (string field, string value)[] Changes;

            public Outfit(CharacterRigKit kit, string key, string stem, string basePreset, string baseStem,
                          string label, params (string field, string value)[] changes)
            {
                Kit = kit; Key = key; Stem = stem; BasePreset = basePreset; BaseStem = baseStem;
                Label = label; Changes = changes;
            }

            /// <summary>True when this outfit is never sat at a tiller (<see cref="KeptOffTheTillerKeys"/>).</summary>
            public bool KeptOffTheTiller => Array.IndexOf(KeptOffTheTillerKeys, Key) >= 0;

            /// <summary>True when this outfit is never sat at the oars (<see cref="KeptOffTheOarsKeys"/>).</summary>
            public bool KeptOffTheOars => Array.IndexOf(KeptOffTheOarsKeys, Key) >= 0;
        }

        /// <summary>
        /// The outfits whose coat or life vest the tiller arm passes through even after the seat's girth slide
        /// (2026-12-08: the slide is capped at 6 cm, TillerStationConfig.GirthSlideMaxMeters, and these still clip
        /// at the cap on the dory or the punts). Their skins are baked <c>KeptOffTheTiller</c>: at a tiller hull's
        /// helm the figure stands at the standing helm instead of sitting with the tiller inside it. The base
        /// presets are never here: every body the creator offers sits at the tiller.
        /// </summary>
        public static readonly string[] KeptOffTheTillerKeys =
            { "angus_gillis", "rene_chiasson", "wendell_arsenault", "celeste_bernard" };

        /// <summary>
        /// The outfits whose resting arms the oars' seat cannot keep clear of their own clothes (2026-12-08:
        /// Claudette Boudreau's vest, facing aft with the oars let go). Baked <c>KeptOffTheOars</c>: aboard a rowed
        /// hull the figure stands braced instead.
        /// </summary>
        public static readonly string[] KeptOffTheOarsKeys = { "claudette_boudreau" };

        /// <summary>
        /// The outfits the game bakes. Owner, 2026-11-25: Basil wears outfit A, a cream knit jumper,
        /// charcoal trousers and a navy peaked cap, over the skipper's body. Hector keeps the skipper's
        /// oilskins. In the rig's terms a sweater's jumper is its <c>shirt</c> colour and its trousers
        /// are its <c>outfit</c> colour; the captain's cap is white unless <c>hatCol</c> says otherwise.
        /// </summary>
        public static readonly Outfit[] All =
        {
            new Outfit(CharacterRigKit.Rig10, "basil", "Basil", "skipper", "Skipper", "Basil",
                       ("garment", "sweater"), ("shirt", "cream"), ("outfit", "char"),
                       ("hat", "captain"), ("hatCol", "navy")),
            // Hubert Gaudet, who keeps The Dory & Lantern (2026-12-03): the skipper's elder body, salt hair and
            // full beard (an outfit changes the clothes, never the person) in a white shirt and a canvas bar
            // apron, bareheaded. Round 6: not the deck boss's, which made him Wendell bareheaded at game
            // distance; the hat off is what tells him from Hector (sou'wester) and Basil (navy cap).
            new Outfit(CharacterRigKit.Rig10, "hubert", "Hubert", "skipper", "Skipper", "Hubert",
                       ("garment", "apron"), ("shirt", "white"), ("outfit", "char"), ("hat", "none")),

            // The villagers' own outfits (villager-outfits kit: docs/art/rigs/villager-outfits-kit, its owed
            // entries file is generated from outfits.json). Clothes only: a hair or trim colour the design gives a
            // villager is the base's in the bake and is painted over the figure from the villager's build at run
            // time (CastFigureColours). Their builds are the villagers' own (Data/Characters/VillagerBuilds), not
            // CharacterBuildsBuilder's.
            // #1 Aunt Ginny
            new Outfit(CharacterRigKit.Rig10, "aunt_ginny", "AuntGinny", "ginny", "Ginny", "Aunt Ginny",
                       ("garment", "pinafore")),
            // #3 Hector Bernard
            new Outfit(CharacterRigKit.Rig10, "hector_bernard", "HectorBernard", "skipper", "Skipper", "Hector Bernard",
                       ("hat", "flatcap"), ("outfit", "drab"), ("shirt", "cream"), ("hatCol", "char")),
            // #6 Rose MacIsaac
            new Outfit(CharacterRigKit.Rig10, "rose_macisaac", "RoseMacIsaac", "cutter", "Cutter", "Rose MacIsaac",
                       ("garment", "pinafore"), ("outfit", "wine"), ("shirt", "cream")),
            // #7 Marguerite LeBlanc (from the build at run time: apronCol white)
            new Outfit(CharacterRigKit.Rig10, "marguerite_leblanc", "MargueriteLeBlanc", "packer", "Packer", "Marguerite LeBlanc",
                       ("bottom", "longskirt"), ("outfit", "plum"), ("shirt", "cream"), ("hatCol", "oat")),
            // #8 Eileen Doiron
            new Outfit(CharacterRigKit.Rig10, "eileen_doiron", "EileenDoiron", "nan", "Nan", "Eileen Doiron",
                       ("hat", "beret"), ("outfit", "moss"), ("shirt", "white"), ("hatCol", "navy")),
            // #9 Junior Poirier
            new Outfit(CharacterRigKit.Rig10, "junior_poirier", "JuniorPoirier", "hand", "Hand", "Junior Poirier",
                       ("garment", "waders"), ("hat", "watchcap"), ("outfit", "khaki"), ("shirt", "red"), ("hatCol", "char")),
            // #10 Monique Landry
            new Outfit(CharacterRigKit.Rig10, "monique_landry", "MoniqueLandry", "cutter", "Cutter", "Monique Landry",
                       ("garment", "oilskins"), ("hat", "watchcap"), ("outfit", "orange"), ("shirt", "navy"), ("hatCol", "teal")),
            // #11 Angus Gillis (from the build at run time: apronCol yellow, hair ginger)
            new Outfit(CharacterRigKit.Rig10, "angus_gillis", "AngusGillis", "fisher", "Fisher", "Angus Gillis",
                       ("garment", "lifevest"), ("hat", "watchcap"), ("outfit", "denim"), ("shirt", "slate"), ("hatCol", "rust")),
            // #12 Theresa Gillis
            new Outfit(CharacterRigKit.Rig10, "theresa_gillis", "TheresaGillis", "packer", "Packer", "Theresa Gillis",
                       ("garment", "coveralls"), ("outfit", "sky"), ("hatCol", "white")),
            // #13 Dougie MacNeil (from the build at run time: apronCol orange)
            new Outfit(CharacterRigKit.Rig10, "dougie_macneil", "DougieMacNeil", "hand", "Hand", "Dougie MacNeil",
                       ("garment", "apron"), ("outfit", "char"), ("shirt", "red"), ("hatCol", "teal")),
            // #14 Rene Chiasson (from the build at run time: apronCol red)
            new Outfit(CharacterRigKit.Rig10, "rene_chiasson", "ReneChiasson", "deckboss", "DeckBoss", "Rene Chiasson",
                       ("garment", "breton"), ("shirt", "cream")),
            // #15 Paul Landry (2026-12-19, St Peters families Q7: moved from the elder skipper body to the adult deck
            // boss body; the deck boss already wears a flat cap, so the cap is no longer a change)
            new Outfit(CharacterRigKit.Rig10, "paul_landry", "PaulLandry", "deckboss", "DeckBoss", "Paul Landry",
                       ("garment", "workshirt"), ("outfit", "khaki"), ("shirt", "sky"), ("hatCol", "oat")),
            // #16 Alban Doucet (from the build at run time: apronCol red, hair salt)
            new Outfit(CharacterRigKit.Rig10, "alban_doucet", "AlbanDoucet", "fisher", "Fisher", "Alban Doucet",
                       ("garment", "greatcoat"), ("hat", "watchcap"), ("outfit", "navy"), ("hatCol", "black")),
            // #17 Odile Marchand
            new Outfit(CharacterRigKit.Rig10, "odile_marchand", "OdileMarchand", "packer", "Packer", "Odile Marchand",
                       ("garment", "cardigan"), ("bottom", "longskirt"), ("hat", "sunhat"), ("outfit", "teal"), ("shirt", "cream"), ("hatCol", "straw")),
            // #19 Wendell Arsenault
            new Outfit(CharacterRigKit.Rig10, "wendell_arsenault", "WendellArsenault", "deckboss", "DeckBoss", "Wendell Arsenault",
                       ("garment", "peacoat"), ("outfit", "char"), ("shirt", "white"), ("hatCol", "rust")),
            // #20 Claudette Boudreau
            new Outfit(CharacterRigKit.Rig10, "claudette_boudreau", "ClaudetteBoudreau", "packer", "Packer", "Claudette Boudreau",
                       ("garment", "vest"), ("bottom", "skirt"), ("hat", "none"), ("outfit", "moss")),
            // #21 Lionel Cormier (from the build at run time: hair brown)
            new Outfit(CharacterRigKit.Rig10, "lionel_cormier", "LionelCormier", "fisher", "Fisher", "Lionel Cormier",
                       ("garment", "coveralls"), ("hat", "ballcap"), ("outfit", "slate"), ("hatCol", "rust")),
            // #22 Bernadette Pitre
            new Outfit(CharacterRigKit.Rig10, "bernadette_pitre", "BernadettePitre", "cutter", "Cutter", "Bernadette Pitre",
                       ("garment", "longsleeve"), ("hat", "bucket"), ("outfit", "denim"), ("hatCol", "navy")),
            // #23 Leo Arsenault
            new Outfit(CharacterRigKit.Rig10, "leo_arsenault", "LeoArsenault", "skipper", "Skipper", "Leo Arsenault",
                       ("hat", "ballcap"), ("outfit", "navy"), ("shirt", "red"), ("hatCol", "rust")),
            // #24 Armand Chiasson
            new Outfit(CharacterRigKit.Rig10, "armand_chiasson", "ArmandChiasson", "skipper", "Skipper", "Armand Chiasson",
                       ("garment", "sweater"), ("outfit", "char"), ("shirt", "ochre"), ("hatCol", "char")),
            // #25 Yvette Doiron
            new Outfit(CharacterRigKit.Rig10, "yvette_doiron", "YvetteDoiron", "cutter", "Cutter", "Yvette Doiron",
                       ("garment", "overalls"), ("hat", "watchcap"), ("outfit", "wine"), ("shirt", "red"), ("hatCol", "navy")),
            // #26 Marie Gallant
            new Outfit(CharacterRigKit.Rig10, "marie_gallant", "MarieGallant", "packer", "Packer", "Marie Gallant",
                       ("garment", "oilskins"), ("hat", "bucket"), ("outfit", "teal"), ("hatCol", "char")),
            // #27 Celeste Bernard (from the build at run time: apronCol red)
            new Outfit(CharacterRigKit.Rig10, "celeste_bernard", "CelesteBernard", "packer", "Packer", "Celeste Bernard",
                       ("garment", "lifevest"), ("bottom", "shorts"), ("hat", "sunhat"), ("outfit", "khaki"), ("hatCol", "straw")),
            // #28 Alma Boudreau
            new Outfit(CharacterRigKit.Rig10, "alma_boudreau", "AlmaBoudreau", "nan", "Nan", "Alma Boudreau",
                       ("garment", "sweater"), ("bottom", "longskirt"), ("outfit", "char"), ("shirt", "red"), ("hatCol", "navy")),
            // #29 Ross MacDonald
            new Outfit(CharacterRigKit.Rig10, "ross_macdonald", "RossMacDonald", "hand", "Hand", "Ross MacDonald",
                       ("garment", "hoodie"), ("outfit", "black"), ("shirt", "moss"), ("hatCol", "oil")),
            // #30 Dan Peters (from the build at run time: hair black)
            new Outfit(CharacterRigKit.Rig10, "dan_peters", "DanPeters", "fisher", "Fisher", "Dan Peters",
                       ("garment", "tee"), ("bottom", "cropped"), ("hat", "bucket"), ("outfit", "slate"), ("shirt", "ochre"), ("hatCol", "oat")),
            // #39 Fernand Comeau (from the build at run time: hair grey)
            new Outfit(CharacterRigKit.Rig10, "fernand_comeau", "FernandComeau", "fisher", "Fisher", "Fernand Comeau",
                       ("garment", "cardigan"), ("hat", "flatcap"), ("outfit", "char"), ("shirt", "sky"), ("hatCol", "navy")),
            // #40 Raymond Poirier
            new Outfit(CharacterRigKit.Rig10, "raymond_poirier", "RaymondPoirier", "deckboss", "DeckBoss", "Raymond Poirier",
                       ("garment", "overalls"), ("hat", "ballcap"), ("outfit", "denim"), ("shirt", "red"), ("hatCol", "teal")),
            // #41 Gisèle Poirier
            new Outfit(CharacterRigKit.Rig10, "gisele_poirier", "GiselePoirier", "packer", "Packer", "Gisèle Poirier",
                       ("garment", "cardigan"), ("bottom", "longskirt"), ("outfit", "moss"), ("shirt", "cream"), ("hatCol", "rust")),
        };

        /// <summary>
        /// The villagers moved to rig 12, a few at a time (batch 1, 2026-12-09: St Peters villagers who stay
        /// ashore, wear no colour the run time paints over their outfit, and stand on a base whose rig 12 build is
        /// rig 10.3's). Each wears its rig 10 outfit unchanged on rig 12's body (<see cref="Rig12Villagers"/>
        /// copies the clothes, it never restates them), baked by <c>CharacterSkinAssetBaker.BakeRig12VillagersCli</c>
        /// into its own skin beside the rig 10 one, which stays in place. Since 12.4's skin fix (<c>LONE_SKIN</c>: no
        /// rule changes a skin facet's tone) every skin face keeps rig 10's tone, which Junior Poirier's bronze needed.
        /// Batch 2 (2026-12-11), the same rules: the St Peters people met in the first week who were still on rig 10
        /// and who stay ashore (Hubert behind the tavern bar, Basil on the wharf, Aunt Ginny, Odile Marchand).
        /// Batch 3 (2026-12-14): Bernadette Pitre, the Nine Mile Creek keeper who comes over for the tavern music; then
        /// Marguerite LeBlanc and Lionel Cormier, so the tavern floor has two couples. Each of those two differs in one
        /// accepted way (Marguerite's head shows one skin face more on rig 12; rig 12 draws the fisher's stubble, which
        /// Lionel wears, in one flat colour), named in CharacterOutfitsTests.Rig12ColourExceptions. Both are still
        /// painted over at run time (CastFigureColours: her white apron, his brown hair) from the rig 10 builder contract.
        /// Batch 4 (2026-12-14): the skippers the player sees at their boats, all passing the colour check with no
        /// exception: Monique Landry at the St Peters wharf, and at Nine Mile Creek Leo Arsenault, Yvette Doiron, Marie
        /// Gallant and Ross MacDonald. Every state their rig 10 skins draw is on the rig 12 skin except five; the seated pleasure-boat
        /// helms and the rowing stroke are not baked from rig 12 and take their fallbacks (PlayerMeshRule), which none of
        /// their boats asks for. Then Alban Doucet, the St Peters light keeper, with one accepted difference named in
        /// CharacterOutfitsTests.Rig12ColourExceptions (rig 12 draws the fisher body's stubble, which he wears, in one flat
        /// colour, as for Lionel); he is painted over at run time (red trim, salt hair).
        /// Hector Bernard (2026-12-15), the fish buyer at Nine Mile Creek, once the rig 12 host installs the cast's own
        /// ramps (<see cref="CastRamps"/>: his drab) as the rig 10 host does.
        /// Raymond Poirier and Wendell Arsenault use the cast palette extension for the original deck boss colours.
        /// Append-only: a key added here is a villager whose visual names the rig 12 skin.
        /// </summary>
        public static readonly string[] Rig12VillagerKeys =
        {
            "eileen_doiron", "junior_poirier", "rose_macisaac",
            "hubert", "basil", "aunt_ginny", "odile_marchand",
            "bernadette_pitre", "marguerite_leblanc", "lionel_cormier",
            "monique_landry", "leo_arsenault", "yvette_doiron", "marie_gallant", "ross_macdonald",
            "alban_doucet",
            "hector_bernard",
            "raymond_poirier", "wendell_arsenault",
        };

        static Outfit[] _rig12Villagers;

        /// <summary>The outfits of <see cref="Rig12VillagerKeys"/> on rig 12: each rig 10 outfit's key, base and
        /// changes, on <see cref="CharacterRigKit.Rig12"/>. Kept out of <see cref="All"/>, which the cast bake and
        /// the visual builders walk as the rig 10 cast.</summary>
        public static Outfit[] Rig12Villagers
        {
            get
            {
                if (_rig12Villagers != null) return _rig12Villagers;
                var list = new Outfit[Rig12VillagerKeys.Length];
                for (int i = 0; i < list.Length; i++)
                {
                    Outfit o = Find(CharacterRigKit.Rig10, Rig12VillagerKeys[i]) ?? throw new InvalidOperationException(
                        $"'{Rig12VillagerKeys[i]}' is moved to rig 12 and has no rig 10 outfit to copy.");
                    list[i] = new Outfit(CharacterRigKit.Rig12, o.Key, o.Stem, o.BasePreset, o.BaseStem, o.Label, o.Changes);
                }
                return _rig12Villagers = list;
            }
        }

        /// <summary>A colour ramp the cast wears and the rig does not ship: installed, like an outfit,
        /// into a host's copy of the rig only (its palette table and the field's OPTIONS), so the rig paints
        /// it and its file keeps its pin. The builder contract lists it as cast-only
        /// (<see cref="CharacterBuilderContractBaker.CastOnly"/>), so the character creator never offers it.</summary>
        public sealed class CastRamp
        {
            public readonly string Axis;
            public readonly string Table;
            public readonly string Key;
            public readonly string[] Ramp;

            public CastRamp(string axis, string table, string key, params string[] ramp)
            {
                Axis = axis; Table = table; Key = key; Ramp = ramp;
            }
        }

        /// <summary>The cast's own ramps, as the villager-outfits kit states them (outfits.json
        /// <c>castRamps</c>). Owner, 2026-12-05: Hector's oilskins are olive drab, a colour the creator
        /// does not offer.</summary>
        public static readonly CastRamp[] CastRamps =
        {
            new CastRamp("outfit", "OUTFITS", "drab", "#2d3400", "#3b450f", "#4b581c", "#5a6b2a", "#697f39"),
        };

        /// <summary>The outfit baked under <paramref name="key"/> from <paramref name="kit"/>, or null.</summary>
        // Read identity and batch order from the kit. No new saved fields. The
        // two proposed pupils have no NPC or build in the game yet.
        [Serializable] sealed class CastTable { public Person[] people = null; }
        [Serializable] sealed class Person
        {
            public string key = "", name = "", core = "", where = "";
            public string[] fidgets = null;
        }

        // No row preference means the ordinary library. Look tracks stay available
        // on every body. Clip fidgets are selected by the existing skin availability check.
        public static string[] PersonalIdles(string key)
        {
            var rows = UnityEngine.JsonUtility.FromJson<CastTable>(PeopleJson).people;
            return Array.Find(rows, p => p.key == key)?.fidgets ?? Array.Empty<string>();
        }

        static string PeopleJson => System.IO.File.ReadAllText(
            System.IO.Path.Combine(CharacterRigKit.Rig13.KitRoot, "data/people.v13.json"));

        static Outfit[] _rig13Villagers;
        public static Outfit[] Rig13Villagers => _rig13Villagers ??= ReadCast();

        static Outfit[] ReadCast()
        {
            var rows = UnityEngine.JsonUtility.FromJson<CastTable>(PeopleJson).people;
            var result = new System.Collections.Generic.List<Outfit>();
            foreach (var row in rows)
            {
                if (row.key is "danielle_poirier" or "marc_poirier") continue;
                Outfit old = Find(CharacterRigKit.Rig10, row.key);
                string stem = old?.Stem ?? row.name.Replace(" ", "");
                string body = old?.BaseStem ?? char.ToUpperInvariant(row.core[0]) + row.core.Substring(1);
                result.Add(new Outfit(CharacterRigKit.Rig13, row.key, stem, row.core, body, row.name));
            }
            return result.ToArray();
        }

        static void InstallPeople(IRigScriptHost host)
        {
            // Read build and person separately. Never apply the optional ask.clothes.
            host.Execute("globalThis.__hhPeople=" + PeopleJson + ".people;");
            // Use the existing garments and core body. Golfers currently wear
            // their base preset with a build repaint. Keep that repaint in play.
            foreach (Outfit old in All)
            {
                if (old.Kit != CharacterRigKit.Rig10) continue;
                var changes = new StringBuilder("{}");
                foreach (var change in old.Changes)
                    changes.Append(",{").Append(change.field).Append(':').Append(Js(change.value)).Append('}');
                host.Execute($"CharacterIso13.BUILDS['{old.Key}']=Object.assign({changes});");
            }
            host.Execute(@"(function(G,rows){
                for (const r of rows) {
                    const b=Object.assign({label:r.name},G.BUILDS[r.core],G.BUILDS[r.key],r.person);
                    for(const k of ['head','hairStyle','beard','eyeShape']) b[k]=r.build[k];
                    const normal=G.normBuild(b,r.person);
                    for(const f of G.FIELDS.concat(G.PERSON_FIELDS))
                        if(normal[f]!==b[f]) throw Error(r.key+'.'+f+' rejected '+b[f]);
                    G.BUILDS[r.key]=b;
                }
                G.clearCache();
            })(CharacterIso13,__hhPeople);");
        }

        public static Outfit Find(CharacterRigKit kit, string key)
        {
            foreach (Outfit o in All)
                if (o.Kit == kit && string.Equals(o.Key, key, StringComparison.Ordinal)) return o;
            if (kit == CharacterRigKit.Rig13)
                foreach (Outfit o in Rig13Villagers)
                    if (string.Equals(o.Key, key, StringComparison.Ordinal)) return o;
            if (kit == CharacterRigKit.Rig12)
                foreach (Outfit o in Rig12Villagers)
                    if (string.Equals(o.Key, key, StringComparison.Ordinal)) return o;
            return null;
        }

        /// <summary>True when <paramref name="key"/> is an outfit of <paramref name="kit"/>.</summary>
        public static bool Has(CharacterRigKit kit, string key) => Find(kit, key) != null;

        /// <summary>The preset whose committed gameplay sidecar <paramref name="preset"/>'s bake is
        /// checked against: the base preset for an outfit, the preset itself otherwise.</summary>
        public static string SidecarPresetFor(CharacterRigKit kit, string preset) =>
            Find(kit, preset)?.BasePreset ?? preset;

        /// <summary>
        /// Install every outfit of <paramref name="kit"/> into <paramref name="host"/>'s copy of the
        /// rig's <c>BUILDS</c>. Idempotent. Refuses an outfit whose key is already one of the rig's own
        /// builds, whose base is not one of the rig's baked presets, or whose field or value the rig
        /// does not offer.
        /// </summary>
        public static void Install(IRigScriptHost host, CharacterRigKit kit)
        {
            if (host == null) throw new ArgumentNullException(nameof(host));
            if (kit == null) throw new ArgumentNullException(nameof(kit));
            string g = kit.GlobalName;
            // The cast's own ramps go into every kit the cast is baked from: rig 10, and rig 12 since Hector Bernard
            // moved there (2026-12-15) in his drab. One definition (CastRamps), the same steps on both rigs.
            if (kit == CharacterRigKit.Rig13)
            {
                if (host.EvaluateBool("typeof globalThis.__hhPeople==='undefined'"))
                {
                    InstallCastRamps(host, g);
                    InstallPeople(host);
                }
                return;
            }
            if (kit == CharacterRigKit.Rig10 || kit == CharacterRigKit.Rig12) InstallCastRamps(host, g);
            if (kit == CharacterRigKit.Rig12 && !host.EvaluateBool($"!!{g}.castPalette10"))
            {
                string file = System.IO.Path.Combine(kit.KitRoot, "Art/characterIsoRig12.castPalette.js");
                host.Execute($"({System.IO.File.ReadAllText(file)})({g});");
            }
            Outfit[] outfits = kit == CharacterRigKit.Rig12 ? Rig12Villagers : All;
            foreach (Outfit o in outfits)
            {
                if (o.Kit != kit) continue;
                if (host.EvaluateBool($"!!{g}.BUILDS[{Js(o.Key)}] && {g}.BUILDS[{Js(o.Key)}].__hhOutfit===true"))
                    continue;
                if (host.EvaluateBool($"!!{g}.BUILDS[{Js(o.Key)}]"))
                    throw new InvalidOperationException(
                        $"{kit}'s BUILDS already has '{o.Key}'. An outfit never shadows one of the rig's own builds.");
                if (!host.EvaluateBool($"{g}.{kit.PresetTable}.indexOf({Js(o.BasePreset)})>=0"))
                    throw new InvalidOperationException(
                        $"Outfit '{o.Key}' wears '{o.BasePreset}', which is not one of {kit}'s {kit.PresetTable}.");

                string preset = Js(o.BasePreset);
                string palette = kit == CharacterRigKit.Rig12 ? $",{g}.castPalette10[{preset}]" : "";
                var js = new StringBuilder($"Object.assign({{}},{g}.BUILDS[{preset}]{palette},{{label:{Js(o.Label)}");
                foreach ((string field, string value) in o.Changes)
                {
                    if (!host.EvaluateBool($"{g}.FIELDS.indexOf({Js(field)})>=0"))
                        throw new InvalidOperationException($"Outfit '{o.Key}' sets '{field}', which is not one of {kit}'s build fields.");
                    if (!host.EvaluateBool($"Array.isArray({g}.OPTIONS[{Js(field)}]) && {g}.OPTIONS[{Js(field)}].indexOf({Js(value)})>=0"))
                        throw new InvalidOperationException(
                            $"Outfit '{o.Key}' sets {field} = '{value}', which {kit} does not offer; its normBuild " +
                            "would quietly answer with the fisher's.");
                    js.Append(',').Append(field).Append(':').Append(Js(value));
                }
                js.Append("})");
                host.Execute($"(function(){{var b={js};Object.defineProperty(b,'__hhOutfit',{{value:true}});" +
                             $"{g}.BUILDS[{Js(o.Key)}]=b;}})();");

                // The rig answers the outfit's fields back as installed, or the outfit is refused.
                foreach ((string field, string value) in o.Changes)
                    if (host.EvaluateString($"String({g}.normBuild({Js(o.Key)})[{Js(field)}])") != value)
                        throw new InvalidOperationException(
                            $"{kit}'s normBuild('{o.Key}') does not answer {field} = '{value}'.");
            }
        }

        /// <summary>Install <see cref="CastRamps"/> into <paramref name="host"/>'s copy of the rig.
        /// Idempotent. Refuses a ramp the rig already ships under the same key with other steps, a table the
        /// rig does not export, or steps whose count is not the table's.</summary>
        static void InstallCastRamps(IRigScriptHost host, string g)
        {
            foreach (CastRamp r in CastRamps)
            {
                string table = $"{g}.palettes[{Js(r.Table)}]";
                if (!host.EvaluateBool($"!!{table} && Array.isArray({g}.OPTIONS[{Js(r.Axis)}])"))
                    throw new InvalidOperationException(
                        $"Cast ramp '{r.Key}' names {r.Axis} / {r.Table}, which the rig does not export.");
                string steps = string.Join(",", r.Ramp);
                if (host.EvaluateBool($"!!{table}[{Js(r.Key)}]"))
                {
                    if (host.EvaluateString($"{table}[{Js(r.Key)}].join(',')") != steps)
                        throw new InvalidOperationException(
                            $"The rig already has a {r.Axis} ramp '{r.Key}' with other steps; a cast ramp never shadows one.");
                }
                else
                {
                    int n = (int)host.EvaluateNumber($"{table}[Object.keys({table})[0]].length");
                    if (r.Ramp.Length != n)
                        throw new InvalidOperationException($"Cast ramp '{r.Key}' has {r.Ramp.Length} steps; {r.Table} ramps have {n}.");
                    var arr = new StringBuilder("[");
                    for (int i = 0; i < r.Ramp.Length; i++) arr.Append(i > 0 ? "," : "").Append(Js(r.Ramp[i]));
                    host.Execute($"{table}[{Js(r.Key)}]={arr}];");
                }
                host.Execute($"if({g}.OPTIONS[{Js(r.Axis)}].indexOf({Js(r.Key)})<0){g}.OPTIONS[{Js(r.Axis)}].push({Js(r.Key)});");
            }
        }

        static string Js(string s) => "'" + s.Replace("\\", "\\\\").Replace("'", "\\'") + "'";
    }
}
