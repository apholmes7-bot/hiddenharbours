using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Boats
{
    /// <summary>
    /// <b>What a motor boat has left when her tank is dry</b>: a crawl, so running out costs time and never
    /// strands her (P5). Pure and static: no clock, no chance, no state. The two numbers it is fed are
    /// <c>GameConfig.Fuel.DryTankCrawlKnots</c> and <c>DryTankEaseSeconds</c>.
    ///
    /// <para><b>Why a speed and not a flat share of power.</b> The fleet's top speeds run from 4 to 20
    /// knots. The share that brings the outboard dory down to a knot and a half would leave a go-fast
    /// doing seven for nothing, quicker than the dory with a full tank. One crawl for every hull is also
    /// one answer to the question that matters: does it beat the tide.</para>
    /// </summary>
    public static class DryTankCrawl
    {
        /// <summary>The share of full thrust, 0..1, that holds a hull with this still-water top speed at
        /// the crawl. Her drag is linear in speed, so the share of thrust is the share of speed. Never
        /// over 1: a hull slower than the crawl keeps what she has.</summary>
        public static float PowerShare(float crawlKnots, float stillWaterTopSpeedMps)
        {
            if (!(crawlKnots > 0f)) return 0f;
            if (!(stillWaterTopSpeedMps > 0f)) return 1f;
            return Mathf.Clamp01(SailDrive.ToMetresPerSecond(crawlKnots) / stillWaterTopSpeedMps);
        }

        /// <summary>One step of the change-over: 0 is her full engine, 1 is the crawl. A steady ramp over
        /// <paramref name="easeSeconds"/>, the same both ways.</summary>
        public static float Ease(float dry01, bool dry, float deltaSeconds, float easeSeconds)
        {
            float target = dry ? 1f : 0f;
            return easeSeconds > 0f ? Mathf.MoveTowards(dry01, target, deltaSeconds / easeSeconds) : target;
        }
    }
}