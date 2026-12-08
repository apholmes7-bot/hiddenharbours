using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>How a carried load is drawn, for whoever draws it</b>: a machine carrying an
    /// <see cref="ILiftable"/> (forks, today) tells the load's presenter where it sits in the machine's
    /// picture: the sorting order to draw at (one rung over her), and the occluder id range her nearer
    /// parts have marked, so a mast or fork frame in front of the load covers it and the blades under it
    /// do not.
    ///
    /// <para>The load's own drawn HEIGHT is already on the load (<see cref="ILiftable"/> base height,
    /// set by the carrier each frame); this view is only the sort and the occlusion, which belong to the
    /// machine's picture and so cannot live on the load. Readers never name the carrier's class
    /// (rule 4).</para>
    /// </summary>
    public interface ICarriedLoadView
    {
        /// <summary>The load being carried, or null.</summary>
        ILiftable Load { get; }

        /// <summary>True when the machine has a posed picture to draw the load in (a baked body). False for
        /// a machine with no body (a test stand-in): a presenter then draws the load its own way.</summary>
        bool DrawsLoad { get; }

        /// <summary>
        /// Where the load's BASE CENTRE is drawn, in world (screen-plane) units: the machine's root plus
        /// the load's place on her blades and its base height, projected through her rig's own camera
        /// (ground depth x sin(elevation), height x cos(elevation)), the projection her picture is drawn
        /// in. Differs from <see cref="ILiftable.Position"/>, which is the load's plan footprint for the
        /// sim (set-down room, spots); a presenter draws here so the load sits on the drawn blades.
        /// </summary>
        Vector2 LoadDrawnWorldPosition { get; }

        /// <summary>The order the load draws at: one rung over the machine's whole picture.</summary>
        int LoadSortingOrder { get; }

        /// <summary>The lowest occluder id the load's occludable sprite discards against (/255), or 0
        /// when the machine's picture cannot hide anything.</summary>
        float LoadOccluderId { get; }

        /// <summary>The top of the machine's occluder id block (/255), or 0.</summary>
        float LoadOccluderIdTop { get; }
    }

    /// <summary>
    /// The live carriers, so a load's presenter can find the one carrying it. A fixed-capacity list,
    /// registered on enable and dropped on disable; the lookup allocates nothing. Not saved: where a load
    /// is carried is session state.
    /// </summary>
    public static class CarriedLoads
    {
        private const int InitialCapacity = 16;
        private static readonly List<ICarriedLoadView> s_carriers = new List<ICarriedLoadView>(InitialCapacity);

        public static void Register(ICarriedLoadView carrier)
        {
            if (carrier != null && !s_carriers.Contains(carrier)) s_carriers.Add(carrier);
        }

        public static void Unregister(ICarriedLoadView carrier) => s_carriers.Remove(carrier);

        /// <summary>The carrier holding <paramref name="load"/>, if any.</summary>
        public static bool TryFor(ILiftable load, out ICarriedLoadView view)
        {
            view = null;
            if (load == null) return false;
            for (int i = 0; i < s_carriers.Count; i++)
            {
                ICarriedLoadView c = s_carriers[i];
                if (c != null && ReferenceEquals(c.Load, load))
                {
                    view = c;
                    return true;
                }
            }
            return false;
        }

        /// <summary>Forget every carrier (teardown and tests).</summary>
        public static void Clear() => s_carriers.Clear();
    }
}
