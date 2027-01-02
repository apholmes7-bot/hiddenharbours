using System;
using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Boats
{
    /// <summary>
    /// One of a hull's own rig fittings for the man who owns her, and nobody else: measured as
    /// <see cref="BoatCleats"/> measures them, but never put in <see cref="MooringCleats"/>, so that the player
    /// cannot make a line fast to a stranger's boat (<see cref="MooredBoat"/> takes those off on purpose).
    /// </summary>
    public sealed class PrivateHullCleat : IMooringCleat, IDrawnCleat
    {
        private readonly Transform _hull;
        private readonly DeckCleat _fitting;
        private readonly float _draught;
        private Transform _posed;

        private PrivateHullCleat(Transform hull, DeckCleat fitting, float draught, string id)
        {
            _hull = hull;
            _fitting = fitting;
            _draught = draught;
            Id = id;
        }

        /// <summary>Every fitting of <paramref name="deck"/>, in its order; empty when her rig names none.</summary>
        public static PrivateHullCleat[] Of(Transform hull, BoatHullDef def, BoatDeckDef deck)
        {
            if (hull == null || deck == null || deck.Cleats == null || deck.Cleats.Length == 0)
                return Array.Empty<PrivateHullCleat>();
            var all = new PrivateHullCleat[deck.Cleats.Length];
            for (int i = 0; i < all.Length; i++)
                all[i] = new PrivateHullCleat(hull, deck.Cleats[i], def != null ? def.DraughtMeters : 0f,
                                              $"{deck.Id}.{deck.Cleats[i].Id}");
            return all;
        }

        public string Id { get; }
        public CleatSide Side => CleatSide.Boat;
        public Vector3 LocalMetres => _fitting.PositionMeters;

        public Vector2 WorldPosition => _hull == null ? Vector2.zero : At(_hull.position, 0f);

        public Vector2 DrawnPosition
        {
            get
            {
                if (_hull == null) return Vector2.zero;
                IBoatHullPresenter hull = BoatHullPresenterHost.Resolve(_hull.gameObject);
                return At(DrawnHull.RootOf(_hull), hull != null ? hull.ThrownYawDegrees : 0f);
            }
        }

        /// <summary>The fitting on her picture as it is drawn this frame, riding, rolling and trimmed by the head or
        /// the stern. False for a hull drawn as a sprite.</summary>
        public bool TryPosed(out Vector2 at)
        {
            at = default;
            if (_hull == null) return false;
            if (_posed == null) _posed = _hull.GetComponentInChildren<IHullMeshRenderer>()?.PosedMesh;
            if (_posed == null) return false;
            at = _posed.TransformPoint(_fitting.PositionMeters);
            return true;
        }

        public float ElevationMeters
        {
            get
            {
                IEnvironmentService env = GameServices.Environment;
                float water = env != null ? env.WaterLevelAt(GameServices.Clock?.TotalSeconds ?? 0.0) : 0f;
                return MooringLineMath.BoatCleatElevation(water,
                    MooringLineMath.CleatHeightAboveWaterline(_fitting.PositionMeters.z, _draught));
            }
        }

        private Vector2 At(Vector2 root, float yaw)
        {
            IBoatHullPresenter hull = BoatHullPresenterHost.Resolve(_hull.gameObject);
            float heading = hull != null ? hull.DrawnHeadingDegrees()
                                         : DirectionalBoatSprite.HeadingDegreesFromBow(_hull.up);
            Vector3 p = _fitting.PositionMeters;
            return root + DeckAreaMath.DeckToWorld(new Vector2(p.x, p.y), p.z, heading + yaw,
                hull != null ? hull.BakeElevationDegrees : DeckAreaMath.PlanViewElevationDegrees);
        }
    }
}
