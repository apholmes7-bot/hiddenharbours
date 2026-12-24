using System;
using UnityEngine;

namespace HiddenHarbours.Core
{
    public enum DashDrive { Paint, Speed, Steer, Throttle, Brake, Headlamps, Reverse }

    [Serializable]
    public struct DashPart
    {
        public DashDrive Drive;
        public HelmPiecePart Strip;
        [Tooltip("Lit cell for an indicator. Several indicators can share the same sheet.")]
        public int LampFrame;
    }

    [CreateAssetMenu(menuName = "Hidden Harbours/Dash Piece")]
    public sealed class DashPieceDef : ScriptableObject
    {
        public string Id = "dash_piece.new";
        public Vector2Int Size;
        [Tooltip("Optional row of four housings. Only day and night are displayed.")]
        public Texture2D Body;
        public DashPart[] Parts = Array.Empty<DashPart>();
    }
}
