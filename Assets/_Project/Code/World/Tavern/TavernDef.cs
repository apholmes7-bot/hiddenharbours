using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>A tavern, as data</b> (owner 2026-12-03: "a place for villagers to congregate at night and some
    /// through the day, its open 12-12"). One asset per tavern, keyed by a stable, append-only
    /// <see cref="Id"/> (<c>tavern.snake_case</c>).
    ///
    /// <para>It holds the opening hours every other piece reads: the door (<see cref="TavernDoor"/>), the
    /// lit front (its <see cref="StoreFrontDef"/> carries the same hours, held together by a content test)
    /// and the villagers' days (their tavern blocks sit inside these hours, checked by the routine tests).
    /// Nothing is sold and nothing here is state or saved: open or closed is worked out from the clock
    /// each time (rule 5).</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/World/Tavern", fileName = "Tavern")]
    public sealed class TavernDef : ScriptableObject
    {
        /// <summary>Stable id, <c>tavern.snake_case</c>. Append-only.</summary>
        public string Id = "tavern.example";

        [Tooltip("The region the tavern stands in (region.snake_case).")]
        public string RegionId = "";

        [Tooltip("The name of the tavern's GameObject in its region scene (the one carrying its BuildingInterior).")]
        public string BuildingName = "tavern";

        [Tooltip("The tavern's name as the player sees it, the same words its board over the door is painted with. " +
                 "St Peters' is the owner's (2026-12-03): The Dory & Lantern. BuildingName stays the scene object's name.")]
        public string DisplayName = "";

        [Tooltip("Hour of the day (0 to 24) the door opens. The owner's 2026-12-03 ruling: noon.")]
        [Range(0f, 24f)] public float OpensHour = 12f;

        [Tooltip("Hour of the day (0 to 24) the door closes. 24 is midnight. A closing hour below the " +
                 "opening hour means it stays open past midnight.")]
        [Range(0f, 24f)] public float ClosesHour = 24f;

        [Tooltip("How often, in real seconds, the door looks at the clock. A slow check: the hour moves far " +
                 "slower than this.")]
        [Min(0.1f)] public float CheckRealSeconds = 1f;

        [Tooltip("Hour of the day (0 to 24) the barroom's lamps and the lit windows come on while it is open: " +
                 "dusk, before the shared sunset. Its store front's LitFromHour carries the same hour (a content " +
                 "test holds the two together). After the shared sunset they are lit regardless, while open.")]
        [Range(0f, 24f)] public float LampsLitFromHour = 20.5f;

        [Tooltip("How bright each wall lamp's glow is over the village light preset it is built from (1 = the " +
                 "preset's own brightness). Read when the tavern prefab is built.")]
        [Min(0f)] public float LampGlowIntensityScale = 0.3f;

        [Tooltip("How far each wall lamp's light reaches across the barroom floor, metres. Read when the tavern " +
                 "prefab is built.")]
        [Min(0f)] public float LampGlowReachMetres = 6f;

        [Tooltip("How bright each of the two side-wall lamps at the door end is over the same village light " +
                 "preset (1 = the preset's own brightness). They light the front tables and the faces of the people " +
                 "at them, which the back-wall lamps behind those people cannot. Read when the tavern prefab is built.")]
        [Min(0f)] public float FrontLampGlowIntensityScale = 1.2f;

        [Tooltip("How far each door-end side-wall lamp's light reaches across the floor, metres. Read when the " +
                 "tavern prefab is built.")]
        [Min(0f)] public float FrontLampGlowReachMetres = 7f;

        [Tooltip("The colour of the barroom's window glass seen from inside while the lamps are lit: dark night " +
                 "glass, where the room's art paints the pale sky of the day. The glass's own sheen is kept over it. " +
                 "Only the store front's lit windows glow, and only from outside. Read when the tavern prefab is built.")]
        public Color NightGlassColour = new Color(0.08f, 0.10f, 0.14f, 1f);

        [Header("The keeper (an owner question: who keeps the bar, and how they look)")]
        [Tooltip("Off until the owner names and dresses a keeper: the bar stands unstaffed and no villager " +
                 "is sent behind it. Turning it on without a keeper below is a content-test failure.")]
        public bool KeeperStaffed;

        [Tooltip("Who keeps the bar, once the owner has chosen. Empty while KeeperStaffed is off.")]
        public NpcDef Keeper;

        [Tooltip("One line on the place, for the owner reading the table. Authoring note only.")]
        [TextArea] public string Why;

        /// <summary>True from <paramref name="opensHour"/> up to, not including, <paramref name="closesHour"/>;
        /// a closing hour below the opening hour wraps past midnight.</summary>
        public static bool IsOpenAt(float hourOfDay, float opensHour, float closesHour)
        {
            if (closesHour >= opensHour) return hourOfDay >= opensHour && hourOfDay < closesHour;
            return hourOfDay >= opensHour || hourOfDay < closesHour;
        }

        /// <summary>True when this tavern is open at <paramref name="hourOfDay"/>.</summary>
        public bool IsOpenAt(float hourOfDay) => IsOpenAt(hourOfDay, OpensHour, ClosesHour);

        /// <summary>True when the lamps are lit at <paramref name="hourOfDay"/>: open, and dusk
        /// (<see cref="LampsLitFromHour"/>) or the shared sky's night.</summary>
        public bool LampsLitAt(float hourOfDay, bool skyNight)
            => IsOpenAt(hourOfDay) && StoreFrontDef.IsLitAt(hourOfDay, skyNight, LampsLitFromHour);
    }
}
