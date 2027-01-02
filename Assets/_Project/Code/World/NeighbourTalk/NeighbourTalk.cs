using System;
using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// The order lines are weighed in, first to last. A line is not given a rank by hand: it follows from what
    /// the line asks for (<see cref="NeighbourTalk.RankOf"/>).
    /// </summary>
    public enum NeighbourRank
    {
        /// <summary>It speaks of a strong wind: now, coming, or last night's.</summary>
        StrongWind = 0,
        /// <summary>It remembers something he did.</summary>
        Deed = 1,
        /// <summary>It belongs to a day of the week.</summary>
        Day = 2,
        /// <summary>It belongs to an hour, a tide, a sky or a place.</summary>
        Moment = 3,
    }

    /// <summary>
    /// What has been said to him, so nobody repeats himself while there is something else to say. The day of each
    /// line is kept in the save (<see cref="SaveNumberKeys.Said"/>), so a load goes on where the talk was; another
    /// game has heard nothing.
    /// </summary>
    public sealed class NeighbourMemory
    {
        // By player, then by line or person.
        readonly Dictionary<string, Dictionary<string, int>> _said = new Dictionary<string, Dictionary<string, int>>(StringComparer.Ordinal);
        readonly Dictionary<string, HashSet<string>> _met = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        object _session;
        SaveData _save;   // null: a session with no save behind it

        public void BindTo(object session)
        {
            if (ReferenceEquals(session, _session)) return;
            _session = session;
            _save = session as SaveData;
            _said.Clear();
            _met.Clear();
        }

        /// <summary>He has heard the opening of somebody whose <see cref="NpcDef"/> keeps no flag for it.</summary>
        public void Meet(string player, string npcId)
        {
            if (!_met.TryGetValue(player ?? "", out HashSet<string> people)) _met[player ?? ""] = people = new HashSet<string>(StringComparer.Ordinal);
            people.Add(npcId ?? "");
        }

        public bool HasMet(string player, string npcId)
            => _met.TryGetValue(player ?? "", out HashSet<string> people) && people.Contains(npcId ?? "");

        public void Say(string player, string lineId, int day)
        {
            if (!_said.TryGetValue(player ?? "", out Dictionary<string, int> lines)) _said[player ?? ""] = lines = new Dictionary<string, int>(StringComparer.Ordinal);
            lines[lineId ?? ""] = day;
            SaveNumbers.Set(_save, SaveNumberKeys.Said(player, lineId), day);
        }

        /// <summary><paramref name="smallTalkAfterDays"/>: when small talk without a number of its own comes back.</summary>
        public bool MaySay(string player, in NeighbourLine line, int day, int smallTalkAfterDays)
        {
            if (!LastSaid(player, line.Id, out int last)) return true;
            int again = line.AgainAfterDays > 0 ? line.AgainAfterDays : line.SmallTalk ? smallTalkAfterDays : 0;
            return again > 0 && day - last >= again;
        }

        bool LastSaid(string player, string lineId, out int day)
        {
            day = 0;
            if (_said.TryGetValue(player ?? "", out Dictionary<string, int> lines) && lines.TryGetValue(lineId ?? "", out day)) return true;
            if (_save == null || !SaveNumbers.TryGet(_save, SaveNumberKeys.Said(player, lineId), out double kept)) return false;
            day = (int)kept;
            return true;
        }
    }

    /// <summary>
    /// <b>Which line a neighbour says now.</b> In this order: a line about a strong wind; then something the
    /// player did; then the day's line; then one for the hour, the tide or the place. Within a rank the line that
    /// asks for more (and gets it) wins, and two that ask the same are settled by the world number and the day.
    /// A line already said waits while another fits; when nothing is left the usual greeting is said. The same
    /// save at the same moment gives the same line, always.
    /// </summary>
    public static class NeighbourTalk
    {
        public const string PeopleFolder = "NeighbourTalk/People";

        static NeighbourTalkDef[] _people;
        static NeighbourTalkSettings _settings;

        public static NeighbourMemory Memory { get; private set; } = new NeighbourMemory();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Use(null, null);

        /// <summary>Speak from these instead of the ones in Resources (tests). Null = the ones in Resources.</summary>
        public static void Use(NeighbourTalkDef[] people, NeighbourTalkSettings settings)
        {
            _people = people;
            _settings = settings;
            Memory = new NeighbourMemory();
        }

        public static NeighbourTalkDef[] People => _people ??= Resources.LoadAll<NeighbourTalkDef>(PeopleFolder);

        public static NeighbourTalkSettings Settings
            => _settings != null ? _settings
                : _settings = Resources.Load<NeighbourTalkSettings>(NeighbourTalkSettings.ResourcesPath);

        public static NeighbourTalkDef Of(string npcId)
        {
            foreach (NeighbourTalkDef p in People)
                if (p != null && p.Npc != null && string.Equals(p.Npc.Id, npcId, StringComparison.Ordinal)) return p;
            return null;
        }

        /// <summary>Everything about the player the choice may look at.</summary>
        public readonly struct Listener
        {
            public readonly string PlayerKey;
            public readonly ISaveService Save;
            public readonly IFlagStore Flags;
            public readonly float SecondsPerDay;

            public Listener(string playerKey, ISaveService save, IFlagStore flags, float secondsPerDay)
            {
                PlayerKey = playerKey;
                Save = save;
                Flags = flags;
                SecondsPerDay = secondsPerDay;
            }
        }

        public static NeighbourRank RankOf(in NeighbourLine line)
        {
            if (line.When.AsksStrongWind) return NeighbourRank.StrongWind;
            if (line.Needs != null && line.Needs.Length > 0) return NeighbourRank.Deed;
            return line.When.Days != 0 ? NeighbourRank.Day : NeighbourRank.Moment;
        }

        /// <summary>How many things the line asks for.</summary>
        public static int AsksOf(in NeighbourLine line)
            => line.When.Count + (line.Stations != null && line.Stations.Length > 0 ? 1 : 0)
               + (line.Needs != null ? line.Needs.Length : 0);

        /// <summary>Is every word of the line true now? Says nothing of whether it has been said.</summary>
        public static bool Fits(NeighbourTalkDef who, in NeighbourLine line, in TalkMoment moment, string station,
                                in Listener him, NeighbourTalkSettings settings)
        {
            if (string.IsNullOrEmpty(line.Id) || string.IsNullOrWhiteSpace(line.Text)) return false;
            if (line.Stations != null && line.Stations.Length > 0 && !StandsAtOneOf(line.Stations, station)) return false;
            string npcId = who.Npc.Id;
            if (line.Needs != null)
                foreach (NeighbourDeedDef deed in line.Needs)
                    if (deed == null || !IsTheirTurn(deed, npcId, moment.Seed, moment.Day) ||
                        !deed.IsDone(him.Save, him.Flags, npcId, moment.Now, him.SecondsPerDay, settings.MuddyFrom)) return false;
            if (line.Unless != null)
                foreach (NeighbourDeedDef deed in line.Unless)
                    if (deed != null &&
                        deed.IsDone(him.Save, him.Flags, npcId, moment.Now, him.SecondsPerDay, settings.MuddyFrom)) return false;
            return moment.Fits(line.When);
        }

        static bool StandsAtOneOf(string[] stations, string here)
        {
            foreach (string s in stations)
                if (!string.IsNullOrEmpty(here) && string.Equals(s, here, StringComparison.Ordinal)) return true;
            return false;
        }

        /// <summary>
        /// Whose turn it is to speak of a deed. Everybody who has a line about it is put in an order by the world
        /// number, and that order is walked a few people a day, round and round: so twenty people never say it on
        /// one day, and nothing has to be remembered.
        /// </summary>
        public static bool IsTheirTurn(NeighbourDeedDef deed, string npcId, int seed, int day)
        {
            if (deed.SpeakersPerDay <= 0) return true;
            uint mine = TurnKey(deed, npcId, seed);
            int speakers = 0, before = 0;
            foreach (NeighbourTalkDef p in People)
            {
                if (p == null || p.Npc == null || !SpeaksOf(p, deed)) continue;
                speakers++;
                uint key = TurnKey(deed, p.Npc.Id, seed);
                if (key < mine || (key == mine && string.CompareOrdinal(p.Npc.Id, npcId) < 0)) before++;
            }
            int days = (speakers + deed.SpeakersPerDay - 1) / deed.SpeakersPerDay;
            return days <= 1 || before / deed.SpeakersPerDay == (day % days + days) % days;
        }

        static bool SpeaksOf(NeighbourTalkDef p, NeighbourDeedDef deed)
        {
            foreach (NeighbourLine line in p.Lines)
                if (line.Needs != null)
                    foreach (NeighbourDeedDef need in line.Needs)
                        if (ReferenceEquals(need, deed)) return true;
            return false;
        }

        static uint TurnKey(NeighbourDeedDef deed, string npcId, int seed)
            => RoutineSchedule.Finalize(RoutineSchedule.Fold(RoutineSchedule.RoutineSeed(seed, deed.Id), npcId));

        /// <summary>The line for this moment, or -1 when nothing fits that has not been said.</summary>
        public static int Choose(NeighbourTalkDef who, in TalkMoment moment, string station, in Listener him,
                                 NeighbourMemory memory, NeighbourTalkSettings settings)
        {
            if (who == null || who.Npc == null || who.Lines == null || settings == null) return -1;
            int best = -1, bestAsks = 0;
            NeighbourRank bestRank = default;
            uint bestKey = 0;
            for (int i = 0; i < who.Lines.Length; i++)
            {
                NeighbourLine line = who.Lines[i];
                if (memory != null && !memory.MaySay(him.PlayerKey, line, moment.Day, settings.SmallTalkAgainAfterDays)) continue;

                NeighbourRank rank = RankOf(line);
                int asks = AsksOf(line);
                uint key = RoutineSchedule.Finalize(ConversationSchedule.SeedFor(moment.Seed, moment.Day, line.Id));
                if (best >= 0 && !ComesBefore(rank, asks, key, bestRank, bestAsks, bestKey)) continue;
                if (!Fits(who, line, moment, station, him, settings)) continue;
                best = i;
                bestRank = rank;
                bestAsks = asks;
                bestKey = key;
            }
            return best;
        }

        static bool ComesBefore(NeighbourRank rank, int asks, uint key, NeighbourRank thanRank, int thanAsks, uint thanKey)
        {
            if (rank != thanRank) return rank < thanRank;
            if (asks != thanAsks) return asks > thanAsks;
            return key < thanKey;
        }

        // ---- in a conversation ----------------------------------------------------------------------

        /// <summary>
        /// Put today's line into a talk. <paramref name="greeting"/> is what the person says from the
        /// <see cref="DialogueDef"/>, and <paramref name="lines"/> the same with any task's words after it. The
        /// line is said in the greeting's place, and a task's words always come before it. Hands back
        /// <paramref name="lines"/> untouched at a first meeting and when nothing fits.
        /// </summary>
        public static string[] WithLine(Interactable it, bool metBefore, string[] greeting, string[] lines,
                                        string playerKey, ISaveService save, IFlagStore flags, out Action whenHeard)
        {
            whenHeard = null;
            NpcDef npc = it.Npc;
            NeighbourMemory memory = Memory;
            memory.BindTo(save?.Current);
            if (!metBefore)
            {
                if (!string.IsNullOrEmpty(it.CompletionFlag)) return lines;
                if (!memory.HasMet(playerKey, npc.Id))
                {
                    whenHeard = () => memory.Meet(playerKey, npc.Id);
                    return lines;
                }
            }
            IGameClock clock = GameServices.Clock;
            IEnvironmentService env = GameServices.Environment;
            NeighbourTalkSettings settings = Settings;
            NeighbourTalkDef who = Of(npc.Id);
            if (who == null || settings == null || clock == null || env == null) return lines;

            float perDay = GameServices.SecondsPerDay;
            var moment = new TalkMoment(clock, env, perDay, settings);
            var him = new Listener(playerKey, save, flags, perDay);
            int pick = Choose(who, moment, StationOf(it), him, memory, settings);
            if (pick < 0) return lines;

            NeighbourLine said = who.Lines[pick];
            int day = moment.Day;
            whenHeard = () => memory.Say(playerKey, said.Id, day);

            bool greetingLeads = who.GreetingLeadsUntil != null &&
                !who.GreetingLeadsUntil.IsDone(save, flags, npc.Id, moment.Now, perDay, settings.MuddyFrom);
            string[] kept = greetingLeads ? greeting
                : npc.Dialogue.ConditionMet(flags) ? npc.Dialogue.ConditionalLines : Array.Empty<string>();
            int own = greeting?.Length ?? 0, tasks = (lines?.Length ?? 0) - own, first = kept?.Length ?? 0;
            var all = new string[first + tasks + 1];
            if (first > 0) Array.Copy(kept, all, first);
            if (tasks > 0) Array.Copy(lines, own, all, first, tasks);
            all[all.Length - 1] = said.Text;
            return all;
        }

        /// <summary>The place the speaker is standing at by the clock, or null on the way somewhere.</summary>
        public static string StationOf(Interactable it)
        {
            if (it.TryGetComponent(out KeeperRound keeper)) return keeper.StationNow;
            return it.TryGetComponent(out VillagerRoutine villager) ? villager.StationNow : null;
        }
    }
}
