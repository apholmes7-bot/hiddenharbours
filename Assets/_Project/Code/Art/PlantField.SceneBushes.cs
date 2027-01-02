using System;
using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Art
{
    // Bushes the scene draws itself keep their own picture, light, season and shadow. While somebody is near, or they
    // still swing behind him, their own shader leans that picture by the sums the field's plants use, a whole art pixel
    // at a time. All others keep the material they came with.
    public sealed partial class PlantField
    {
        sealed class SceneBush { public SpriteRenderer Sprite; public Vector2 Root; public Material Plain, Giving; public bool Near, NearNow; }

        static readonly int GiveBushId = Shader.PropertyToID("_GiveBush");
        // The least free rim round a bush in its sheet, metres: it leans no further, so it never reaches the next picture.
        const float SheetRim = 5f / PlantPixelsPerMetre;

        readonly List<SceneBush> _sceneBushes = new List<SceneBush>();
        readonly Dictionary<PlantGiveKind, Material> _bushMaterials = new Dictionary<PlantGiveKind, Material>();

        /// <summary>The scene's own bushes that give way.</summary>
        public IEnumerable<SpriteRenderer> SceneBushes { get { foreach (var b in _sceneBushes) yield return b.Sprite; } }

        // What stands in the field's own scene and is switched on; another region's is never looked at.
        IEnumerable<T> InThisScene<T>() where T : Component
        {
            foreach (GameObject root in gameObject.scene.GetRootGameObjects())
            {
                if (!root.activeInHierarchy) continue;
                foreach (T one in root.GetComponentsInChildren<T>()) yield return one;
            }
        }

        void FindSceneBushes()
        {
            ForgetSceneBushes();
            if (!Application.isPlaying || Give == null || Give.SceneBushes == null || Give.SceneBushes.Length == 0) return;
            foreach (var binder in InThisScene<SpriteLightBinder>())
            {
                if (!binder.TryGetComponent(out SpriteRenderer sprite) || sprite.sharedMaterial == null) continue;
                int cut = binder.name.IndexOf('_'); // BeakedHazelnut_2
                string key = cut > 0 ? binder.name.Substring(0, cut) : binder.name;
                var kind = Array.IndexOf(Give.SceneBushes, key) < 0 ? null : Give.KindOf(key);
                PlantSpeciesDef species = null;
                foreach (var s in Species) if (s != null && s.SpeciesKey == key) species = s;
                if (kind == null || species == null) continue;
                if (!_bushMaterials.TryGetValue(kind, out var giving))
                {
                    giving = new Material(sprite.sharedMaterial) { name = sprite.sharedMaterial.name + " (near)", hideFlags = HideFlags.DontSave };
                    giving.EnableKeyword(GiveKeyword);
                    giving.SetVector(GiveSwingId, SwingOf(kind));
                    giving.SetVector(GivePressId, new Vector4(kind.Press, kind.PressTime, 0f, 1f));
                    giving.SetVector(GiveBushId, new Vector4(species.StandingHeightM, SheetRim, Give.SceneBushLean, 0f));
                    _bushMaterials[kind] = giving;
                }
                _sceneBushes.Add(new SceneBush { Sprite = sprite, Root = sprite.transform.position, Plain = sprite.sharedMaterial, Giving = giving });
            }
        }

        void ForgetSceneBushes()
        {
            foreach (var b in _sceneBushes) if (b.Near && b.Sprite != null) b.Sprite.sharedMaterial = b.Plain;
            _sceneBushes.Clear();
            foreach (var material in _bushMaterials.Values) Scrap(material);
            _bushMaterials.Clear();
        }

        void StirSceneBushes(Rect box)
        {
            foreach (var b in _sceneBushes) if (box.Contains(b.Root)) b.NearNow = true;
        }

        void DressSceneBushes()
        {
            foreach (var b in _sceneBushes)
            {
                if (b.Near != b.NearNow && b.Sprite != null) b.Sprite.sharedMaterial = b.NearNow ? b.Giving : b.Plain;
                b.Near = b.NearNow; b.NearNow = false;
            }
        }
    }
}
