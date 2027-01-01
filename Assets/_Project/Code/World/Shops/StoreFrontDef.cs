using System;
using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>One thing outside a store: its name board or a lamp on its face, or a display put out while it is open.</summary>
    [Serializable]
    public sealed class StoreFrontPiece
    {
        /// <summary>Stable piece id, <c>front.snake_case</c>, unique in its store. Append-only.</summary>
        public string Id;

        /// <summary>The picture, pivoted at its bottom centre (where it stands on the ground).</summary>
        public Sprite Sprite;
        [Range(0f, 1f)] public float Opacity = 1f;

        /// <summary>Where it stands, in world metres from the building's ground point (its transform).</summary>
        public Vector2 Offset;

        /// <summary>The draw order among the village props: the village's Y sort (1202 less 4 a metre of the
        /// world height it stands at), written here so nothing reads the Art module.</summary>
        public int SortingOrder;

        /// <summary>Out only while the store is open, and put away when it closes. Off for the sign.</summary>
        public bool OnlyWhileOpen;

        /// <summary>Fixed to the building's face (the name board, its lamps): hidden while the player is
        /// inside, when the wall itself is taken away to show the room.</summary>
        public bool HideWhileInside;

        /// <summary>A lamp: it gives light at <see cref="GlowOffset"/> once it is dark, through the village's
        /// one lamp look (the dark gate every village lamp has; nothing here reads the clock for it).</summary>
        public bool Glows;

        /// <summary>Where the light comes from, metres from the piece's foot (the bulb under the shade).</summary>
        public Vector2 GlowOffset;

        /// <summary>The lamp's colour.</summary>
        public Color GlowColor = new Color(1f, 0.84f, 0.58f, 1f);

        /// <summary>How far round the bulb it lights, metres.</summary>
        [Min(0f)] public float GlowRangeMetres = 1.25f;

        /// <summary>How bright, on the village lamp look's own scale (1 = as bright as it).</summary>
        [Min(0f)] public float GlowIntensity = 1f;

        /// <summary>Optional: the piece as its lamps light it after sunset (the name board under its lamps),
        /// drawn over it above the night's darkness the way a lit window pane is, from sunset to sunrise (the
        /// shared sky's hours, <c>WatchFaceState.NightAt</c>). Same size and pivot as <see cref="Sprite"/>.</summary>
        public Sprite NightSprite;

        /// <summary>A lamp that is put out while the place is closed (the tavern's door lamp after midnight).
        /// Off for every piece authored before it, whose lamps burn all night as they always did.</summary>
        public bool GlowsOnlyWhileOpen;

        /// <summary>A night picture that is put out with the lamps while the place is closed (the tavern's board
        /// after midnight): it shows only while open and lit. Off for every piece authored before it, whose
        /// boards stay lit all night as they always did.</summary>
        public bool NightOnlyWhileOpen;

        /// <summary>A night picture put out after this early-morning hour (0 to 12) and lit again at the evening:
        /// a lamp someone carries up to bed and puts out (the tavern keeper's flat over the barroom). 0 = never put
        /// out early, as every piece authored before it. Out from this hour until <see cref="NoonHour"/>.</summary>
        [Range(0f, 12f)] public float NightUntilHour;

        /// <summary>Where the morning ends for <see cref="NightUntilHour"/>: a picture put out after midnight stays
        /// out until noon, so the dark before dawn does not light it again.</summary>
        public const float NoonHour = 12f;

        /// <summary>True when a night picture with <paramref name="untilHour"/> is put out at
        /// <paramref name="hourOfDay"/>.</summary>
        public static bool PutOutAt(float hourOfDay, float untilHour) =>
            untilHour > 0f && hourOfDay >= untilHour && hourOfDay < NoonHour;

        /// <summary>Optional: the lit picture used instead of <see cref="NightSprite"/> while the store is still
        /// open after dark (its windows lit as well as its board). Same size and pivot. Empty = the one night
        /// picture at every hour of the night. Append-only: a front written before it keeps its meaning.</summary>
        public Sprite NightSpriteWhileOpen;

        /// <summary>Out only while the store is shut, from the closing hour to the opening hour (the sandwich board
        /// turned to its CLOSED side): the other half of <see cref="OnlyWhileOpen"/>, at the same hours. Not both on one piece.
        /// Off for every piece authored before it. Append-only.</summary>
        public bool OnlyWhileClosed;

        /// <summary>Turned or taken in by the keeper's own hand (<see cref="StoreFrontDef.Keeper"/>) rather than by the
        /// clock: it changes at the moment she turns the board, standing at it, on a day she does. Off for every piece
        /// authored before it, which keeps the clock's hours. Append-only.</summary>
        public bool ByKeepersHand;

        /// <summary>Where the piece rides while the keeper carries it in or out (a step of her closing-up names it), from
        /// her feet in metres: x to her right, y ahead of her on the ground, z up the screen to her hands. Unused for a
        /// piece nobody carries. Append-only.</summary>
        public Vector3 CarriedOffset;

        /// <summary>How far above the foot of the piece her two hands hold it (metres).</summary>
        [Min(0f)] public float GripAboveFootMetres;
    }

    /// <summary>
    /// <b>What stands outside a store</b> (owner 2026-11-25: "add a shop sign and maybe a couple displays when
    /// the store is open, when closed these items should not be visible outside"). One asset per store under
    /// <c>Resources/StoreFronts</c>, read by <see cref="StoreFrontsDirector"/>. Dressing only: nothing is sold
    /// from a display, and nothing here is state or saved. Whether the store is open is worked out from the
    /// clock each check (<see cref="IsOpenAt"/>), so a load or a scene change shows the right front at once.
    /// </summary>
    [CreateAssetMenu(menuName = "World/Store Front", fileName = "StoreFront")]
    public sealed class StoreFrontDef : ScriptableObject
    {
        /// <summary>Where these Defs are loaded from (under a Resources folder).</summary>
        public const string ResourcesFolder = "StoreFronts";

        /// <summary>Stable id, <c>storefront.snake_case</c>. Append-only.</summary>
        public string Id;

        /// <summary>The shop (<c>shop.snake_case</c>) this front belongs to. Its island shelves carry the same
        /// hours (a content test holds the two together).</summary>
        public string ShopId;

        /// <summary>The name of the building's GameObject in its region scene (the one carrying its
        /// <see cref="BuildingInterior"/>).</summary>
        public string BuildingName;

        [Tooltip("Hour of the day (0 to 24) the store opens and the displays go out. The same as the store's " +
                 "island shelves' OpensHour.")]
        [Range(0f, 24f)] public float OpensHour = 7f;

        [Tooltip("Hour of the day the store closes and the displays come in. The same as the store's island " +
                 "shelves' ClosesHour.")]
        [Range(0f, 24f)] public float ClosesHour = 19f;

        [Tooltip("How often, in real seconds, the front looks at the clock. A slow check: the hour moves far " +
                 "slower than this.")]
        [Min(0.1f)] public float CheckRealSeconds = 1f;

        [Tooltip("The draw order of a piece's lit night picture: over the day/night darkness (32760), as a lit " +
                 "window pane is, and just under the lamps' own glow (32767).")]
        public int NightSortingOrder = 32765;

        [Tooltip("Optional: the hour (0 to 24) this place lights its lit night pictures (its windows, its board) " +
                 "before the shared sunset, from dusk. 0 keeps the shared sky's sunset to sunrise, as every front " +
                 "authored before it does. The pictures still show only while their piece is out.")]
        [Range(0f, 24f)] public float LitFromHour;

        [Tooltip("The material the pieces draw with (the village props' lit sprite material). Optional.")]
        public Material Material;

        [Tooltip("Optional: who keeps the store and turns its board by hand. On a day her routine has a block that " +
                 "turns this front's board (an NpcStoreBoardActivityDef naming this Id), the pieces marked 'by keeper's " +
                 "hand' change at the moment she does; otherwise, and for a store with nobody named, at the hours above.")]
        public NpcDef Keeper;

        /// <summary>The name board, its lamps and the displays.</summary>
        public List<StoreFrontPiece> Pieces = new List<StoreFrontPiece>();

        /// <summary>True from the opening hour up to, not including, the closing hour. Every hour outside that is
        /// shut, the small hours after midnight included.</summary>
        public static bool IsOpenAt(float hourOfDay, float opensHour, float closesHour)
            => hourOfDay >= opensHour && hourOfDay < closesHour;

        /// <summary>True when this store is open at <paramref name="hourOfDay"/>.</summary>
        public bool IsOpenAt(float hourOfDay) => IsOpenAt(hourOfDay, OpensHour, ClosesHour);

        /// <summary>
        /// True when the board reads OPEN at <paramref name="hourOfDay"/>, given the hours its keeper turns it today:
        /// to OPEN at <paramref name="turnedOpenAt"/> and to CLOSED at <paramref name="turnedClosedAt"/>. Either one NaN
        /// (no turn by hand today) falls back to that end's clock hour. Pure.
        /// </summary>
        public static bool IsOpenByHandAt(float hourOfDay, float opensHour, float closesHour,
                                          float turnedOpenAt, float turnedClosedAt)
            => IsOpenAt(hourOfDay, float.IsNaN(turnedOpenAt) ? opensHour : turnedOpenAt,
                        float.IsNaN(turnedClosedAt) ? closesHour : turnedClosedAt);

        /// <summary>True when the lit night pictures should show at <paramref name="hourOfDay"/>, given whether
        /// the shared sky calls it night: night, or past <paramref name="litFromHour"/> when that is set.</summary>
        public static bool IsLitAt(float hourOfDay, bool skyNight, float litFromHour)
            => skyNight || (litFromHour > 0f && hourOfDay >= litFromHour);

        /// <summary>True when this front's lit night pictures should show.</summary>
        public bool IsLitAt(float hourOfDay, bool skyNight) => IsLitAt(hourOfDay, skyNight, LitFromHour);
    }
}
