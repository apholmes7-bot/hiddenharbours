using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.Tools.RigBaking;
using HiddenHarbours.World;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// The Dory &amp; Lantern's band and its dance floor: the line-up as data (five players, five instruments, every one
    /// grown and free at that hour), the beat lock (the pose is a pure function of the music's phase), and the
    /// couples' side-by-side spacing.
    /// </summary>
    public sealed class TavernBandTests
    {
        const string BandPath = "Assets/_Project/Data/Regions/StPetersVillage/tavern_band.st_peters.asset";
        const string WaltzPath = "Assets/_Project/Audio/Resources/VenueMusic/TavernWaltz.asset";

        /// <summary>The kit's couple: the follow stands this far to the lead's right (rig 12 tavern clips README).</summary>
        const float CoupleSpacingMetres = 0.56f;

        /// <summary>The kit's beat-locked clips: 24 frames over the band's cycle.</summary>
        const int KitLoopFrames = 24;

        static TavernBandDef Band()
        {
            var band = AssetDatabase.LoadAssetAtPath<TavernBandDef>(BandPath);
            Assert.That(band, Is.Not.Null, BandPath);
            return band;
        }

        /// <summary>Every (routine, its entries) day that names a part of the band.</summary>
        static IEnumerable<(RoutineDef routine, string day, RoutineEntry[] entries, int index)> BandBlocks()
        {
            foreach (RoutineDef r in StPetersRoutines.LoadRoutines())
            {
                var days = new List<(string, RoutineEntry[])> { ("every day", r.Entries) };
                foreach (RoutineWeeklyDay w in r.WeeklyDays ?? System.Array.Empty<RoutineWeeklyDay>())
                    days.Add((w.Weekday.ToString(), w.Entries));
                foreach ((string day, RoutineEntry[] e) in days)
                    for (int i = 0; i < e.Length; i++)
                        if (e[i].Doing is NpcBeatLoopActivityDef)
                            yield return (r, day, e, i);
            }
        }

        // ---- the line-up -------------------------------------------------------------------------------------

        [Test]
        public void TheBandIsFivePlayers_FiveInstruments_OneIdEach()
        {
            TavernBandDef band = Band();
            Assert.That(band.Id, Does.StartWith(TavernBandDef.IdPrefix));
            // Five players: fiddle, tin whistle, accordion, guitar and bodhran (the upright bass is heard, never seen).
            Assert.That(band.Players.Length, Is.EqualTo(5));
            Assert.That(band.Players.All(p => p != null), Is.True);
            Assert.That(band.Players.Select(p => p.Instrument), Is.EquivalentTo(new[]
                { BandInstrument.Fiddle, BandInstrument.TinWhistle, BandInstrument.Accordion, BandInstrument.Guitar,
                  BandInstrument.Bodhran }), "five different instruments");
            Assert.That(System.Enum.GetValues(typeof(BandInstrument)).Length, Is.EqualTo(5));
            Assert.That((int)BandInstrument.TinWhistle, Is.EqualTo(1), "the whistle keeps the number it had");
            Assert.That(band.Players.Select(p => p.Id).Distinct().Count(), Is.EqualTo(5));
            Assert.That(band.Players.Where(p => p.StandIn), Is.Empty, "every part plays its own instrument's clip");
            foreach (NpcBandActivityDef p in band.Players)
            {
                Assert.That(p.Band, Is.SameAs(band), p.Id + " names its band");
                Assert.That(p.StateKey, Is.Not.Empty, p.Id);
                Assert.That(p.StandIn, Is.EqualTo(!string.IsNullOrWhiteSpace(p.MissingArt)),
                            p.Id + ": a stand-in says what art it waits for, and only a stand-in");
            }
        }

        [Test]
        public void EveryPartIsPlayed_ByOneGrownVillager_FreeAtThatHour()
        {
            TavernBandDef band = Band();
            var players = new Dictionary<NpcBandActivityDef, HashSet<string>>();
            foreach ((RoutineDef r, string day, RoutineEntry[] e, int i) in BandBlocks())
            {
                RoutineEntry block = e[i];
                string who = r.Id + " (" + day + ")";
                Assert.That(block.StationId, Is.EqualTo(band.AnchorStationId), who + " goes to the band's station");
                Assert.That(block.ArriveByStartHour, Is.True, who + " is in place when the band strikes up");
                Assert.That(block.Activity, Is.EqualTo(RoutineActivity.Recreation), who + ": playing is the evening, not a job");
                Assert.That(i, Is.GreaterThan(0), who);
                RoutineEntry before = e[i - 1];
                Assert.That(before.Activity, Is.Not.EqualTo(RoutineActivity.Work),
                            who + " is not pulled off a job: the block before is " + before.StationId);
                Assert.That(before.Uninterruptible, Is.False, who);
                Assert.That(e.Any(x => x.Doing is NpcBarKeeperActivityDef && StPetersRoutines.TavernStationIds.Contains(x.StationId)), Is.False, who + " keeps a bar");

                // Grown: the villager's outfit is worn over a grown body, never the boy's or the girl's.
                string id = r.Npc != null ? r.Npc.Id : "";
                Assert.That(id, Does.StartWith("npc."), who);
                string key = id.Substring("npc.".Length);
                // The outfit is keyed by the full name, or by the first name alone (Basil's is "basil").
                CharacterOutfits.Outfit outfit = CharacterOutfits.Find(CharacterRigKit.Rig10, key)
                                                 ?? CharacterOutfits.Find(CharacterRigKit.Rig10, key.Split('_')[0]);
                Assert.That(outfit, Is.Not.Null, who + " has a cast outfit");
                Assert.That(outfit.BasePreset, Is.Not.EqualTo("boy").And.Not.EqualTo("girl"), who + " is not a child");

                if (block.Doing is NpcBandActivityDef part)
                {
                    if (!players.TryGetValue(part, out HashSet<string> set)) players[part] = set = new HashSet<string>();
                    set.Add(r.Id);
                }
            }
            foreach (NpcBandActivityDef p in band.Players)
            {
                Assert.That(players.ContainsKey(p), Is.True, p.Id + " has a player");
                Assert.That(players[p].Count, Is.EqualTo(1), p.Id + " is one villager's part");
            }
            Assert.That(players.Values.SelectMany(s => s).Distinct().Count(), Is.EqualTo(5), "five different players");
        }

        [Test]
        public void EveryPartIsDrawn_ByItsPlayer_ExceptTheNamedGaps()
        {
            TavernBandDef band = Band();
            foreach ((RoutineDef r, _, RoutineEntry[] e, int i) in BandBlocks())
            {
                if (!(e[i].Doing is NpcBandActivityDef part)) continue;
                CharacterSkinDef skin = r.Npc?.Build?.Visual?.Skin;
                Assert.That(skin, Is.Not.Null, r.Id);
                if (part.StandIn) continue; // the bass: its gap is the part's MissingArt, and the player's rig with it
                Assert.That(part.DrawsOn(skin), Is.True, r.Id + " draws " + part.StateKey);
                Assert.That(part.FramesOn(skin), Is.EqualTo(KitLoopFrames), r.Id + " " + part.StateKey);
            }
        }

        [Test]
        public void TheTempoIsTheWaltz_AndTheCycleIsTwoBars()
        {
            TavernBandDef band = Band();
            Assert.That(band.Tavern, Is.Not.Null);
            Assert.That(band.VenueId, Is.EqualTo("tavern.st_peters"));
            string waltz = File.ReadAllText(WaltzPath);
            Assert.That(Regex.Match(waltz, @"\n  Id: (\S+)").Groups[1].Value, Is.EqualTo(band.MusicId));
            float bpm = float.Parse(Regex.Match(waltz, @"\n  Bpm: (\S+)").Groups[1].Value,
                                    System.Globalization.CultureInfo.InvariantCulture);
            int perBar = int.Parse(Regex.Match(waltz, @"\n  BeatsPerBar: (\S+)").Groups[1].Value);
            Assert.That(band.FallbackBpm, Is.EqualTo(bpm), "the band keeps the waltz's own tempo with no clock heard");
            Assert.That(band.BeatsPerLoop, Is.EqualTo(2 * perBar), "two bars of the waltz");
        }

        /// <summary>The band's evening (the hours its listeners keep the beat in) is the venue loop's own hours and the
        /// routines' band hours: three tables that must agree.</summary>
        [Test]
        public void TheBandsHours_AreTheWaltzsHours_AndTheRoutinesBandHours()
        {
            TavernBandDef band = Band();
            string waltz = File.ReadAllText(WaltzPath);
            float Hour(string field) => float.Parse(Regex.Match(waltz, @"\n  " + field + @": (\S+)").Groups[1].Value,
                                                    System.Globalization.CultureInfo.InvariantCulture);
            Assert.That(Regex.Match(waltz, @"\n  PlaysOnlyInHours: (\S+)").Groups[1].Value, Is.EqualTo("1"));
            Assert.That(band.PlaysFromHour, Is.EqualTo(Hour("PlaysFromHour")), "the band strikes up when the waltz starts");
            Assert.That(band.PlaysUntilHour, Is.EqualTo(Hour("PlaysUntilHour")), "the band stops when the waltz stops");
            Assert.That(band.PlaysFromHour, Is.EqualTo(RoutineDefsBuilder.BandHour));
            Assert.That(band.PlaysUntilHour, Is.EqualTo(RoutineDefsBuilder.BandStopsHour));
            foreach ((RoutineDef r, string day, RoutineEntry[] e, int i) in BandBlocks())
                if (e[i].Doing is NpcBandActivityDef)
                    Assert.That(e[i].StartHour, Is.EqualTo(band.PlaysFromHour), r.Id + " (" + day + ") plays from the band's hour");
            Assert.That(band.PlaysAt(21.49f), Is.False);
            Assert.That(band.PlaysAt(21.5f), Is.True);
            Assert.That(band.PlaysAt(22.99f), Is.True);
            Assert.That(band.PlaysAt(23f), Is.False);
            Assert.That(band.LoopSeconds, Is.EqualTo(band.BeatsPerLoop * 60d / band.FallbackBpm).Within(1e-12));
        }

        // ---- the beat lock -----------------------------------------------------------------------------------

        [Test]
        public void ThePoseIsAPureFunctionOfThePhase_FourFramesABeat()
        {
            TavernBandDef band = Band();
            CharacterSkinDef skin = SkinOf("npc.rose_macisaac");
            NpcBandActivityDef fiddle = band.Players.Single(p => p.Instrument == BandInstrument.Fiddle);
            int framesPerBeat = KitLoopFrames / band.BeatsPerLoop;
            for (int beat = 0; beat < band.BeatsPerLoop; beat++)
            for (int quarter = 0; quarter < framesPerBeat; quarter++)
            {
                double phase = (beat + (quarter + 0.5) / framesPerBeat) / band.BeatsPerLoop;
                Assert.That(fiddle.TryPoseAt(skin, phase, out string key, out float scrub), Is.True);
                Assert.That(key, Is.EqualTo(fiddle.StateKey));
                int frame = Mathf.FloorToInt(scrub * KitLoopFrames);
                Assert.That(frame, Is.EqualTo(beat * framesPerBeat + quarter), $"beat {beat}, quarter {quarter}");
                // Pure: the same phase again, and a whole cycle on, is the same pose.
                fiddle.TryPoseAt(skin, phase, out _, out float again);
                fiddle.TryPoseAt(skin, phase + 1d, out _, out float wrapped);
                Assert.That(again, Is.EqualTo(scrub));
                Assert.That(wrapped, Is.EqualTo(scrub).Within(1e-6f));
            }
            // The downbeat is frame 0 for every part, so all six start together.
            foreach (NpcBandActivityDef p in band.Players.Where(p => !p.StandIn))
            {
                p.TryPoseAt(SkinFor(p), 0d, out _, out float s0);
                Assert.That(Mathf.FloorToInt(s0 * KitLoopFrames), Is.EqualTo(0), p.Id);
            }
        }

        [Test]
        public void WithNoMusicHeard_ThePhaseIsTheFigureClockAtTheWaltzTempo_Deterministically()
        {
            TavernBandDef band = Band();
            double secondsPerBeat = 60d / band.FallbackBpm;
            for (int k = 0; k < 40; k++)
            {
                double flow = 1234.5 + k * 0.37;
                double a = band.LoopPhase(null, flow);
                double b = band.LoopPhase(null, flow);
                Assert.That(a, Is.EqualTo(b), "the same clock, the same phase");
                Assert.That(a, Is.InRange(0d, 1d));
                // Half a bar on (one and a half beats) is a quarter of the cycle on.
                double later = band.LoopPhase(null, flow + 1.5 * secondsPerBeat);
                double moved = later - a;
                moved -= System.Math.Floor(moved);
                Assert.That(moved, Is.EqualTo(1.5 / band.BeatsPerLoop).Within(1e-9));
            }
            Assert.That(band.LoopPhase(null, 0d), Is.EqualTo(0d));
        }

        [Test]
        public void WhileTheWaltzPlaysInTheTavern_ThePhaseIsTheMusicsOwn()
        {
            TavernBandDef band = Band();
            var clock = new FakeClock { VenueId = band.VenueId, Playing = true, BeatsSinceStart = 7.5 };
            // 7.5 beats into a 6-beat cycle: a quarter through.
            Assert.That(band.LoopPhase(clock, 99999d), Is.EqualTo(0.25d).Within(1e-12));
            Assert.That(band.LoopPhase(clock, 3d), Is.EqualTo(0.25d).Within(1e-12), "the figure clock is not read");
            clock.Playing = false;
            Assert.That(band.LoopPhase(clock, 3d), Is.EqualTo(band.LoopPhase(null, 3d)), "stopped: the figure clock");
            clock.Playing = true;
            clock.VenueId = "tavern.elsewhere";
            Assert.That(band.LoopPhase(clock, 3d), Is.EqualTo(band.LoopPhase(null, 3d)), "another venue's loop is not ours");
        }

        // ---- the floor and the spots ---------------------------------------------------------------------------

        [Test]
        public void TheCouplesStandSideBySide_TheFollowToTheLeadsRight()
        {
            TavernBandDef band = Band();
            Assert.That(band.Dancers.Length, Is.GreaterThanOrEqualTo(2));
            foreach (IGrouping<string, NpcDanceActivityDef> couple in band.Dancers.GroupBy(d => d.CoupleId))
            {
                Assert.That(couple.Key, Does.StartWith("couple."));
                NpcDanceActivityDef lead = couple.Single(d => d.Role == DanceRole.Lead);
                NpcDanceActivityDef follow = couple.Single(d => d.Role == DanceRole.Follow);
                Assert.That(lead.TravelsInHold, Is.EqualTo(follow.TravelsInHold));
                Assert.That(lead.StateKey, Is.EqualTo(lead.TravelsInHold ? "waltzLead" : "danceLead"));
                Assert.That(follow.StateKey, Is.EqualTo(follow.TravelsInHold ? "waltzFollow" : "danceFollow"));
                Assert.That(follow.FacingDegrees, Is.EqualTo(lead.FacingDegrees), couple.Key + " faces one way");
                float f = lead.FacingDegrees * Mathf.Deg2Rad;
                var right = new Vector2(Mathf.Cos(f), -Mathf.Sin(f)); // 0 = North, clockwise
                Vector2 apart = follow.OffsetFromStation - lead.OffsetFromStation;
                Assert.That(Vector2.Distance(apart, right * band.Circuit.HoldGapMetres), Is.LessThan(1e-3f),
                            couple.Key + ": the follow the hold's gap to the lead's right");
                Assert.That(lead.Band, Is.SameAs(band));
                Assert.That(follow.Band, Is.SameAs(band));
            }
        }

        [Test]
        public void EverySpotIsInsideTheTaproom_AndPlacedFromTheStation()
        {
            TavernBandDef band = Band();
            StPetersTavern.Seat anchor = StPetersTavern.AllStations.Single(s => s.Id == band.AnchorStationId);
            var spots = band.Players.Cast<NpcBeatLoopActivityDef>().Concat(band.Dancers).ToArray();
            foreach (NpcBeatLoopActivityDef p in spots)
            {
                var station = new RoutineStationEntry { Id = band.AnchorStationId, Position = new Vector2(10f, 20f) };
                Assert.That(p.TryPlaceAt(in station, out Vector2 at, out float heading), Is.True, p.Id);
                Assert.That(at, Is.EqualTo(new Vector2(10f, 20f) + p.OffsetFromStation), p.Id);
                Assert.That(heading, Is.EqualTo(p.FacingDegrees), p.Id);
                Vector2 local = anchor.Offset + p.OffsetFromStation;
                Assert.That(local.x, Is.InRange(-StPetersTavern.Rooms.OuterHalfWidth, StPetersTavern.Rooms.PartitionX0),
                            p.Id + " inside the taproom, west of the partition");
                Assert.That(Mathf.Abs(local.y), Is.LessThan(StPetersTavern.Rooms.OuterHalfDepth), p.Id + " inside the room");
                Assert.That(p.ValidAt(true, out _), Is.True);
                Assert.That(p.ValidAt(false, out _), Is.False, p.Id + " is a room's");
            }
            // No two spots on top of each other.
            for (int i = 0; i < spots.Length; i++)
            for (int j = i + 1; j < spots.Length; j++)
                Assert.That(Vector2.Distance(spots[i].OffsetFromStation, spots[j].OffsetFromStation),
                            Is.GreaterThanOrEqualTo(CoupleSpacingMetres - 1e-3f), spots[i].Id + " and " + spots[j].Id);
        }

        // ---- helpers -----------------------------------------------------------------------------------------

        static CharacterSkinDef SkinOf(string npcId)
        {
            RoutineDef r = StPetersRoutines.LoadRoutines().Single(x => x.Npc != null && x.Npc.Id == npcId);
            return r.Npc.Build.Visual.Skin;
        }

        static CharacterSkinDef SkinFor(NpcBandActivityDef part)
        {
            foreach ((RoutineDef r, _, RoutineEntry[] e, int i) in BandBlocks())
                if (e[i].Doing == part) return r.Npc.Build.Visual.Skin;
            return null;
        }

        [Test]
        public void TravellingHold_FollowsTheBandEvenOnLateEntry_AndClosesFromBothSpots()
        {
            var band = Band();
            var lead = band.Dancers.Single(d => d.TravelsInHold && d.Role == DanceRole.Lead);
            var follow = band.Dancers.Single(d => d.TravelsInHold && d.Role == DanceRole.Follow);
            var clock = new FakeClock { VenueId = band.VenueId, Playing = true };
            const double late = 55.25;
            const float depth = 0.65f;
            Vector2 Draw(NpcDanceActivityDef dancer, float ease, out float scrub)
            {
                dancer.WaltzPresentation(clock, late, ease, depth, out var feet, out var step, out _, out scrub);
                return feet + new Vector2(step.x, step.y * depth);
            }

            for (int i = 0; i < 4 * 48; ++i)
            {
                clock.BeatsSinceStart = (i + .5) / 4d;
                var a = Draw(lead, 1f, out float sa);
                var b = Draw(follow, 1f, out float sb);
                Assert.Less(Vector2.Distance(a, b), 0.0001f);
                Assert.AreEqual(sa, sb);
                double bandPhase = band.LoopPhase(clock, late);
                Assert.AreEqual(i % 24, TavernClipSchedule.FrameFromLoopPhase(bandPhase, 24));
                Assert.AreEqual(TavernClipSchedule.BeatLoopScrub((i % 48 + .5) / 48, 48), sa);
            }

            clock.BeatsSinceStart = 7.5;
            for (int i = 0; i <= 60; i++)
            {
                float w = DanceCircuitMath.Ease(i * band.Circuit.EaseSeconds / 60d, band.Circuit.EaseSeconds);
                foreach (var d in new[] { lead, follow })
                {
                    var full = Draw(d, 1f, out _);
                    Assert.Less(Vector2.Distance(Vector2.Lerp(d.OffsetFromStation, full, w), Draw(d, w, out _)), 1e-5f);
                }
            }
            lead.WaltzAt(late, out _, out _, out _, out float expected);
            clock.Playing = false;
            Draw(lead, 1f, out float silent);
            Assert.AreEqual(expected, silent);
            clock.Playing = true;
            clock.VenueId = "tavern.elsewhere";
            Draw(lead, 1f, out float elsewhere);
            Assert.AreEqual(expected, elsewhere);
        }

        sealed class FakeClock : IMusicClock
        {
            public string MusicId => "music.test";
            public string VenueId { get; set; }
            public bool Playing { get; set; }
            public float Bpm => 66f;
            public int BeatsPerBar => 3;
            public int LoopBeats => 48;
            public double Beat => BeatsSinceStart % LoopBeats;
            public double BeatsSinceStart { get; set; }
            public int BeatInBar => (int)(Beat % BeatsPerBar);
            public int Bar => (int)(Beat / BeatsPerBar);
            public long Passes => (long)(BeatsSinceStart / LoopBeats);
            public bool Captured => false;
            public double PhaseOver(double cycleBeats)
            {
                if (cycleBeats <= 0d) return 0d;
                double p = BeatsSinceStart / cycleBeats;
                return p - System.Math.Floor(p);
            }
        }
    }
}
