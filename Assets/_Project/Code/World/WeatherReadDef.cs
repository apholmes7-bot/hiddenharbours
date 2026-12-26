using System;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>How a speaker reads the day's weather aloud</b>, as DATA (ADR 0003): the hours he looks at the
    /// sky, the wind speeds that separate a light air from a fresh breeze and a breeze from too much for
    /// a dory, the compass words he uses, and the short lines he picks from. One asset per speaker
    /// (<c>weather_read.snake_case</c>, e.g. <c>weather_read.basil_samson</c>), referenced from his
    /// <see cref="DialogueDef.WeatherRead"/>.
    ///
    /// <para><b>The words are always true.</b> Nothing here is a forecast of its own: <see cref="WeatherRead"/>
    /// asks Core's deterministic wind law for this day's wind at <see cref="ReadHour"/> and at
    /// <see cref="OutlookHour"/> and only chooses words for what it is told. Nothing is saved; the line is
    /// recomputed from <c>(worldSeed, gameTime)</c> every time he is asked (CLAUDE.md rule 5).</para>
    ///
    /// <para><b>Lines.</b> A <i>now</i> line names where the wind is from and how hard (write
    /// <c>{from}</c> where the compass word goes), and an <i>outlook</i> line says what the rest of the day
    /// does and what that means for a man in a rowing dory. He says one of each, joined with a space. Which
    /// line of a pool he picks comes from <c>(worldSeed, day)</c>, so he does not repeat himself every day.
    /// His read of the wind stands all day. From <see cref="AirFromDay"/> on, the outlook pool also goes by the
    /// air when he is asked: with fog coming in or lifting, or thick rain or snow, his advice changes within
    /// the day.</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/World/Weather Read", fileName = "WeatherRead")]
    public class WeatherReadDef : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Stable id, append-only (weather_read.snake_case, e.g. weather_read.basil_samson).")]
        public string Id = "weather_read.example";

        [Header("When he looks at the sky (hours of the day, 0..24)")]
        [Tooltip("The hour his read of the wind is for: the morning, when a man decides whether to go out.")]
        [Range(0f, 24f)] public float ReadHour = 7f;

        [Tooltip("The hour he judges whether the wind builds or eases: later the same day.")]
        [Range(0f, 24f)] public float OutlookHour = 15f;

        [Tooltip("Each look is the wind averaged over this many game hours centred on its hour, so one " +
                 "passing gust does not decide his read.")]
        [Min(0f)] public float LookWindowHours = 2f;

        [Tooltip("How many samples make up one look (spread evenly across the window).")]
        [Range(1, 16)] public int LookSamples = 5;

        [Header("Wind speed bands (metres per second, ascending)")]
        [Tooltip("Below this the wind is a light air (barely a breath).")]
        [Min(0f)] public float ModerateFrom = 2f;

        [Tooltip("From this the wind is a fresh breeze: workable, but a dory feels it.")]
        [Min(0f)] public float FreshFrom = 6f;

        [Tooltip("From this the wind is too much for a man in a small rowing dory.")]
        [Min(0f)] public float TooMuchFrom = 8f;

        [Tooltip("From this it is a gale.")]
        [Min(0f)] public float GaleFrom = 11f;

        [Tooltip("The outlook wind must differ from the morning's by at least this much (m/s) to count as " +
                 "building or easing; anything less and he says it will hold.")]
        [Min(0f)] public float ChangeAtLeast = 1.5f;

        [Header("When the wind is fair but the day is not")]
        [Tooltip("From this day of a game he minds the air too. 8 = the first week keeps the words it was written with.")]
        [Min(1)] public int AirFromDay = 8;

        [Tooltip("Below this view (0 thick, 1 clear) at the moment he is asked it is thick: fog, or rain or snow that " +
                 "hides as much. The number the neighbours' talk calls fog.")]
        [Range(0f, 1f)] public float ThickBelow = 0.65f;

        [Tooltip("Outlook lines for thick air, in place of the usual ones. An empty pool keeps the usual. Each says he " +
                 "can't see far and to leave the dory; Home Early also that the wind will be too much.")]
        public FairWindLines InThickAir = new FairWindLines();

        [Tooltip("Outlook lines for a winter day, in place of the usual ones. An empty pool keeps the usual. Each speaks " +
                 "of the cold; Home Early also says that the wind will be too much.")]
        public FairWindLines InWinter = new FairWindLines();

        [Header("Compass words, the eight points clockwise from north")]
        [Tooltip("The word for where the wind comes FROM, in order: N, NE, E, SE, S, SW, W, NW.")]
        public string[] CompassWords =
            { "north", "nor'east", "east", "sou'east", "south", "sou'west", "west", "nor'west" };

        [Header("Now lines: where it is from and how hard ({from} = the compass word)")]
        [TextArea] public string[] LightLines = Array.Empty<string>();
        [TextArea] public string[] ModerateLines = Array.Empty<string>();
        [TextArea] public string[] FreshLines = Array.Empty<string>();
        [TextArea] public string[] TooMuchLines = Array.Empty<string>();
        [TextArea] public string[] GaleLines = Array.Empty<string>();

        [Header("Outlook lines: the rest of the day, and what it means for a dory")]
        [Tooltip("Fair now and it holds about the same.")]
        [TextArea] public string[] HoldingLines = Array.Empty<string>();
        [Tooltip("Fair now; it builds later, but stays fit for a dory.")]
        [TextArea] public string[] BuildingLines = Array.Empty<string>();
        [Tooltip("Fair now, and it eases later.")]
        [TextArea] public string[] EasingLines = Array.Empty<string>();
        [Tooltip("Fair now, but it comes up to too much for a dory later: go early, be home early.")]
        [TextArea] public string[] HomeEarlyLines = Array.Empty<string>();
        [Tooltip("Too much for a dory now, and it does not ease enough today.")]
        [TextArea] public string[] StayInLines = Array.Empty<string>();
        [Tooltip("Too much for a dory now; it eases later, but not enough to trust the day.")]
        [TextArea] public string[] StayInEasingLines = Array.Empty<string>();

        [Header("The evening look: the coming night")]
        [Tooltip("From this hour he speaks of the coming night instead of the day that is over.")]
        [Range(0f, 24f)] public float NightLookFromHour = 17f;

        [Tooltip("From this hour he already speaks of the coming night if it will be too much for a dory. Set it " +
                 "to the evening hour to have him wait.")]
        [Range(0f, 24f)] public float NightWarnFromHour = 12f;

        [Tooltip("The hour of the next morning his night runs to. Before it, he still speaks of the night he is " +
                 "standing in only until his morning look begins.")]
        [Range(0f, 12f)] public float NightEndHour = 7f;

        [Tooltip("After midnight he keeps to the night's read until this hour; from it he reads the new day.")]
        [Range(0f, 12f)] public float MorningFromHour = 4f;

        [Tooltip("How far apart (game hours) he looks through the night for its hardest wind.")]
        [Range(0.05f, 2f)] public float NightLookStepHours = 0.25f;

        [Header("Night lines ({from} = where the night's hardest wind comes from)")]
        [Tooltip("A night with nothing in it for a dory at her mooring to feel.")]
        [TextArea] public string[] NightFairLines = Array.Empty<string>();
        [Tooltip("Fresh in the night, but not past what a dory can stand.")]
        [TextArea] public string[] NightFreshLines = Array.Empty<string>();
        [Tooltip("Too much for a dory in the night.")]
        [TextArea] public string[] NightTooMuchLines = Array.Empty<string>();
        [Tooltip("A gale in the night.")]
        [TextArea] public string[] NightGaleLines = Array.Empty<string>();

        [Header("What is here, gone by, or due before dusk ({from} = where that wind comes from)")]
        [Tooltip("Fresh at the hour he is asked, and no worse to come tonight.")]
        [TextArea] public string[] BlowingFreshLines = Array.Empty<string>();
        [Tooltip("Too much for a dory at the hour he is asked.")]
        [TextArea] public string[] BlowingHardLines = Array.Empty<string>();
        [Tooltip("A gale at the hour he is asked.")]
        [TextArea] public string[] BlowingGaleLines = Array.Empty<string>();
        [Tooltip("The hard wind is over, and no more of it is coming.")]
        [TextArea] public string[] BlownByLines = Array.Empty<string>();
        [Tooltip("Quiet at the hour he is asked, but a hard wind comes before dusk.")]
        [TextArea] public string[] LaterTodayLines = Array.Empty<string>();

        [Header("The same in thick air")]
        [Tooltip("Night lines for a night with nothing in it, but thick now. Empty keeps the usual ones.")]
        [TextArea] public string[] NightFairInThickAirLines = Array.Empty<string>();
        [Tooltip("Put after what he says of a fair wind, or of one that is past, when it is thick at the hour he is asked. " +
                 "Each says he can't see far and to leave the dory.")]
        [TextArea] public string[] ThickAirLines = Array.Empty<string>();
        [Tooltip("Put after a line that already keeps the dory in for the wind, when it is thick too. Each says he can't see far.")]
        [TextArea] public string[] ThickAirInHardWindLines = Array.Empty<string>();

        /// <summary>What he puts after a line about the wind in this air. Never null; empty in any but thick air.</summary>
        public string[] AddedInThickAir(WeatherAir air, bool keptInByWind) =>
            (air != WeatherAir.Thick ? null : keptInByWind ? ThickAirInHardWindLines : ThickAirLines) ?? Array.Empty<string>();

        /// <summary>The night lines in this air: a fair night's own words when it is thick, else the usual.</summary>
        public string[] NightLines(WindBand worst, WeatherAir air) =>
            air == WeatherAir.Thick && worst < WindBand.Fresh && NightFairInThickAirLines != null && NightFairInThickAirLines.Length > 0
                ? NightFairInThickAirLines : NightLines(worst);

        /// <summary>The pool for a wind that is here at the hour he is asked. Never null; empty below fresh.</summary>
        public string[] BlowingLines(WindBand now)
        {
            string[] pool = now == WindBand.Gale ? BlowingGaleLines : now == WindBand.TooMuch ? BlowingHardLines
                          : now == WindBand.Fresh ? BlowingFreshLines : null;
            return pool ?? Array.Empty<string>();
        }

        /// <summary>The pool of night lines for the night's hardest wind. Never null.</summary>
        public string[] NightLines(WindBand worst)
        {
            string[] pool;
            switch (worst)
            {
                case WindBand.Light:
                case WindBand.Moderate: pool = NightFairLines; break;
                case WindBand.Fresh: pool = NightFreshLines; break;
                case WindBand.TooMuch: pool = NightTooMuchLines; break;
                default: pool = NightGaleLines; break;
            }
            return pool ?? Array.Empty<string>();
        }

        /// <summary>The pool of now lines for a band. Never null.</summary>
        public string[] NowLines(WindBand band)
        {
            string[] pool;
            switch (band)
            {
                case WindBand.Light: pool = LightLines; break;
                case WindBand.Moderate: pool = ModerateLines; break;
                case WindBand.Fresh: pool = FreshLines; break;
                case WindBand.TooMuch: pool = TooMuchLines; break;
                default: pool = GaleLines; break;
            }
            return pool ?? Array.Empty<string>();
        }

        /// <summary>The pool of outlook lines for an outlook. Never null.</summary>
        public string[] OutlookLines(WeatherOutlook outlook)
        {
            string[] pool;
            switch (outlook)
            {
                case WeatherOutlook.Holding: pool = HoldingLines; break;
                case WeatherOutlook.Building: pool = BuildingLines; break;
                case WeatherOutlook.Easing: pool = EasingLines; break;
                case WeatherOutlook.HomeEarly: pool = HomeEarlyLines; break;
                case WeatherOutlook.StayIn: pool = StayInLines; break;
                default: pool = StayInEasingLines; break;
            }
            return pool ?? Array.Empty<string>();
        }

        /// <summary>The pool for an outlook in this air: its own words where it has them, else the usual. A day
        /// the wind already keeps him in needs no others.</summary>
        public string[] OutlookLines(WeatherOutlook outlook, WeatherAir air)
        {
            FairWindLines own = air == WeatherAir.Thick ? InThickAir : air == WeatherAir.Winter ? InWinter : null;
            string[] pool = own?.Of(outlook);
            return pool != null && pool.Length > 0 ? pool : OutlookLines(outlook);
        }

        /// <summary>The band a wind speed falls in, by this asset's edges.</summary>
        public WindBand BandOf(float metresPerSecond)
        {
            if (metresPerSecond >= GaleFrom) return WindBand.Gale;
            if (metresPerSecond >= TooMuchFrom) return WindBand.TooMuch;
            if (metresPerSecond >= FreshFrom) return WindBand.Fresh;
            if (metresPerSecond >= ModerateFrom) return WindBand.Moderate;
            return WindBand.Light;
        }

        /// <summary>True when the band edges climb in order (a content check, and the guard the read relies on).</summary>
        public bool BandsAscend =>
            ModerateFrom > 0f && FreshFrom > ModerateFrom && TooMuchFrom > FreshFrom && GaleFrom > TooMuchFrom;
    }

    /// <summary>What the air does to a day the wind would call fair.</summary>
    public enum WeatherAir
    {
        Usual = 0,
        /// <summary>A short view: fog, or rain or snow as thick.</summary>
        Thick,
        /// <summary>A clear enough day of Hard Winter.</summary>
        Winter,
    }

    /// <summary>Outlook lines for the days the wind is fair at the morning look.</summary>
    [Serializable]
    public sealed class FairWindLines
    {
        [TextArea] public string[] Holding = Array.Empty<string>();
        [TextArea] public string[] Building = Array.Empty<string>();
        [TextArea] public string[] Easing = Array.Empty<string>();
        [TextArea] public string[] HomeEarly = Array.Empty<string>();

        /// <summary>The pool for an outlook; null for the days the wind keeps him in.</summary>
        public string[] Of(WeatherOutlook outlook)
        {
            switch (outlook)
            {
                case WeatherOutlook.Holding: return Holding;
                case WeatherOutlook.Building: return Building;
                case WeatherOutlook.Easing: return Easing;
                case WeatherOutlook.HomeEarly: return HomeEarly;
                default: return null;
            }
        }
    }

    /// <summary>How hard the wind blows, in the words a dory man would sort it into.</summary>
    public enum WindBand
    {
        Light = 0,
        Moderate,
        Fresh,
        TooMuch,
        Gale,
    }

    /// <summary>What the rest of the day does, judged for a small rowing dory.</summary>
    public enum WeatherOutlook
    {
        Holding = 0,
        Building,
        Easing,
        HomeEarly,
        StayIn,
        StayInEasing,
    }
}
