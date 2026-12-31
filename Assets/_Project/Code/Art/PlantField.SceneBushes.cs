using System;
using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Art
{
    // Bushes the scene drew itself before the field had their kind stand in the field instead: same place, same kind,
    // the field's own picture, so they part, press, swing, cast and turn with the seasons like the others.
    public sealed partial class PlantField
    {
        readonly List<SpriteRenderer> _sceneBushes = new List<SpriteRenderer>();

        /// <summary>The scene's own bushes this field draws now.</summary>
        public IReadOnlyList<SpriteRenderer> SceneBushes => _sceneBushes;

        void TakeInSceneBushes(bool draw)
        {
            if (!Application.isPlaying) return;
            if (!draw || Give == null || Give.SceneBushes == null || Give.SceneBushes.Length == 0)
            {
                foreach (var bush in _sceneBushes) Show(bush, true);
                _sceneBushes.Clear();
                return;
            }
            // Kept from an earlier build: they are hidden already and only need their place in the new list of plants.
            foreach (var binder in FindObjectsByType<SpriteLightBinder>(FindObjectsSortMode.None))
                if (binder.gameObject.scene == gameObject.scene && binder.TryGetComponent(out SpriteRenderer sprite) &&
                    sprite.enabled && sprite.sprite != null && SpeciesOf(sprite.name, out _) != null) _sceneBushes.Add(sprite);
            _sceneBushes.RemoveAll(b => b == null);
            foreach (var bush in _sceneBushes)
            {
                Vector2 at = bush.transform.position;
                var site = new Site { X = at.x, Y = at.y, Z = _ground.Sample(at.x, at.y).Elevation, Def = SpeciesOf(bush.name, out int variant), Variant = variant };
                RefreshSite(site); _sites.Add(site);
                Show(bush, false);
            }
        }

        // The scene names one after its kind and its picture: BeakedHazelnut_2.
        PlantSpeciesDef SpeciesOf(string bush, out int variant)
        {
            int cut = bush.IndexOf('_');
            variant = cut > 0 && int.TryParse(bush.Substring(cut + 1), out int n) ? n & 3 : 0;
            string key = cut > 0 ? bush.Substring(0, cut) : bush;
            if (Array.IndexOf(Give.SceneBushes, key) < 0) return null;
            foreach (var s in Species) if (s != null && s.SpeciesKey == key) return s;
            return null;
        }

        static void Show(SpriteRenderer bush, bool on)
        {
            if (bush == null) return;
            bush.enabled = on;
            if (bush.TryGetComponent(out SpriteShadow shadow)) shadow.enabled = on;
        }
    }
}
