using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>Something left a mark on the ground</b>: one boot, or one length of a tyre pair. Any mover
    /// (the player on foot, a villager, a land vehicle) publishes it; ONE renderer listens, decides
    /// whether the ground there takes a print (grass, sand, mud, dirt; not rock, planks or water) and
    /// draws it fading over <see cref="GroundPrintSettings.LifetimeGameHours"/>. The mover never
    /// knows the renderer and the renderer never knows the mover (rule 4).
    ///
    /// <para><b>The mover reports geometry, not ground.</b> It does not say what surface it stands on:
    /// the renderer resolves that once, through <see cref="GroundZoneSources"/>, so every mover agrees
    /// with every other about where sand ends. Build these with <see cref="FootPrintTrail"/> and
    /// <see cref="TirePrintTrail"/>, which already space them by the data.</para>
    ///
    /// <para>Its own Core/Events file beside the others, because <c>GameSignals.cs</c> is
    /// lead-architect's and new signals land additively beside it.</para>
    /// </summary>
    public readonly struct GroundPrintMade
    {
        /// <summary>Centre of the mark (world metres). For a tyre pair, the midpoint between the two
        /// tyres, halfway along the length.</summary>
        public readonly Vector2 Position;

        /// <summary>Unit direction of travel (the toe of a boot, the way the tyre rolled).</summary>
        public readonly Vector2 Heading;

        public readonly GroundPrintKind Kind;

        /// <summary>Length of the mark along <see cref="Heading"/>, metres.</summary>
        public readonly float LengthMetres;

        /// <summary>Width of ONE mark across the heading, metres (a boot sole, one tyre).</summary>
        public readonly float WidthMetres;

        /// <summary>Tyre pair only: centre-to-centre distance between the two tyres (the vehicle's
        /// track gauge), metres. Zero for a boot.</summary>
        public readonly float GaugeMetres;

        /// <summary>The game time the mark was made (<see cref="IGameClock.TotalSeconds"/>). The print's
        /// age, and so its fade, is a function of this and the clock only.</summary>
        public readonly double GameTime;

        // ---- one wheel's own mark (GroundPrintKind.Tire) ----

        /// <summary>The ends of the mark on the ground, <see cref="To"/> being where the tyre touches it now.</summary>
        public readonly Vector2 From, To;

        /// <summary>How far up the picture each end is drawn, metres: the wheel stands on a mound there.</summary>
        public readonly float RiseFromMetres, RiseToMetres;

        /// <summary>Width at <see cref="From"/>; <see cref="WidthMetres"/> is the width at <see cref="To"/>.</summary>
        public readonly float WidthFromMetres;

        /// <summary>Metres of this wheel's trail before <see cref="From"/>, so the tread runs on from piece to piece.</summary>
        public readonly float AlongMetres;

        /// <summary>Which wheel laid it; 0 = a mark on its own.</summary>
        public readonly int TrailId;

        /// <summary>This is the wheel's last mark again, longer: draw it in that one's place.</summary>
        public readonly bool Grows;

        /// <summary>The tyre scraped sideways here.</summary>
        public readonly bool Torn;

        public GroundPrintMade(Vector2 position, Vector2 heading, GroundPrintKind kind,
                               float lengthMetres, float widthMetres, float gaugeMetres, double gameTime)
        {
            Position = position; Heading = heading; Kind = kind;
            LengthMetres = lengthMetres; WidthMetres = widthMetres; GaugeMetres = gaugeMetres;
            GameTime = gameTime;
            From = position - heading * (lengthMetres * 0.5f); To = position + heading * (lengthMetres * 0.5f);
            WidthFromMetres = widthMetres; RiseFromMetres = RiseToMetres = AlongMetres = 0f;
            TrailId = 0; Grows = Torn = false;
        }

        /// <summary>One wheel's own mark, from where the piece began to where the tyre stands now.</summary>
        public GroundPrintMade(int trailId, bool grows, Vector2 from, Vector2 to, float riseFrom, float riseTo,
                               float widthFrom, float widthTo, float gaugeMetres, float alongMetres, bool torn, double gameTime)
        {
            Vector2 way = to - from;
            LengthMetres = way.magnitude;
            Position = (from + to) * 0.5f; Heading = LengthMetres > 0f ? way / LengthMetres : Vector2.up;
            Kind = GroundPrintKind.Tire; WidthMetres = widthTo; GaugeMetres = gaugeMetres; GameTime = gameTime;
            From = from; To = to; RiseFromMetres = riseFrom; RiseToMetres = riseTo; WidthFromMetres = widthFrom;
            AlongMetres = alongMetres; TrailId = trailId; Grows = grows; Torn = torn;
        }
    }
}
