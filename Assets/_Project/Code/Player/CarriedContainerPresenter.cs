using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Player
{
    /// <summary>
    /// <b>The picture of a container lifted by hand</b> (a fish tray, a clam tote, a lobster crate): one of its
    /// Def's standing pictures, chosen by how full its hold is (empty, part, full; the threshold is data on the
    /// Def) and by the facing the carrier gives it. It owns no state: the hold is the
    /// <see cref="IHold"/> on the same object (<see cref="CarriableBucket"/>), and the facing is whatever the
    /// carrier last showed it.
    ///
    /// <para><b>Budget (rule 7).</b> Read each frame as two integer compares against what it last drew; the
    /// sprite is written only when the fill picture or the facing changes. No allocation, no Find, no event
    /// subscriptions to forget: any path that changes the hold (a catch stowed, a sale, a gift) shows on the
    /// next frame.</para>
    ///
    /// <para><b>Carried with the existing held presentation.</b> The character rig has no two-hand carry pose
    /// yet, so the container is drawn as its own sprite where the carrier pins a held thing. The grip points
    /// are on the Def for the day that pose lands.</para>
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    [AddComponentMenu("Hidden Harbours/Carried Container Presenter")]
    public sealed class CarriedContainerPresenter : MonoBehaviour
    {
        [SerializeField, Tooltip("The container this draws.")]
        private DeckContainerDef _def;

        [SerializeField, Tooltip("Its renderer. Auto-resolved off this object when empty.")]
        private SpriteRenderer _renderer;

        [SerializeField, Range(0, DeckContainerDef.StandingFacings - 1),
         Tooltip("The standing frame it shows (0 = N, clockwise). Set from the carrier's facing while carried; " +
                 "it keeps the last one when set down.")]
        private int _frame;

        private IHold _hold;
        private int _shownUnits = -1, _shownFrame = -1;
        private CarriedContainerFill _fill;

        /// <summary>The Def it draws.</summary>
        public DeckContainerDef Def => _def;

        /// <summary>The fill picture it shows now.</summary>
        public CarriedContainerFill Fill => _fill;

        /// <summary>The standing frame it shows now (0 = N, clockwise).</summary>
        public int Frame => _frame;

        /// <summary>Wire it in one call (builder / tests) and draw at once.</summary>
        public void Configure(DeckContainerDef def, SpriteRenderer renderer, int frame = 0)
        {
            _def = def;
            if (renderer != null) _renderer = renderer;
            _frame = Wrap(frame);
            _hold = null;
            RefreshNow();
        }

        /// <summary>The carrier's facing (0 = N, clockwise): the container turns with him.</summary>
        public void SetCarrierFacing(int carrierFacing)
        {
            _frame = DeckContainerDef.FrameForCarrierFacing(carrierFacing);
            Refresh(false);
        }

        /// <summary>Choose and apply the picture now.</summary>
        public void RefreshNow() => Refresh(true);

        private void LateUpdate() => Refresh(false);

        private void Refresh(bool force)
        {
            if (_def == null) return;
            if (_renderer == null) _renderer = GetComponent<SpriteRenderer>();
            _hold ??= GetComponent<IHold>();
            int units = _hold != null ? _hold.UsedUnits : 0;
            if (!force && units == _shownUnits && _frame == _shownFrame) return;
            _shownUnits = units;
            _shownFrame = _frame;
            _fill = _def.FillFor(units);
            Sprite wanted = _def.StandingSpriteFor(_fill, _frame);
            if (_renderer != null && _renderer.sprite != wanted) _renderer.sprite = wanted;
        }

        private static int Wrap(int frame)
            => ((frame % DeckContainerDef.StandingFacings) + DeckContainerDef.StandingFacings) % DeckContainerDef.StandingFacings;
    }
}
