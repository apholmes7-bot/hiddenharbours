using System;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>What a dock line looks like while it is not fast: coiled in a hand or on her deck.</summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Dock Line Art", fileName = "DockLineArt")]
    public sealed class DockLineArtDef : ScriptableObject
    {
        public const string ResourcesPath = "DockLineArt";

        [Tooltip("Stable id, append-only.")]
        public string Id = "dock_line_art.default";
        [Tooltip("The coil, one picture per compass eighth its loose end points to, north first. One is enough.")]
        public Sprite[] Coil = Array.Empty<Sprite>();
        [Tooltip("How large the coil in the hand is against the one on the deck.")]
        [Min(0.05f)] public float InHandScale = 0.5f;
        [Tooltip("How large the coil on the deck is against its picture.")]
        [Min(0.05f)] public float OnDeckScale = 0.5f;
        [Tooltip("How far in from its fitting, towards her middle, the coil lies.")]
        [Min(0f)] public float InFromFittingMetres = 0.7f;

        private static DockLineArtDef _shipped;
        public static DockLineArtDef Shipped
            => _shipped != null ? _shipped : _shipped = Resources.Load<DockLineArtDef>(ResourcesPath);
    }
}
