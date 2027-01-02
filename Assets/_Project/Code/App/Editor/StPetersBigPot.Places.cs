#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// Where people stand, sit and walk at The Big Pot: Ginny's three places behind the counter, the eight chairs, the
    /// door yard her guests come up to and the footpath from her own gate. All of it in the room's own metres
    /// (<see cref="CafeDef"/> for the chairs), so a moved table moves its guests.
    /// </summary>
    public static partial class StPetersBigPot
    {
        const string P = "station.st_peters.big_pot_";
        public const string StationRange = P + "range", StationCounter = P + "counter", StationSink = P + "sink",
                            StationWindowWest = P + "window_west", StationWindowEast = P + "window_east",
                            StationDoorWest = P + "door_west", StationDoorEast = P + "door_east",
                            StationBigWest = P + "big_west", StationBigWestBack = P + "big_west_back",
                            StationBigEast = P + "big_east", StationBigEastBack = P + "big_east_back";

        /// <summary>The chairs, table by table in the order <see cref="CafeDef.Tables"/> has them.</summary>
        public static readonly string[] SeatStations =
        {
            StationWindowWest, StationWindowEast, StationDoorWest, StationDoorEast,
            StationBigWest, StationBigWestBack, StationBigEast, StationBigEastBack,
        };

        public static readonly string[] StationIds = new[] { StationRange, StationCounter, StationSink }.Concat(SeatStations).ToArray();

        /// <summary>On the stone walk, a stride before the step.</summary>
        public static readonly Vector2 Dooryard = new Vector2(70.156f, 1.2f);

        public const string FootpathPath = "Assets/_Project/Data/Terrain/StPetersPlan/Path_GinnysCafeWalk.asset";

        /// <summary>Where the way off the footpath meets the stone walk.</summary>
        static readonly Vector2 OntoTheWalk = new Vector2(Dooryard.x, -0.4f);

        /// <summary>The points of the drawn footpath past the lamp post, where it runs out into the road.</summary>
        const int FootpathIntoTheRoad = 3;

        /// <summary>From Ginny's gate out past her split rail, down between the aspen and the maple behind the cafe, round
        /// the sign and up the stone walk, on the very line that is painted on the ground. Hers, and the way of anyone
        /// whose own way to the cafe it shortens.</summary>
        public static Vector2[] FootpathBends
        {
            get
            {
                Vector2[] drawn = AssetDatabase.LoadAssetAtPath<PathDef>(FootpathPath).Points;
                return drawn.Skip(1).Take(drawn.Length - 1 - FootpathIntoTheRoad).Append(OntoTheWalk).ToArray();
            }
        }

        // The room's ways, metres from its middle, over free squares only: along behind the front tables, and up the
        // west side between the pot and the big table, round the end of the counter.
        const float InsideDoorEast = 2.16f, FrontAisleNorth = -2f, PastThePotEast = -1.75f,
                    KitchenNorth = 1.9f, BigTableEastEast = 1f, BigTableWestEast = -1.55f;

        public readonly struct Place
        {
            public readonly string Id, Why;
            public readonly Vector2 Position;
            public readonly float Heading;
            public readonly Vector2[] Way;
            public Place(string id, Vector2 position, float heading, string why, Vector2[] way)
            {
                Id = id; Position = position; Heading = heading; Why = why; Way = way;
            }
        }

        /// <summary>A spot on the drawn floor, world.</summary>
        static Vector2 Floor(float east, float north, float lift) => Site + At(east, north) + new Vector2(0f, lift);

        public static IReadOnlyList<Place> Places()
        {
            var def = AssetDatabase.LoadAssetAtPath<CafeDef>(DefPath);
            float lift = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath).GetComponent<CafeHouse>().FloorLift;
            Vector2 F(float e, float n) => Floor(e, n, lift);
            Vector2[] kitchen =
            {
                F(InsideDoorEast, FrontAisleNorth), F(PastThePotEast, FrontAisleNorth), F(PastThePotEast, KitchenNorth),
            };
            var all = new List<Place>
            {
                new Place(StationRange, F(1.05f, 2.3f), 0f, "at the range, the big pot and the oven to mind",
                          kitchen.Append(F(1.05f, KitchenNorth)).ToArray()),
                new Place(StationCounter, F(0.75f, 1.55f), 180f, "behind the counter, looking down the room to the door",
                          kitchen.Append(F(0.75f, KitchenNorth)).ToArray()),
                new Place(StationSink, F(0.02f, 2.4f), 0f, "at the sink with the day's bowls",
                          kitchen.Append(F(0.02f, KitchenNorth)).ToArray()),
            };
            int i = 0;
            foreach (CafeTable t in def.Tables)
                foreach (CafeSeat s in t.Seats)
                {
                    Vector2 chair = t.Position + s.FromTable, seat = F(chair.x, chair.y);
                    bool front = chair.y < FrontAisleNorth;
                    float beside = s.FromTable.x > 0f ? BigTableEastEast : BigTableWestEast;
                    // Into a chair from its open side; one with another chair before it is come at from behind.
                    bool open = !t.Seats.Any(o => Mathf.Abs(o.FromTable.x - s.FromTable.x) < 0.1f && o.FromTable.y < s.FromTable.y - 0.1f);
                    Vector2[] way = front || open
                        ? new[] { F(InsideDoorEast, FrontAisleNorth), F(chair.x, FrontAisleNorth) }
                        : new[] { F(InsideDoorEast, FrontAisleNorth), F(beside, FrontAisleNorth), F(beside, chair.y) };
                    all.Add(new Place(SeatStations[i++], seat, s.HeadingDegrees, $"a chair at The Big Pot's {t.Id} table", way));
                }
            return all;
        }
    }
}
#endif
