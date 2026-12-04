using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.App;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>Her pot's splash, coming up and going over, breaks on the water beside her hull at the hauler: out
    /// to starboard of the rail, never at the rail on her deck, and on the sheet's pixel grid.</summary>
    public partial class NpcPotBoatsPlayTests
    {
        [UnityTest]
        public IEnumerator HaulEndAndSet_TheSplashBreaksBesideHerHull_OutboardOfTheRail()
        {
            Assert.IsTrue(_boats.TryBind(_def, _hull));
            Assert.Greater(_def.Trap.SplashBurstFrames.Length, 0, "her pots carry a splash");
            float ppu = _def.Trap.SplashBurstFrames[0].pixelsPerUnit;
            const int pot = 2;

            // Coming up: the last of the haul, then aboard.
            yield return At(_today.HaulStart[pot] + 0.95 * _def.HaulSeconds);
            Vector2? before = TrapSplashFx.LastAt;
            double aboard = _today.HaulEnd[pot] + 0.1 * _def.DeckWorkSeconds;
            yield return At(aboard);
            AssertBesideHer(aboard, before, ppu, "the haul-end break");

            // Going over: aboard, then the set.
            yield return At(_today.SetStart[pot] - 0.5);
            before = TrapSplashFx.LastAt;
            double setting = _today.SetStart[pot] + 0.05 * _def.SetSeconds;
            yield return At(setting);
            AssertBesideHer(setting, before, ppu, "the set");
        }

        void AssertBesideHer(double t, Vector2? before, float ppu, string what)
        {
            NpcPotBoatPose pose = _today.PoseAt(t);
            Assert.IsTrue(TrapSplashFx.LastAt.HasValue && TrapSplashFx.LastAt != before, $"{what}: a splash played");
            Vector2 drawn = TrapSplashFx.LastAt.Value;
            Vector2 expected = WaterBreak.SnapToArtGrid(
                NpcPotBoats.DrawnBreakPoint(_def, Rail(pose), pose.HeadingDegrees, _hull), ppu);
            Assert.That((drawn - expected).magnitude, Is.LessThan(1e-4f),
                        $"{what}: where the pot breaks the water, on the water her picture is drawn on");
            Vector2 at = BackToHerPlan(drawn);   // where her rail and her beam are measured

            Vector2 starboard = NpcPotDay.Starboard(pose.HeadingDegrees);
            float across = Vector2.Dot(at - pose.Position, starboard);
            Assert.That(across, Is.GreaterThan(_def.HaulerLocalMeters.x + 0.5f * _def.HaulBreakOutMeters),
                        $"{what}: outboard of her rail, off her deck");
            Assert.That(across, Is.LessThan(_def.LayAlongsideMeters), $"{what}: beside her, not out at the pot");
        }

        /// <summary>Undo <see cref="WaterBreak.ToHerPicture"/> for the fixture's hull (identity when she carries
        /// no measured outline or tide ride).</summary>
        Vector2 BackToHerPlan(Vector2 drawn)
        {
            IHullPresence hull = _hull.GetComponentInParent<IHullPresence>();
            if ((hull as Object) == null || !(hull.Footprint.HalfLength > 0f))
                return drawn - Vector2.up * WaterBreak.PictureRiseOf(_hull);
            Vector2 c = hull.Footprint.Center;
            Vector2 d = drawn - Vector2.up * hull.PictureRise - c;
            return c + new Vector2(d.x, d.y / hull.PictureForeshortenY);
        }
    }
}
