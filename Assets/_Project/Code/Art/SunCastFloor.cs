using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// <b>Where a standing picture stops casting.</b> Data on a caster's renderer that the
    /// <see cref="SunCasterInstaller"/> hands to the <see cref="SpriteShadow"/> it installs there
    /// (<see cref="SpriteShadow.CastFloorBelowPivot"/>): rows of the picture drawn more than
    /// <see cref="MetresBelowPivot"/> under the pivot throw no sun silhouette.
    ///
    /// <para>For a building whose pivot is the centre of its ground footprint: its front wall is drawn below the
    /// pivot and rakes as the wall it is, but low entry steps drawn out below that wall's foot carry no height in
    /// the picture, so the shadow would rake them south like a slab as tall as the wall. The floor is the wall's
    /// foot, measured from the building's own footprint by the step that stands this (never typed).</para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SunCastFloor : MonoBehaviour
    {
        [Tooltip("How far below the renderer's pivot (local units; metres at scale 1) its picture still casts a " +
                 "sun shadow. Lower rows (low entry steps below the front wall's foot) cast none.")]
        [Min(0f)] [SerializeField] private float _metresBelowPivot;

        public float MetresBelowPivot => _metresBelowPivot;

        public void Configure(float metresBelowPivot) => _metresBelowPivot = Mathf.Max(0f, metresBelowPivot);
    }
}
