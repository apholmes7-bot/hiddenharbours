using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    /// <summary>
    /// Where one placed vehicle or trailer stands, kept in the save's vehicle rows under her own key. She starts at
    /// her scene spot; a game with a row for her puts her there. The row is written at every save and when her region
    /// is switched off, so a save made a region away holds where she was left.
    /// </summary>
    internal sealed class KeptPlace
    {
        private const float HomeToleranceMetres = 0.01f, HomeToleranceDegrees = 0.1f;

        private readonly Transform _who;
        private readonly string _id, _region;
        private readonly Vector3 _home;
        private readonly Quaternion _homeRotation;
        private SaveData _from;   // the game she was last put in place from

        internal KeptPlace(Transform who, string id, string region)
        {
            _who = who;
            _id = id;
            _region = region;
            _home = who.position;
            _homeRotation = who.rotation;
        }

        internal static bool Keeps(string id, string region) => !string.IsNullOrEmpty(id) && !string.IsNullOrEmpty(region);

        /// <summary>Put her where the game being played has her. True when that is a row and not her scene spot.</summary>
        internal bool Restore()
        {
            _from = GameServices.Save?.Current;
            RoadVehicleRowDto row = RoadVehicleRows.Find(_from, _id);
            bool here = row != null && row.Region == _region;
            _who.SetPositionAndRotation(here ? new Vector3(row.X, row.Y, _home.z) : _home,
                                        here ? Quaternion.Euler(0, 0, row.Bearing) : _homeRotation);
            return here;
        }

        /// <summary>False until she has been placed from the game now being played: that first time it is being read.</summary>
        internal bool IsFromTheGamePlayed => _from != null && ReferenceEquals(_from, GameServices.Save?.Current);

        internal void PutHome() => _who.SetPositionAndRotation(_home, _homeRotation);

        internal void Write()
        {
            SaveData save = GameServices.Save?.Current;
            // Never moved: no row, so a placement moved by a later version of the world is still followed.
            bool atHome = ((Vector2)(_who.position - _home)).sqrMagnitude < HomeToleranceMetres * HomeToleranceMetres
                          && Quaternion.Angle(_who.rotation, _homeRotation) < HomeToleranceDegrees;
            if (atHome && RoadVehicleRows.Find(save, _id) == null) return;
            RoadVehicleRows.Write(save, _id, _region, _who.position.x, _who.position.y, _who.eulerAngles.z);
        }

        /// <summary>Her region is being switched off. Only for the game she was placed from: a game begun or loaded
        /// since must not be given another game's parking.</summary>
        internal void WriteOnLeaving()
        {
            if (IsFromTheGamePlayed) Write();
        }
    }
}
