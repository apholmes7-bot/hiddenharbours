using System;
using System.Collections.Generic;

namespace HiddenHarbours.Core
{
    [Serializable]
    public sealed class RoadVehicleRowDto
    {
        public string VehicleInstanceId = "";
        public string Region = "";
        public float X, Y, Bearing;
    }

    public static class RoadVehicleRows
    {
        public static RoadVehicleRowDto Find(SaveData save, string id)
        {
            if (save?.RoadVehicles == null || string.IsNullOrEmpty(id)) return null;
            foreach (var row in save.RoadVehicles)
                if (row?.VehicleInstanceId == id) return row;
            return null;
        }

        public static void Write(SaveData save, string id, string region, float x, float y, float bearing)
        {
            if (save == null || string.IsNullOrEmpty(id) || string.IsNullOrEmpty(region)) return;
            var row = Find(save, id);
            if (row == null)
            {
                row = new RoadVehicleRowDto { VehicleInstanceId = id };
                (save.RoadVehicles ??= new List<RoadVehicleRowDto>()).Add(row);
            }
            row.Region = region;
            row.X = x;
            row.Y = y;
            row.Bearing = bearing;
        }

        private static bool Finite(float n) => !float.IsInfinity(n) && !float.IsNaN(n);

        public static void Heal(SaveData save)
        {
            var rows = save.RoadVehicles ??= new List<RoadVehicleRowDto>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            rows.RemoveAll(r => r == null || string.IsNullOrEmpty(r.VehicleInstanceId) ||
                string.IsNullOrEmpty(r.Region) || !Finite(r.X) || !Finite(r.Y) ||
                !Finite(r.Bearing) || !seen.Add(r.VehicleInstanceId));
        }
    }
}
