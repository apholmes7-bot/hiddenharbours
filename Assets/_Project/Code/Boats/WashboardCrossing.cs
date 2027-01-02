using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Boats
{
    /// <summary>A timed path across the actual side deck. Positions on the hull stay in rig
    /// metres until sampled so even a stationary boot follows the live hull pose.</summary>
    public readonly struct WashboardCrossing
    {
        public enum Stage { Step, Grip, Transfer, Rungs, Wharf }

        public readonly Vector3 Sole, Cap;
        public readonly float Gap, Loops, Heading;
        public readonly float StepSeconds, GripSeconds, TransferSeconds, ClimbSeconds, WharfSeconds;
        public float Duration => StepSeconds + GripSeconds + TransferSeconds + ClimbSeconds + WharfSeconds;
        private readonly Vector2 _bottom, _top;

        public WashboardCrossing(Vector3 sole, Vector3 cap, float waterline, float draft,
                                 IBoardingLadder ladder, LadderBoardingSettings timing, float shoreSeconds = 0f,
                                 float? railDrawnAt = null)
        {
            Sole = sole;
            Cap = cap;
            Gap = Mathf.Max(0f, ladder.TopElevationMeters - (waterline + cap.z - draft));
            Loops = LadderBoardingMath.LoopsForGap(Gap, ladder.RungMetres);
            Heading = LadderBoardingMath.ClimberHeadingFor(ladder.FaceHeadingDegrees);
            _top = ladder.WorldPosition + Vector2.up * ladder.ClimbTopScreenOffset
                 + LadderBoardingMath.ProjectedSeatOffset(ladder.FaceHeadingDegrees,
                     ladder.StandoffMetres, IsoGround.CameraElevationDegrees);
            _bottom = _top - Vector2.up * LadderBoardingMath.ProjectHeight(Gap, IsoGround.CameraElevationDegrees);
            // A boat berthed closer under the wharf than the height between them draws hides the foot of the ladder.
            // The climb then starts at her rail as it is drawn, not behind her at her far side.
            if (railDrawnAt is float rail && rail > _bottom.y && _top.y > _bottom.y)
            {
                _bottom.y = Mathf.Min(rail, _top.y);
                Loops = Mathf.Max(0.5f, Loops * (_top.y - _bottom.y) / LadderBoardingMath.ProjectHeight(Gap, IsoGround.CameraElevationDegrees));
            }
            var defaults = LadderBoardingSettings.Default;
            StepSeconds = timing.WashboardStepSeconds > 0 ? timing.WashboardStepSeconds : defaults.WashboardStepSeconds;
            GripSeconds = timing.WashboardGripSeconds > 0 ? timing.WashboardGripSeconds : defaults.WashboardGripSeconds;
            TransferSeconds = timing.TransitionSeconds > 0 ? timing.TransitionSeconds : defaults.TransitionSeconds;
            ClimbSeconds = Loops * (timing.ClimbLoopSeconds > 0 ? timing.ClimbLoopSeconds : defaults.ClimbLoopSeconds);
            WharfSeconds = Gap > 0 ? Mathf.Max(TransferSeconds, shoreSeconds) : 0f;
            if (Gap <= 0f) TransferSeconds = Mathf.Max(StepSeconds, shoreSeconds);
        }

        public static bool TryCreate(BoatVisualDef visual, Vector2 station, float waterline,
                                     IBoardingLadder ladder, out WashboardCrossing crossing, float shoreSeconds = 0f,
                                     Transform drawnHull = null)
        {
            crossing = default;
            if (visual == null || ladder == null || !TryCap(visual.Deck, station, out var cap))
                return false;
            // Some short rails end aft of the beam. Approach at the selected station.
            station.y = cap.y;
            int hint = -1;
            Vector2 deck = visual.Deck.ClampToWalkable(station, ref hint, out float z);
            if (hint < 0) return false;
            crossing = new WashboardCrossing(new Vector3(deck.x, deck.y, z), cap, waterline,
                visual.ResolveDesignWaterlineMeters(), ladder, GameServices.LadderBoarding, shoreSeconds,
                drawnHull != null ? drawnHull.TransformPoint(cap).y : (float?)null);
            return true;
        }

        // Reverse the geometry, but play the authored downward clips forward.
        public Stage Sample(float seconds, Transform pose, Vector2 wharf, bool descending,
                            out Vector2 feet, out CharacterClip clip, out float progress)
        {
            var stage = SampleUp(descending ? Duration - seconds : seconds, pose, wharf,
                                 out feet, out clip, out progress);
            if (!descending) return stage;
            if (clip == CharacterClip.LadderUp)
            {
                clip = CharacterClip.LadderDown;
                float elapsed = Mathf.Clamp(seconds - WharfSeconds, 0, ClimbSeconds);
                progress = Mathf.Repeat(Loops * (elapsed / ClimbSeconds), 1f);
            }
            else
            {
                clip = CharacterClip.BoardDown;
                progress = 1f - progress;
            }
            return stage;
        }

        private Stage SampleUp(float seconds, Transform pose, Vector2 wharf,
                            out Vector2 feet, out CharacterClip clip, out float progress)
        {
            float t = Mathf.Clamp(seconds, 0f, Duration);
            clip = CharacterClip.Board;
            if (t < StepSeconds)
            {
                // Raise the feet inboard before moving them over the inner edge.
                progress = t / StepSeconds;
                Vector3 high = new Vector3(Sole.x, Sole.y, Cap.z);
                feet = pose.TransformPoint(progress < .5f
                    ? Vector3.Lerp(Sole, high, Mathf.SmoothStep(0, 1, progress * 2))
                    : Vector3.Lerp(high, Cap, Mathf.SmoothStep(0, 1, progress * 2 - 1)));
                return Stage.Step;
            }
            t -= StepSeconds;
            if (t < GripSeconds)
            {
                feet = pose.TransformPoint(Cap);
                clip = Gap > 0f ? CharacterClip.LadderUp : CharacterClip.Board;
                progress = Gap > 0f ? 0f : 1f;
                return Stage.Grip;
            }
            t -= GripSeconds;
            if (t < TransferSeconds || Gap <= 0f)
            {
                progress = Mathf.Clamp01(t / TransferSeconds);
                feet = Vector2.Lerp(pose.TransformPoint(Cap), Gap > 0f ? _bottom : wharf,
                                    Mathf.SmoothStep(0, 1, progress));
                if (Gap > 0f)
                {
                    // Keep the grip from the cap until the first rung, without a second vault.
                    clip = CharacterClip.LadderUp;
                    progress = 0f;
                }
                return Stage.Transfer;
            }
            t -= TransferSeconds;
            if (t < ClimbSeconds)
            {
                float u = t / ClimbSeconds;
                feet = Vector2.Lerp(_bottom, _top, u);
                clip = CharacterClip.LadderUp;
                progress = Mathf.Repeat(u * Loops, 1f);
                return Stage.Rungs;
            }
            progress = Mathf.Clamp01((t - ClimbSeconds) / WharfSeconds);
            feet = Vector2.Lerp(_top, wharf, Mathf.SmoothStep(0, 1, progress));
            return Stage.Wharf;
        }

        private static bool TryCap(BoatDeckDef deck, Vector2 station, out Vector3 cap)
        {
            if (TryStrip(deck, station, out cap, out _)) return true;
            if (deck == null || deck.Areas == null) return false;

            // Keep to the ladder side on hulls with only a short strip (e.g. an aft cockpit).
            float best = float.PositiveInfinity;
            foreach (var area in deck.Areas)
            {
                if (area == null || area.Kind != DeckAreaKind.Washboard || !area.IsUsable()
                    || Mathf.Sign(area.Bounds.x + area.Bounds.z) != Mathf.Sign(station.x)) continue;
                var nearest = DeckAreaMath.ClosestPointOnOutline(area, station, out float distance);
                if (distance >= best) continue;
                best = distance;
                cap = new Vector3(nearest.x, nearest.y, DeckAreaMath.HeightAt(area.HeightPlane, nearest));
            }
            return best < float.PositiveInfinity;
        }

        public static bool TryStrip(BoatDeckDef deck, Vector2 station, out Vector3 point, out float outerX)
        {
            point = default;
            outerX = 0f;
            if (deck == null || deck.Areas == null) return false;
            for (int i = 0; i < deck.Areas.Length; i++)
            {
                DeckArea a = deck.Areas[i];
                if (a == null || a.Kind != DeckAreaKind.Washboard || !a.IsUsable()) continue;
                if (station.y < a.Bounds.y || station.y > a.Bounds.w) continue;
                if (Mathf.Sign(a.Bounds.x + a.Bounds.z) != Mathf.Sign(station.x)) continue;   // the other side
                float lo = float.PositiveInfinity, hi = float.NegativeInfinity;
                Vector2[] o = a.Outline;
                for (int k = 0; k < o.Length; k++)
                {
                    Vector2 p = o[k], q = o[(k + 1) % o.Length];
                    if ((p.y <= station.y) == (q.y <= station.y)) continue;
                    float x = p.x + (station.y - p.y) * (q.x - p.x) / (q.y - p.y);
                    lo = Mathf.Min(lo, x);
                    hi = Mathf.Max(hi, x);
                }
                if (hi < lo) continue;
                var mid = new Vector2(0.5f * (lo + hi), station.y);
                point = new Vector3(mid.x, mid.y, deck.HeightAt(i, mid));
                outerX = station.x >= 0f ? hi : lo;
                return true;
            }
            return false;
        }
    }
}
