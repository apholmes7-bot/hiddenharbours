using UnityEngine;

namespace HiddenHarbours.Audio
{
    /// <summary>
    /// <b>A looping piece with mixes on one timeline</b>: what a <see cref="RegionThemePlayer"/> needs from its
    /// def to keep one playhead and switch mixes on a bar line. The village theme (<see cref="RegionThemeDef"/>)
    /// and the rest of the score (<see cref="ScoreThemeDef"/>: the title, the place tunes) both are one, so the
    /// same player plays all of them.
    /// </summary>
    public interface IThemeMusic
    {
        /// <summary>The def's stable id (music.snake_case).</summary>
        string Id { get; }

        /// <summary>Frames per second of every mix.</summary>
        int SampleRate { get; }

        /// <summary>Frames in one pass of the loop (the exclusive end frame).</summary>
        int LoopFrames { get; }

        /// <summary>The absolute start frame of every bar line in the loop, ascending, first 0.</summary>
        int[] BarStartFrames { get; }

        /// <summary>Seconds to fade in from silence (an ordinary start).</summary>
        float FadeInSeconds { get; }

        /// <summary>Seconds to fade out to silence (an ordinary stop).</summary>
        float FadeOutSeconds { get; }

        /// <summary>The equal-power crossfade at a bar line when the mix changes, seconds (0 = a cut).</summary>
        float CrossfadeSeconds { get; }

        /// <summary>How far ahead a start or a change is scheduled, seconds.</summary>
        float ScheduleLeadSeconds { get; }

        /// <summary>The mix for state <paramref name="state"/> (0-based), or null.</summary>
        AudioClip ClipFor(int state);
    }
}
