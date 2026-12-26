using System;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>Authored village data; id references are resolved by VillagePlanDerivation.</summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Village/LightPostDef", fileName = "LightPostDef")]
    public sealed class LightPostDef : ScriptableObject
    {
        public string Id;
        public string LotId;
        public string CommonsId;
        public string RouteId;
        public string KitPiece;
        public Vector2 Position;
        public string Preset;
        public string LitBy;
        public float Reach;
        [Min(0f)] public float IntensityScale = 1f;
        public bool CastsShadow;
        [Tooltip("The hour somebody puts it out on the way to bed, 0..24 (0.5 = half past midnight). Zero = it burns until morning.")]
        [Range(0f, 24f)] public float OutAtHour;
    }
}
