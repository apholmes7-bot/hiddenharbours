using System;
using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Economy.OwnLot
{
    /// <summary>
    /// <b>Where a lot lies in the game</b>: its region, its corner, the home it belongs to, and the movements its work is
    /// done with. One file per place. Read only while <see cref="GameConfig.CamperLotInGame"/> is on.
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Lot/Place in the game")]
    public sealed class LotPlaceDef : ScriptableObject
    {
        public const string ResourcesFolder = "LotPlaces";

        [Tooltip("Stable id, lotplace.snake_case. Never changed once used.")]
        public string Id;
        [Tooltip("The region it lies in.")]
        public string Region;
        [Tooltip("The home whose owner may work here.")]
        public string Home;
        [Tooltip("It is given to him: his from the first morning he has slept anywhere, for no money.")]
        public bool GivenAfterFirstNight;
        [Tooltip("The supply that is a board. What he has bought is counted with the lot's own once he is here. Empty: none is sold.")]
        public string BoardSupply = "";
        [Tooltip("Its back left corner, in the region's own metres.")]
        public Vector2 Corner;
        public OwnLotDef Lot;
        public OwnLotArtDef Art;

        [Header("The work")]
        public WorkMoveDef Axe;
        public WorkMoveDef Bar, Scythe, Push;

        [Header("What is in front of him")]
        [Tooltip("How far ahead a thing is looked for, nearest first, and where the grass is he would cut (m of ground).")]
        public float[] LooksAhead = { 0.5f, 0.85f, 1.2f };
        [Min(0f)] public float GrassAhead = 0.85f;
        [Tooltip("A thing beside him counts within this (m of ground).")]
        [Min(0f)] public float Beside = 0.6f;
        [Tooltip("How far he may be when the hand gets there (m).")]
        [Min(0f)] public float ReachMeters = 2f;

        [Header("A damp night")]
        [Tooltip("Looked at every so many hours from the first hour to the second, the next morning.")]
        [Range(0f, 24f)] public float NightFrom = 22f;
        [Range(0f, 24f)] public float NightTo = 6f;
        [Min(0.25f)] public float LookEveryHours = 1f;
        [Tooltip("Fog: he sees less than this, 0 to 1.")]
        [Range(0f, 1f)] public float FogBelow = 0.65f;
        [Tooltip("Rain, by the same two gates as the rain on screen.")]
        [Range(0f, 1f)] public float RainSeaFrom = 0.3f, RainSeaFull = 1f, RainViewFull = 0.4f, RainViewNone = 0.65f, RainFrom = 0.15f;

        [Header("The picture")]
        [Tooltip("The clipboard on its nail: how high it hangs (m).")]
        [Min(0f)] public float NailHigh = 1.1f;
        [Tooltip("The round the player is stopped by lies this far under his drawn feet (m); things on the lot are solid that much lower, so that his feet stop at them.")]
        public float SolidBelow = 0.7f;
        [Tooltip("Of a hundred squares of short grass, how many show a spot of earth: mown ground, and ground a thing stood on.")]
        [Range(0, 100)] public int BareSpotsMown = 6, BareSpotsWhereStood = 40;
        [Tooltip("Uncut grass beside the meadow's own: what its colours are taken down by.")]
        public Color GrassTint = new Color(0.78f, 0.84f, 0.8f);
        [Tooltip("The ground is darker than what stands on it once the sun is gone. Grass lies on the ground: what is left of its colours with no sun at all, and the share of sun from which it has them whole.")]
        public Color GrassWithoutSun = new Color(0.6f, 0.68f, 0.66f);
        [Range(0.05f, 1f)] public float GrassFullSun = 0.55f;
        [Range(0f, 1f)] public float GhostSolid = 0.6f;
        [Min(0.01f)] public float SettleMetersASecond = 9f;

        public IEnumerable<WorkMoveDef> Moves { get { yield return Axe; yield return Bar; yield return Scythe; yield return Push; } }
    }
}
