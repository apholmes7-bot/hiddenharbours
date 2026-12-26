using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>What a sign on the local map stands for. It picks the small drawing beside the words.
    /// Append-only: the numbers are serialized.</summary>
    public enum LocalPlaceKind
    {
        House = 0,
        Store = 1,
        Buyer = 2,
        Tavern = 3,
        Hall = 4,
        BoatYard = 5,
        Fuel = 6,
        Post = 7,
        Church = 8,
        Light = 9,
        Washroom = 10,
        Bed = 11,
        School = 12,
        Wharf = 13,
        Works = 14,
        PhotoStudio = 15,
        /// <summary>A building nobody uses any more.</summary>
        Ruin = 16,
        Meals = 17,
        Office = 18,
        Camp = 19,
        Lodging = 20,
        Golf = 21,
    }

    /// <summary>
    /// <b>One named place of a region, for the local map</b>: a hall, a school, a church, a wharf. One asset a
    /// place. It says which object of the region's scene it is and what people call it; where it stands is read
    /// from that object when the map is drawn, so it is never typed here.
    ///
    /// <para>A place that already has a name of its own in data (a shop's seller, a tavern, a lighthouse, a bed)
    /// needs no asset: the map reads that name where it is.</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/World/Local Place", fileName = "place")]
    public sealed class LocalPlaceDef : ScriptableObject
    {
        /// <summary>Stable id, <c>place.snake_case</c>. Append-only.</summary>
        public string Id;

        /// <summary>The region whose scene holds it.</summary>
        public string RegionId;

        [Tooltip("The object in the region's scene, as its path from the root: IslandVillage/school.")]
        public string SceneObject;

        public LocalPlaceKind Kind;

        [Tooltip("What people call it, as it is written on the map. Left empty, its sign stands there without words: for a place whose name another one already has.")]
        public string Name;
    }
}