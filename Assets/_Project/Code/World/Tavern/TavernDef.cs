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

        [Header("The backroom and the keeper's flat (owner 2026-12-03: a backroom, an apartment above)")]
        [Tooltip("How bright the backroom's wall lamp is over the same village light preset. It is lit with the " +
                 "barroom's lamps. Read when the tavern prefab is built.")]
        [Min(0f)] public float BackroomLampGlowIntensityScale = 0.6f;

        [Tooltip("The most the backroom lamp's light reaches, metres. The builder takes the less of this and the " +
                 "distance to the room's own walls, so the pool never lights the ground outside. Read when the " +
                 "tavern prefab is built.")]
        [Min(0f)] public float BackroomLampGlowReachMetres = 4f;

        [Tooltip("How bright each of the flat's wall lamps is over the same village light preset. Read when the " +
                 "tavern prefab is built.")]
        [Min(0f)] public float FlatLampGlowIntensityScale = 0.6f;

        [Tooltip("The most each of the flat's lamps reaches, metres; capped by the flat's walls as above. Read when " +
                 "the tavern prefab is built.")]
        [Min(0f)] public float FlatLampGlowReachMetres = 4f;

        [Tooltip("Hour after midnight (0 to 12) the flat's lamps and its lit front windows go out: the keeper has " +
                 "shut the bar at ClosesHour and gone up to bed. They come on again at LampsLitFromHour (or the " +
                 "shared sky's night) in the evening, whether or not the bar is open.")]
        [Range(0f, 12f)] public float FlatLampsOutHour = 0.75f;

        [Header("The hearth and the lit windows on the ground outside (the evening light, pass 1)")]
        [Tooltip("Where the hearth's light stands on the barroom floor, metres from the ground floor's centre (the " +
                 "frame the furniture stands in): just east of the stone hearth on the west wall. Lit with the lamps, " +
                 "on the Lantern preset, so it carries the flame's flicker. Read when the tavern's evening-light step runs.")]
        public Vector2 HearthGlowOffset = new Vector2(-4.95f, 1.2f);

        [Tooltip("How bright the hearth's light is over the Lantern preset (1 = the preset).")]
        [Min(0f)] public float HearthGlowIntensityScale = 1.8f;

        [Tooltip("How far the hearth's light reaches across the floor, metres.")]
        [Min(0f)] public float HearthGlowReachMetres = 2.6f;

        [Tooltip("How high over the floor the fire's light comes from, metres: it shapes the pool on the floor.")]
        [Min(0f)] public float HearthGlowHeightMetres = 0.5f;

        [Tooltip("Does the hearth's light throw people's shadows? Off keeps the lamp-shadow budget for the lamps.")]
        public bool HearthCastsShadows;

        [Tooltip("How bright each lit ground-floor window's pool on the ground outside is over the Window Glow preset.")]
        [Min(0f)] public float WindowPoolIntensityScale = 1.4f;

        [Tooltip("How far each window's pool reaches across the ground, metres. Small enough that the ground between " +
                 "two windows stays dark.")]
        [Min(0f)] public float WindowPoolReachMetres = 0.9f;

        [Tooltip("Lit glass closer than this, metres, is one window (the shared window-spill clustering).")]
        [Min(0f)] public float WindowPoolMergeMetres = 0.5f;

        [Tooltip("The fewest lit texels a window needs to throw a pool: the door's small panes fall under it.")]
        [Min(1)] public int WindowPoolMinPixels = 400;

        [Tooltip("The most window pools the front throws.")]
        [Min(1)] public int WindowPoolMaxCount = 6;

        [Tooltip("The picture alpha above which a texel is drawn (the shell's silhouette, the delivery door over a window).")]
        [Range(0f, 1f)] public float WindowPoolAlphaThreshold = 0.5f;

        [Tooltip("Do the window pools throw shadows? Off: steady pools of light, no shadow slots spent.")]
        public bool WindowPoolsCastShadows;

        [Header("The light through the open front door (its leaf: DoorLeaf, timed by its DoorLeafDef)")]
        [Tooltip("How bright the barroom's light falling out of the open door onto the step is over the Window Glow " +
                 "preset the window pools burn. Lit only while the door is open and the lamps are.")]
        [Min(0f)] public float DoorSpillIntensityScale = 1.6f;

        [Tooltip("How far the light out of the open door reaches across the step and the ground before it, metres.")]
        [Min(0f)] public float DoorSpillReachMetres = 1.3f;

        [Tooltip("How far out from the threshold, metres (the building's own ground metres), the light's foot stands. " +
                 "A window glow lights only the ground in front of its foot (Resources/LampMounts, the window spill's " +
                 "wall line), and the step's top is drawn above its own ground by its height, so a NEGATIVE value, the " +
                 "foot back inside the doorway, is what lets the light start at the door as drawn instead of halfway " +
                 "down the step.")]
        [Range(-2f, 2f)] public float DoorSpillOutMetres = 0.6f;

        [Tooltip("How high over the ground the light comes from, metres: the middle of the doorway it pours out of.")]
        [Min(0f)] public float DoorSpillHeightMetres = 1.0f;

        [Header("The post lantern by the step (painted with the house; its glass is the shell's porch light)")]
        [Tooltip("How far the post lantern's light reaches across the step, the door and the road, metres. The " +
                 "island's lantern posts reach 3.6; the tavern's reaches a little further (4.2) so its door is in the " +
                 "light, not at the pool's soft rim. Read when the tavern's evening-light step runs.")]
        [Min(0f)] public float PostLanternReachMetres = 3.6f;

        [Tooltip("How bright the post lantern is over the Hung Lantern preset the island's lantern posts burn " +
                 "(1 = the preset, as theirs).")]
        [Min(0f)] public float PostLanternIntensityScale = 1f;

        [Tooltip("Does the post lantern throw people's shadows, as the island's lantern posts do? Off at the tavern: " +
                 "it stands close to the front wall, and a person on the step threw a long streak up the wall and " +
                 "the door frame.")]
        public bool PostLanternCastsShadows;

        [Header("Visiting the flat (owner 2026-12-04: once the player has a relationship with the keeper)")]
        [Tooltip("How well the player must stand with the keeper before the stair takes him up to the flat. The " +
                 "owner named no tier; Acquaintance (says hello by name) is the first warm one. The keeper and his " +
                 "own day are never held by it.")]
        public HiddenHarbours.Core.RelationshipStage FlatOpensAtStage = HiddenHarbours.Core.RelationshipStage.Acquaintance;

        [Tooltip("What the stair says when it will not take the player up yet. Empty for silence.")]
        public string FlatClosedLine = "That's the keeper's own place up there. Not without being asked.";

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

        /// <summary>True when a player standing at <paramref name="stage"/> with the keeper may go up to the
        /// flat: at or warmer than <see cref="FlatOpensAtStage"/>.</summary>
        public bool FlatOpenTo(HiddenHarbours.Core.RelationshipStage stage) => stage >= FlatOpensAtStage;

        /// <summary>True when this tavern is open at <paramref name="hourOfDay"/>.</summary>
        public bool IsOpenAt(float hourOfDay) => IsOpenAt(hourOfDay, OpensHour, ClosesHour);

        /// <summary>True when the lamps are lit at <paramref name="hourOfDay"/>: open, and dusk
        /// (<see cref="LampsLitFromHour"/>) or the shared sky's night.</summary>
        public bool LampsLitAt(float hourOfDay, bool skyNight)
            => IsOpenAt(hourOfDay) && StoreFrontDef.IsLitAt(hourOfDay, skyNight, LampsLitFromHour);

        /// <summary>True when the keeper's flat is lit at <paramref name="hourOfDay"/>: from dusk (or the shared
        /// sky's night) in the evening until <see cref="FlatLampsOutHour"/> after midnight, then dark through the
        /// small hours and the morning (<see cref="StoreFrontPiece.NoonHour"/>), open or shut. The front's lit
        /// upper windows go out at the same hour (<see cref="StoreFrontPiece.NightUntilHour"/>).</summary>
        public bool FlatLitAt(float hourOfDay, bool skyNight)
            => !StoreFrontPiece.PutOutAt(hourOfDay, FlatLampsOutHour)
               && StoreFrontDef.IsLitAt(hourOfDay, skyNight, LampsLitFromHour);
    }
}
