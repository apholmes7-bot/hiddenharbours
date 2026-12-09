using System;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>How one region's placed key scenes are fitted out</b>: their lamps, the glow of their lit windows, the decks
    /// a walker stands on, and the footprints of pieces whose bake gives none. One asset per region
    /// (<c>fittings.snake_case</c>, e.g. <c>fittings.nmc_key_scenes</c>). The region's key-scene step reads the lights,
    /// glow pictures and decks from the bakes and the records; this record says how each is turned into the game's own
    /// pieces, so a lamp's look or a glow's reach changes here and a re-plan, never by hand in the scene.
    ///
    /// <para>Plain data, no behaviour. Presets are named as text so the record does not depend on the art module; the
    /// step refuses a name the preset library does not hold.</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/World/Key Scene Fittings", fileName = "KeySceneFittings")]
    public class KeySceneFittingsDef : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Stable id, append-only (fittings.snake_case).")]
        public string Id = "fittings.example";
        public string DisplayName = "";

        [Header("Lamps (from the bake's sidecar lights and the record's lights)")]
        [Tooltip("The 'when' words that mean a lamp is lit after dark. The light's own darkness gate turns it on; a word " +
                 "here only says the lamp is placed.")]
        public string[] LitWhen = { "dusk", "night" };
        [Tooltip("The 'when' words that mean the piece carries no lamp after dark: placed as nothing. Any word in neither " +
                 "list is refused.")]
        public string[] UnlitWhen = { "none", "day" };
        [Tooltip("Each light colour the bakes and records use, and the shared preset that draws it. A colour with no row " +
                 "is refused, so a new kind of lamp is a new row here.")]
        public LampLook[] LampLooks = Array.Empty<LampLook>();
        [Tooltip("Whether a record's light (which says nothing on shadows) throws lamp shadows. A sidecar light says so " +
                 "itself.")]
        public bool RecordLightsCastShadows = true;

        [Header("Window glow (from the bake's lit-window overlays)")]
        [Tooltip("Place a window glow at each lit-window cluster of a piece's overlay.")]
        public bool PlaceWindowGlow = true;
        [Tooltip("The shared preset a window glow wears (the spill on the ground below a lit window).")]
        public string WindowGlowPreset = "WindowGlow";
        [Tooltip("A window glow's strength, as a multiple of the preset (1 = exactly a cottage's).")]
        [Min(0f)] public float WindowGlowIntensityScale = 1f;
        [Tooltip("How far a window glow's pool reaches on the ground, metres. Zero keeps the preset's.")]
        [Min(0f)] public float WindowGlowReachMetres = 2.4f;
        [Tooltip("Whether a window glow throws lamp shadows. Off: the spill comes from inside the house, and its own " +
                 "walls would throw the shadow.")]
        public bool WindowGlowCastsShadows;
        [Tooltip("The overlay's alpha at and above which a pixel counts as lit glass.")]
        [Range(0f, 1f)] public float GlowAlphaThreshold = 0.5f;
        [Tooltip("Lit pixels closer than this, metres, belong to one window cluster (the panes of one window, a pair " +
                 "of windows side by side).")]
        [Min(0f)] public float GlowMergeMetres = 1.5f;
        [Tooltip("The most window glows one piece carries; nearer clusters are joined until it fits.")]
        [Min(1)] public int MaxGlowsPerPiece = 3;
        [Tooltip("A cluster smaller than this many lit pixels is a glint, not a window, and lights nothing.")]
        [Min(1)] public int MinGlowPixels = 24;
        [Tooltip("Stand a window glow at the foot of the wall below its window (the nearest front face of the piece's " +
                 "own wall blocks under the lit cluster), not at the lowest drawn pixel below it. A house drawn with its " +
                 "terrace, garden and shore would otherwise throw its window light onto the shore. A cluster with no " +
                 "wall below it keeps the lowest drawn pixel.")]
        public bool WindowGlowFootAtWalls = true;
        [Tooltip("A window glow whose foot is nearer than this, metres, to one of the piece's own lamps is not placed: " +
                 "that ground is already the lamp's, and a second pool on it is a hot spot. Zero places every glow.")]
        [Min(0f)] public float WindowGlowLampClearanceMetres = 2.5f;

        [Header("Lit glass at night (the bake's lit-window overlays)")]
        [Tooltip("Draw each piece's lit-window overlay over the night's darkness from dusk to dawn (NightGlass), so its " +
                 "panes glow. Off: the panes stay as dark as the wall under the night and only the spill on the ground " +
                 "shows.")]
        public bool PlaceLitGlass = true;

        [Header("Walk strips (decks over water and mud)")]
        [Tooltip("The kit sidecars' walk words that mean a standable deck. A deck whose anchors give its shore end, far " +
                 "end, width and deck height is stood on at that height.")]
        public string[] DeckWalkWords = { "deck" };
        [Tooltip("The underside the calm water shows below a kit deck over water (its piles and beams), so the " +
                 "region's decks read as one family. None: the deck reflects no underside.")]
        public HiddenHarbours.Core.UndersideDef DeckUnderside;
        [Tooltip("Whether a kit deck's art draws the planks its deck height up the screen of its footprint (kit art " +
                 "on piles), for the calm mirror. Never read by walking.")]
        public bool DeckDrawnLifted = true;

        [Header("Footprints a bake does not give")]
        [Tooltip("Blocking footprints for pieces whose bake has no gameplay sidecar, matched by piece key and, when set, " +
                 "one of the row's options. Measured off the rig's own record, never guessed.")]
        public PieceFootprint[] Footprints = Array.Empty<PieceFootprint>();

        [TextArea] public string Why = "";

        /// <summary>The look of a light of this colour, or null.</summary>
        public LampLook LookFor(string colour)
        {
            if (string.IsNullOrEmpty(colour) || LampLooks == null) return null;
            foreach (LampLook look in LampLooks)
                if (look != null && string.Equals(look.Colour, colour, StringComparison.OrdinalIgnoreCase)) return look;
            return null;
        }

        /// <summary>The footprint for a piece with these options, or null. A row naming the option wins over one that
        /// names none.</summary>
        public PieceFootprint FootprintFor(string piece, Func<string, string> option)
        {
            if (Footprints == null) return null;
            PieceFootprint any = null;
            foreach (PieceFootprint f in Footprints)
            {
                if (f == null || f.Piece != piece) continue;
                if (string.IsNullOrEmpty(f.OptionKey)) { any ??= f; continue; }
                if (option != null && option(f.OptionKey) == f.OptionValue) return f;
            }
            return any;
        }

        /// <summary>One light colour and the preset that draws it.</summary>
        [Serializable]
        public sealed class LampLook
        {
            [Tooltip("The colour as the bake writes it, #rrggbb.")]
            public string Colour = "#ffffff";
            [Tooltip("The shared light preset that draws it, by name (HungLantern, Lightpost, Worklight, Floodlight, " +
                     "Lantern).")]
            public string Preset = "HungLantern";
            [Tooltip("How wide the lit fitting is, metres: the glow blooms to it, so a porch lamp is a small bright " +
                     "fitting and not a disc.")]
            [Min(0f)] public float FittingWidthMetres = 0.25f;
            [Tooltip("The bake's intensity that reads as the preset's own strength. A light's strength is its intensity " +
                     "over this.")]
            [Min(0.01f)] public float IntensityAtPreset = 0.55f;
            [Tooltip("What the light is (a porch lamp, a fire ring), for the record.")]
            public string Note = "";
        }

        /// <summary>A rectangle that blocks walking, centred on the piece's ground point.</summary>
        [Serializable]
        public sealed class PieceFootprint
        {
            [Tooltip("The record's piece key (CamperIso).")]
            public string Piece = "";
            [Tooltip("An option the row must carry for this footprint (variant); empty matches any row of the piece.")]
            public string OptionKey = "";
            public string OptionValue = "";
            [Tooltip("Along the piece's own +y, metres.")]
            [Min(0f)] public float LengthMetres = 1f;
            [Tooltip("Across it, metres.")]
            [Min(0f)] public float WidthMetres = 1f;
            [Tooltip("The facing at which the piece's +y points north (the rig's dir 0 unless it says otherwise).")]
            public int FrameDir;
            [Tooltip("Where the numbers were read.")]
            public string Source = "";
        }
    }
}
