using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// <b>A villager's own person colours over the outfit they wear.</b> A villager's baked outfit keeps its base
    /// preset's hair and trim colour (the outfit bake changes clothes, never the person), so a villager whose build
    /// gives a different hair or trim is painted over once the mesh figure exists
    /// (<see cref="CharacterBuilder.TryRepaint"/>). Placed by the villager-outfits layer-refresh step, only on a
    /// villager whose build carries such a key.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CastFigureColours : MonoBehaviour
    {
        [SerializeField] CharacterBuildDef _build;
        [Tooltip("The preset the outfit is baked over (its person): the contract preset whose values the build's keys replace.")]
        [SerializeField] string _basePreset = "";

        IsoCharacterFigureRenderer _painted;
        bool _refused;

        public CharacterBuildDef Build => _build;
        public string BasePreset => _basePreset;

        /// <summary>True once the current ashore figure carries the build's person colours.</summary>
        public bool Painted => _painted != null;

        /// <summary>True when painting was refused (and logged once).</summary>
        public bool Refused => _refused;

        public void Configure(CharacterBuildDef build, string basePreset)
        {
            _build = build;
            _basePreset = basePreset ?? "";
            _painted = null;
            _refused = false;
        }

        void LateUpdate()
        {
            if (_refused || _build == null) return;
            var presenter = GetComponent<CharacterFigurePresenter>();
            var figure = presenter != null ? presenter.AshoreFigure : null;
            if (figure == null || !figure.IsConfigured || figure == _painted) return;
            // The ashore figure's own def: the presenter's Skin names the ABOARD figure's def only, and is null for a
            // villager who has only ever stood ashore.
            if (!CharacterBuilder.TryRepaint(CharacterBuilderDef.LoadShipped(), figure.SkinDef, _basePreset, _build,
                    out Color32[][] colours, out string problem))
            {
                _refused = true;
                Debug.LogError($"[CastFigureColours] {name}: {problem}", this);
                return;
            }
            figure.Recolour(colours);
            _painted = figure;
        }
    }
}
