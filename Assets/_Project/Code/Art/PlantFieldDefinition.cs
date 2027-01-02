using System;
using UnityEngine;

namespace HiddenHarbours.Art
{
    [CreateAssetMenu(menuName = "Hidden Harbours/Plant Field")]
    public sealed class PlantFieldDefinition : ScriptableObject
    {
        public string Id;
        public Vector2 Origin;
        public int Width, Height, Seed;
        public float CellSize, GroundMetresPerY, ChunkWidth, SlowTickSeconds;
        public float HeightProjection, WindMargin;
        [Min(0)] public float SunShadowStrength = 1;
        public int SubmergedOrder;
        public BiomeRecipeDef[] Recipes = Array.Empty<BiomeRecipeDef>();
        public PlantSpeciesDef[] Species = Array.Empty<PlantSpeciesDef>();
        public PlantGroupDef[] Groups = Array.Empty<PlantGroupDef>();
        public MeadowSettings Meadow;
        public PlantClearance Clearance = new PlantClearance();
        public Material Material;
        public PlantFieldSite[] Authored = Array.Empty<PlantFieldSite>();
        // The clump law the recipe scatter grows under. None = the scatter as it shipped. Declared after
        // Authored so binding it adds one line at the foot of the asset and moves no authored byte.
        public PlantClumpDef Clump;
        // Where plants sort against a hull (PlantHullSorting). Declared last for the same reason as Clump;
        // an asset written before these existed reads the defaults below.
        [Tooltip("A species no taller than this (m) is ground cover: it lies under every hull.")]
        [Min(0)] public float GroundCoverMaxHeightM = 0.5f;
        [Tooltip("Habitats whose growth lies flat when the tide leaves it (intertidal weed): under every hull.")]
        public string[] LyingHabitats = { "fringe", "mid" };
        [Tooltip("How far (m) above her drawn outline what stands on a hull's deck reaches up the screen: a " +
                 "standing plant behind her waterline and inside this draws under her.")]
        [Min(0)] public float HullPictureRiseM = 6f;

        // The weed under the water (PlantField.JoinsUnderWater). Declared last for the same reason as Clump;
        // an asset written before these existed reads the defaults below.
        public const float DefaultUnderWaterSwayM = 0.12f;
        public const float DefaultUnderWaterSwayPeriodS = 7f;
        public const float DefaultUnderWaterSwayWavelengthM = 9f;
        /// <summary>The smallest period and wavelength the sway takes; the shader guards with the same value.</summary>
        public const float MinUnderWaterSwaySpan = 0.1f;
        [Tooltip("Show the shore weed under the tide through the water, as the floor is shown? ON: a tidal " +
                 "species' chunk under the sea plane is drawn by the sea over its floor, darker and bluer with " +
                 "depth, so a kelp bed reads from a boat. OFF: the sea's bed covers it, as before. Needs " +
                 "GameConfig.ShallowsSubmergedProps on too (desktop only).")]
        public bool UnderWater = true;
        [Tooltip("How far (m) the top of a frond rocks with the swell's surge under the water. 0 holds it still.")]
        [Min(0)] public float UnderWaterSwayM = DefaultUnderWaterSwayM;
        [Tooltip("Seconds for one rock of the weed under the water, there and back: the swell's own period.")]
        [Min(MinUnderWaterSwaySpan)] public float UnderWaterSwayPeriodS = DefaultUnderWaterSwayPeriodS;
        [Tooltip("Metres between weed rocking the same way, along the wind: the surge travels across the bed.")]
        [Min(MinUnderWaterSwaySpan)] public float UnderWaterSwayWavelengthM = DefaultUnderWaterSwayWavelengthM;
        [Tooltip("How the plants give way to whoever goes through them. None: they only know the wind.")]
        public PlantGiveDef Give;
    }

    [Serializable]
    public sealed class MeadowSettings
    {
        public BiomeRecipeDef Recipe;
        public PlantMaterialRecipe Shade, Bank;
        public string[] Zones = { "grass" };
        public int Salt = 92;
        public Vector2 Step = new Vector2(1.81f,.65f);
        [Range(0,.4f)] public float Jitter = .15f;
        [Min(1)] public float DrawWidth = 16;
        [Range(0,.5f)] public float LowJitter = .42f, HeightVariation = .12f;
        [Range(3,6)] public float HeightSpan = 5;
        [Min(.1f)] public float FlowerSpan = 4, Rim = 1.2f;
        [Range(0,1)] public float MiddleAbove = .38f, TallAbove = .7f, FlowersAbove = .72f;
        [Range(0,1)] public float RimGaps = .25f, SingleFlowers = .15f;
    }

    [Serializable]
    public sealed class PlantFieldSite
    {
        public string Id;
        public Vector2 At;
        public int Species, Stage, Variant;
    }
}
