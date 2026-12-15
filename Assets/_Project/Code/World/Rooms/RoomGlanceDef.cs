using System;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>How a room notices people</b>, as data (ADR 0003; rule 6): when someone comes through the door of a
    /// roofed room, some of the people already in it turn head and eyes to the doorway for a moment, each on
    /// their own chance and a little after one another, and now and then a regular at a table raises his mug.
    /// While the band plays, the players now and then glance at the lead or at each other on a bar line, and the
    /// keeper now and then looks over at the stage. Every rule is read by <see cref="RoomGlanceBoard"/>; this
    /// asset holds only the numbers and names.
    ///
    /// <para>One asset, loaded from <c>Resources</c> at <see cref="ResourcesPath"/> (no scene wiring). Works for
    /// any roofed room the cutaway shows; the tavern's band and keeper are named here because they are the first
    /// people with a band to watch.</para>
    ///
    /// <para>Presentation only: nothing here is state or saved, and every choice is a hash of the figure's id
    /// and the game's own clocks (rule 5).</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/World/Room Glances", fileName = "RoomGlances")]
    public sealed class RoomGlanceDef : ScriptableObject
    {
        /// <summary>Where the shipped asset lives under a <c>Resources</c> folder.</summary>
        public const string ResourcesPath = "RoomGlances";

        [Tooltip("Stable id, append-only (room_glances.snake_case).")]
        public string Id = "room_glances.example";

        [Tooltip("Off: nobody glances; every figure looks as it did before this asset existed.")]
        public bool Enabled = true;

        [Header("Someone comes in")]
        [Tooltip("The chance, 0 to 1, that any one person already in the room turns to the door when someone comes " +
                 "through it. Rolled per person and per arrival from their id, so not everyone turns.")]
        [Range(0f, 1f)] public float ArrivalGlanceChance = 0.6f;

        [Tooltip("The least wait, seconds of game flow, between someone crossing the threshold and a person turning.")]
        [Min(0f)] public float StaggerMinSeconds = 0.15f;

        [Tooltip("The most wait, seconds of game flow. Each person's wait falls between the two, from their id, so " +
                 "heads do not turn at once.")]
        [Min(0f)] public float StaggerMaxSeconds = 1.1f;

        [Tooltip("How long the head stays turned to the door once it is there, seconds of game flow.")]
        [Min(0f)] public float GlanceHoldSeconds = 1.8f;

        [Tooltip("How long the head takes to turn there, and again to turn back, seconds of game flow.")]
        [Min(0f)] public float GlanceEaseSeconds = 0.35f;

        [Tooltip("How near the doorway, metres, someone must be the moment they are first under the roof for it to " +
                 "count as coming in (a villager who walks in, the player stepping through). Anyone found inside " +
                 "further from the door than this (waking upstairs, a scene loading) is not an arrival.")]
        [Min(0f)] public float DoorReachMetres = 2.5f;

        [Tooltip("A person not seen for longer than this, seconds of game flow, is judged afresh: where they were " +
                 "before is forgotten, so being found inside after a gap is not a crossing.")]
        [Min(0f)] public float StaleSeconds = 1f;

        [Tooltip("The most a head turns for a glance, degrees either side of straight ahead. Someone whose door is " +
                 "further round than this does not turn (they would have to turn in the seat).")]
        [Range(0f, 180f)] public float MaxYawDegrees = 100f;

        [Tooltip("Clips that pin the head: playing an instrument, pouring. Someone drawing one of these never turns " +
                 "to the door.")]
        public string[] HeadPinnedClips = Array.Empty<string>();

        [Header("A regular raises his mug")]
        [Tooltip("The chance, 0 to 1, that any one eligible person raises their mug at an arrival. At most one does: " +
                 "of those whose roll passes, the lowest roll.")]
        [Range(0f, 1f)] public float MugRaiseChance = 0.5f;

        [Tooltip("The clip played (a skin mesh-state key): the seated toast.")]
        public string MugRaiseClip = "toast";

        [Tooltip("Who may raise a mug: someone drawing one of these clips when the arrival is seen (seated at a " +
                 "table, a mug at hand).")]
        public string[] MugRaiseFromClips = Array.Empty<string>();

        [Header("The band")]
        [Tooltip("The band whose players glance at one another, and whose tavern's keeper glances at the stage. Empty: " +
                 "no band glances.")]
        public TavernBandDef Band;

        [Tooltip("The part the others look to (the fiddle). One of the band's Players.")]
        public NpcBandActivityDef LeadPart;

        [Tooltip("The chance, 0 to 1, that a player glances on any one bar line.")]
        [Range(0f, 1f)] public float PlayerGlanceChancePerBar = 0.15f;

        [Tooltip("Of a player's glances (not the lead's), the share, 0 to 1, that go to the lead; the rest go to " +
                 "another player. The lead's own glances always go to another player.")]
        [Range(0f, 1f)] public float LookAtLeadShare = 0.7f;

        [Tooltip("How long a player's glance lasts from its bar line, in beats of the music.")]
        [Min(0f)] public float PlayerGlanceBeats = 2f;

        [Tooltip("Beats in a bar when no music clock is heard (3 for the waltz); the music's own count otherwise.")]
        [Min(1)] public int FallbackBeatsPerBar = 3;

        [Tooltip("The keeper's glances come in turns of this many seconds of game flow, one roll a turn.")]
        [Min(0.1f)] public float KeeperTurnSeconds = 7f;

        [Tooltip("The chance, 0 to 1, that the keeper glances at the stage in any one turn while the band plays.")]
        [Range(0f, 1f)] public float KeeperGlanceChance = 0.35f;

        [Tooltip("How long the keeper's glance at the stage holds, seconds of game flow (the ease is the arrival's).")]
        [Min(0f)] public float KeeperGlanceSeconds = 1.6f;

        [Tooltip("One line on the asset, for the owner reading the table. Authoring note only.")]
        [TextArea] public string Why = "";

        private static RoomGlanceDef s_shipped;
        private static bool s_looked;

        /// <summary>The shipped asset, loaded once from Resources; null when none ships.</summary>
        public static RoomGlanceDef Shipped
        {
            get
            {
                if (!s_looked)
                {
                    s_looked = true;
                    s_shipped = Resources.Load<RoomGlanceDef>(ResourcesPath);
                }
                return s_shipped;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_shipped = null;
            s_looked = false;
        }

        /// <summary>True when <paramref name="clip"/> is one of <paramref name="clips"/> (ordinal).</summary>
        public static bool Names(string[] clips, string clip)
        {
            if (clips == null || string.IsNullOrEmpty(clip)) return false;
            for (int i = 0; i < clips.Length; i++)
                if (string.Equals(clips[i], clip, StringComparison.Ordinal)) return true;
            return false;
        }

        /// <summary>True when <paramref name="clip"/> pins the head.</summary>
        public bool PinsHead(string clip) => Names(HeadPinnedClips, clip);

        /// <summary>True when someone drawing <paramref name="clip"/> may raise a mug.</summary>
        public bool MayRaiseMugFrom(string clip) => Names(MugRaiseFromClips, clip);
    }
}
