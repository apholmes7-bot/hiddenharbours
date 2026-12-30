using System;
using UnityEngine;

namespace HiddenHarbours.Core
{
    [Serializable]
    public struct DashLayer
    {
        public DashPieceDef Piece;
        public Vector2Int At;
        [Tooltip("Optional top-left by steering frame, in rig pixels.")]
        public Vector2Int[] AtSteer;
    }

    [CreateAssetMenu(menuName = "Hidden Harbours/Vehicle Dash")]
    public sealed class VehicleDashDef : ScriptableObject
    {
        public string Id = "vehicle_dash.new";
        public Vector2Int Size;
        [Min(0.01f)] public float FullScaleMetersPerSecond;
        public DashLayer[] Stack = Array.Empty<DashLayer>();
    }
}
