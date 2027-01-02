namespace HiddenHarbours.Tools.RigBaking
{
    /// <summary>
    /// <b>A clip add-on for a character rig</b>: a separate script, landed beside the rig and never folded into
    /// it, that registers more clips in the rig's tables and wraps its pose library, so it must run between the
    /// rig and <c>poses.js</c>. The rig and its pose library stay as they ship (ADR 0021 §5).
    ///
    /// <para><b>The game takes only some of an add-on's clips.</b> An add-on can ship clips the game has no use
    /// for yet; the skin bake keys every clip the rig names, so the rest would be baked into every skin for
    /// nothing. <see cref="TakenClipsJs"/> names the ones the bake keeps; every other clip in
    /// <see cref="AddedClipsJs"/> is left out of the clip list a skin host reads
    /// (<see cref="CharacterSkinExtractor.ClipNames9"/>, <see cref="CharacterSkinExtractor.Anims9"/>).</para>
    /// </summary>
    public sealed class CharacterClipAddOn
    {
        /// <summary>Rig 10.3's stow add-on (<c>character/rig10-stow/</c>, <c>CharacterIso10.STOW</c> 1.3.0). The
        /// game takes the eight <c>carryStow_&lt;facing&gt;</c> clips, the stow that starts from <c>walkCarry</c>
        /// frame 0 where the show-catch beat steps back; the <c>landStow_*</c> and <c>land_*</c> clips are for a
        /// landing without the beat, which the game does not play.</summary>
        public static readonly CharacterClipAddOn Stow10 = new CharacterClipAddOn(
            "rig10-stow",
            "docs/art/rigs/character/rig10-stow/Art/characterIsoRig10.stow.js",
            "typeof CharacterIso10.STOW==='object'&&CharacterIso10.STOW!==null&&CharacterIso10.STOW.VERSION==='1.3.0'",
            "CharacterIso10.STOW.showClips.concat(CharacterIso10.STOW.clips,CharacterIso10.STOW.carryClips)",
            "CharacterIso10.STOW.carryClips");

        /// <summary>Rig 12's copy of the same add-on (<c>character/rig12/stow/</c>, <c>CharacterIso12.STOW</c>
        /// 1.3.0), unchanged but for the rig it names, so it takes the same eight <c>carryStow_&lt;facing&gt;</c>
        /// clips.</summary>
        public static readonly CharacterClipAddOn Stow12 = new CharacterClipAddOn(
            "rig12-stow",
            "docs/art/rigs/character/rig12/stow/Art/characterIsoRig12.stow.js",
            "typeof CharacterIso12.STOW==='object'&&CharacterIso12.STOW!==null&&CharacterIso12.STOW.VERSION==='1.3.0'",
            "CharacterIso12.STOW.showClips.concat(CharacterIso12.STOW.clips,CharacterIso12.STOW.carryClips)",
            "CharacterIso12.STOW.carryClips");

        /// <summary>Rig 12's tavern-life add-on (<c>character/rig12-tavern-clips/</c>, <c>CharacterIso12.TAVERN</c>
        /// 1.2.0): door, drink, the keeper's bar work with its pick-ups and put-downs, the band, talk, the waltz and
        /// the extras. The game takes every one of its 38 clips: the band and dance clips are baked now and placed
        /// later, on the music's beat clock. Loaded after the stow copy; both wrap the pose library's registration
        /// and neither touches the other's clips.</summary>
        public static readonly CharacterClipAddOn Tavern12 = new CharacterClipAddOn(
            "rig12-tavern",
            "docs/art/rigs/character/rig12-tavern-clips/Art/characterIsoRig12.tavern.js",
            "typeof CharacterIso12.TAVERN==='object'&&CharacterIso12.TAVERN!==null&&CharacterIso12.TAVERN.VERSION==='1.2.0'",
            "CharacterIso12.TAVERN.clips",
            "CharacterIso12.TAVERN.clips");

        // The player and the original cast use the same skeleton and intent API on 10.3.
        public static readonly CharacterClipAddOn Keyed10 = new CharacterClipAddOn(
            "rig10-deck",
            "docs/art/rigs/character/rig12/Art/characterIsoRig12.keyed.js",
            "typeof CharacterIso10.KEYED==='object'",
            "CharacterIso10.KEYED.clips",
            "CharacterIso10.KEYED.clips.filter(n => /^(deck|ladderUp)/.test(n))");

        public static readonly CharacterClipAddOn Keyed12 = new CharacterClipAddOn(
            "rig12-keyed",
            "docs/art/rigs/character/rig12/Art/characterIsoRig12.keyed.js",
            "typeof CharacterIso12.KEYED==='object' && CharacterIso12.KEYED.clips.length===20",
            "CharacterIso12.KEYED.clips",
            "CharacterIso12.KEYED.clips");

        // LIFE owns the names registered by helm, dance and work. Evaluate that
        // list only after all four have run. Keep unused sets out of the skin.
        static CharacterClipAddOn Module13(string part, string check, string added = "[]", string taken = "[]") =>
            new CharacterClipAddOn("rig13-" + part,
                $"docs/art/rigs/character/rig13/Art/characterIsoRig13.{part}.js",
                "CharacterIso13." + check, added, taken);

        public static readonly CharacterClipAddOn Keyed13 =
            Module13("keyed", "KEYED.clips.length===20", "CharacterIso13.KEYED.clips", "CharacterIso13.KEYED.clips");

        /// <summary>Taking a thing up and putting it down with one hand (<c>character/rig13-pick/</c>,
        /// <c>CharacterIso13.PICK</c> 1.2.0): to the ground, to a handle at knee height, to the waist and across to
        /// the pail in the other hand, for either hand. The game takes all eight; <c>Resources/HandActs</c> says when each meets the
        /// thing.</summary>
        public static readonly CharacterClipAddOn Pick13 = new CharacterClipAddOn(
            "rig13-pick",
            "docs/art/rigs/character/rig13-pick/Art/characterIsoRig13.pick.js",
            "typeof CharacterIso13.PICK==='object'&&CharacterIso13.PICK!==null&&CharacterIso13.PICK.VERSION==='1.2.0'",
            "CharacterIso13.PICK.clips",
            "CharacterIso13.PICK.clips");

        public static readonly CharacterClipAddOn[] Rig13 =
        {
            Keyed13,
            Module13("stow", "STOW.VERSION==='1.3.0'",
                "CharacterIso13.STOW.showClips.concat(CharacterIso13.STOW.clips,CharacterIso13.STOW.carryClips)",
                "CharacterIso13.STOW.carryClips"),
            Module13("tavern", "TAVERN.VERSION==='1.2.0'", "CharacterIso13.TAVERN.clips", "CharacterIso13.TAVERN.clips"),
            Module13("kitchen", "KITCHEN.clips.length===2", "CharacterIso13.KITCHEN.clips"),
            Module13("tavernHold", "TAVERN_HOLD.clips.length===12", "CharacterIso13.TAVERN_HOLD.clips"),
            Module13("closing", "CLOSING.clips.length===5", "CharacterIso13.CLOSING.clips"),
            Module13("life", "LIFE!=null", "CharacterIso13.LIFE.names()"),
            // The calibrated bake stamps the hull keys with their seat and grip pins.
            // General extraction would key all three drive rows as "drive".
            Module13("helm", "HELM!=null",
                "Object.keys(CharacterIso13.ANIMS).filter(n=>/^(drive_helm_|astride_helm_|row_oars$)/.test(n))"),
            // Stamped onto the people who serve and eat (CharacterSkinAssetBaker.Cafe.cs), not onto everybody.
            Module13("cafe", "CAFE.VERSION==='1.0.0'", "CharacterIso13.CAFE.clips"),
            Module13("dance", "DANCE!=null"),
            Module13("work", "WORK!=null"),
            // The rider's clips go to the player's figures alone (CharacterSkinAssetBaker.Ride13).
            Module13("ride", "RIDE!=null"),
            Pick13,
        };

        /// <summary>A short name, for messages.</summary>
        // Work out of doors. Only the player's bodies carry these clips (CharacterSkinAssetBaker.BakeYardWorkPlayerBodiesCli),
        // so the sets stand apart from Rig13 and no villager is baked with them. They load after Rig13, before the poses.
        public static readonly CharacterClipAddOn[] YardWork13 =
        {
            Module13("ride", "RIDE!=null"),
            Module13("yard", "YARD.VERSION==='1.1.0'", taken: "['scytheReady','scytheMow','barReady','barLoose','shoveOn','shoveSquare']"),
            Module13("mill", "MILL.VERSION==='1.0.0'", taken: "['axeReady','axeSwing']"),
        };

        public readonly string Name;

        /// <summary>The add-on script, repo-relative.</summary>
        public readonly string ScriptPath;

        /// <summary>A JS expression true once the add-on has run (and is the version this reader is written for).</summary>
        public readonly string LoadedJs;

        /// <summary>A JS expression for the array of every clip name the add-on adds to the rig.</summary>
        public readonly string AddedClipsJs;

        /// <summary>A JS expression for the array of the clip names the skin bake keeps.</summary>
        public readonly string TakenClipsJs;

        CharacterClipAddOn(string name, string scriptPath, string loadedJs, string addedClipsJs, string takenClipsJs)
        {
            Name = name;
            ScriptPath = scriptPath;
            LoadedJs = loadedJs;
            AddedClipsJs = addedClipsJs;
            TakenClipsJs = takenClipsJs;
        }

        public override string ToString() => Name;
    }
}
