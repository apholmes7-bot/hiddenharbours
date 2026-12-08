#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.App.Editor
{
    public static partial class RoomFixturePlan
    {
        /// <summary>The light keepers' house: its door is on the side wall facing the tower, east.</summary>
        public const Compass LightKeepersHouseDoor = Compass.East;

        public const string LightKeepersHouseKey = "light_keepers_house";

        /// <summary>The house's place in the scene: the light station step's instance of the prefab.</summary>
        public const string LightKeepersHouseBuilding = "stp_ne_light/KeepersHouse";

        // A light station kept in the 1980s and 90s: a fridge, a sink and a counter along the kitchen's north wall
        // and the range backed onto the chimney breast's west face, where the sheet draws its stovepipe thimble; no
        // microwave (the kettle lives on the range). The bathroom is the house's north-east room: the bath under its
        // north wall, the basin on the kitchen partition and the toilet on the east wall. The frame is the plan's:
        // door at +y (east), +x to the left coming in (south), so the kitchen and the bathroom are at -x. Inside faces
        // x +-3.80, y +-2.90; the kitchen | bathroom partition at y 0.90, the hall partition at x -1.00 with the
        // bathroom's doorway y 2.10 .. 2.90 in it (StPetersInteriors). These rows are stood inside the house's prefab
        // (InPrefab), not by the scene step.
        static IEnumerable<Row> LightKeepersHouseRows()
        {
            const string key = LightKeepersHouseKey, root = StPetersLayerRefresh.LightStationRootName;
            const string building = LightKeepersHouseBuilding, room = "keepersHouse";
            const string plan = StPetersInteriors.LightKeepersHousePlanKey;
            const string prefab = LightStationInteriors.PrefabPath;
            Compass door = LightKeepersHouseDoor;
            yield return new Row(key, root, building, room, plan, 0, Kind.Fridge, new Vector2(-3.46f, -1.80f), door, Wall.Right, inPrefab: prefab);
            yield return new Row(key, root, building, room, plan, 0, Kind.KitchenSink, new Vector2(-3.50f, -0.84f), door, Wall.Right, inPrefab: prefab);
            yield return new Row(key, root, building, room, plan, 0, Kind.PrepCounter, new Vector2(-3.50f, 0.35f), door, Wall.Right, inPrefab: prefab);
            yield return new Row(key, root, building, room, plan, 0, Kind.Stove, new Vector2(-1.80f, -0.60f), door, Wall.Front, inPrefab: prefab);
            yield return new Row(key, root, building, room, plan, 0, Kind.Bath, new Vector2(-3.425f, 1.78f), door, Wall.Right, inPrefab: prefab);
            yield return new Row(key, root, building, room, plan, 0, Kind.BathroomSink, new Vector2(-2.60f, 1.185f), door, Wall.Back, inPrefab: prefab);
            yield return new Row(key, root, building, room, plan, 0, Kind.Toilet, new Vector2(-2.60f, 2.55f), door, Wall.Front, inPrefab: prefab);
        }

        /// <summary>The bathroom is a room of its own: the north-east corner behind the hall partition, its
        /// doorway in that partition (x = -1.00) from y 2.10 to 2.90.</summary>
        static Closet LightKeepersHouseCloset() =>
            new Closet(LightKeepersHouseKey, 0, new Rect(-KeepersW * 0.5f, 0.90f, KeepersW * 0.5f - 1.00f, KeepersL * 0.5f - 0.90f),
                       StPetersInteriors.KeepersBathDoorY0, StPetersInteriors.KeepersInsideY);
    }
}
#endif
