using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>One glance</b>: where a figure turns its head and eyes for a moment, how far into the turn it is,
    /// and, now and then, a one-shot clip it plays with it (a regular raising his mug at someone coming in).
    /// The answer of <see cref="ICharacterGlanceSource"/>; presentation only, nothing here is saved.
    /// </summary>
    public struct CharacterGlance
    {
        /// <summary>The world point glanced at (the plane every transform stands in): a doorway, a player on
        /// the stage.</summary>
        public Vector3 TargetWorld;

        /// <summary>How far into the glance the head is, 0 (not turned) to 1 (fully turned): the ease in and
        /// out is the source's, so the figure only scales its turn by it.</summary>
        public float Weight01;

        /// <summary>The most the head turns for a glance, degrees either side of straight ahead. A target
        /// further round than this is not glanced at at all (the person would have to turn in the seat).</summary>
        public float MaxYawDegrees;

        /// <summary>A one-shot clip to play with the glance (a skin mesh-state key), or null for none.</summary>
        public string GestureClip;

        /// <summary>The figure clock reading (<see cref="IGameClock.FlowSeconds"/>) the gesture starts at.</summary>
        public double GestureStartSeconds;
    }

    /// <summary>
    /// <b>Who glances where, and when</b>: the seam a figure's life asks after the look seam
    /// (<see cref="CharacterLookTargets"/>). A source answers from the figure's key, where it stands, the clip
    /// it is drawing this frame (so a clip that pins the head, an instrument or a pour, can be left alone) and
    /// the figure clock. World installs the source (the room's notice of someone coming in, the band's and
    /// the keeper's glances); Art only asks, so neither names the other (rule 4).
    /// </summary>
    public interface ICharacterGlanceSource
    {
        /// <summary>
        /// The glance the figure keyed <paramref name="figureKey"/>, standing at
        /// <paramref name="figureWorldPosition"/> and drawing <paramref name="clipKey"/> (null or empty for its
        /// plain stance), makes at <paramref name="nowSeconds"/>; false for none.
        /// </summary>
        bool TryGetGlance(string figureKey, Vector3 figureWorldPosition, string clipKey, double nowSeconds,
                          out CharacterGlance glance);
    }

    /// <summary>
    /// <b>The glance seam's one entry point.</b> By default nobody glances; World installs its source at boot.
    /// Like <see cref="CharacterLookTargets"/> it is not reset by <see cref="GameServices"/>, and a test that
    /// installs a source puts the default back with <see cref="Restore"/>.
    /// </summary>
    public static class CharacterGlances
    {
        static ICharacterGlanceSource s_source;

        /// <summary>The source figures ask, or null for none.</summary>
        public static ICharacterGlanceSource Source
        {
            get => s_source;
            set => s_source = value;
        }

        /// <summary>No source: nobody glances.</summary>
        public static void Restore() => s_source = null;

        /// <summary>Ask the installed source; false with none.</summary>
        public static bool TryGet(string figureKey, Vector3 figureWorldPosition, string clipKey, double nowSeconds,
                                  out CharacterGlance glance)
        {
            ICharacterGlanceSource source = s_source;
            if (source == null)
            {
                glance = default;
                return false;
            }
            return source.TryGetGlance(figureKey, figureWorldPosition, clipKey, nowSeconds, out glance);
        }
    }
}
