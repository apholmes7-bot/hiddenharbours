using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Art
{
    public sealed partial class IsoCharacterFigureRenderer
    {
        // The cast shares one immutable, point-sampled weather page. Custom hair
        // colours temporarily use the existing private repaint path.
        sealed class Page
        {
            public TextAsset Source;
            public Texture2D Texture;
            public int Users;

            static readonly Dictionary<TextAsset, Page> Pages = new Dictionary<TextAsset, Page>();

            public static Page Acquire(CharacterAttireDef outfit)
            {
                var source = outfit.Palette;
                if (!Pages.TryGetValue(source, out var page))
                {
                    byte[] rgb = System.Convert.FromBase64String(source.text);
                    int width = outfit.PaletteWidth;
                    var texture = new Texture2D(width, rgb.Length / (3 * width), TextureFormat.RGB24, false, false)
                    {
                        name = "HHWeatherPalette",
                        hideFlags = HideFlags.HideAndDontSave,
                        filterMode = FilterMode.Point,
                        wrapMode = TextureWrapMode.Clamp,
                    };
                    texture.LoadRawTextureData(rgb);
                    texture.Apply(false, true);
                    page = new Page { Source = source, Texture = texture };
                    Pages.Add(source, page);
                }
                ++page.Users;
                return page;
            }

            public void Release()
            {
                if (--Users != 0) return;
                Pages.Remove(Source);
                DestroySafely(Texture);
            }
        }

        Page _page;
        int _paletteRow;
        static readonly int PaletteRows = Shader.PropertyToID("_HHFigurePaletteRows");

        void UsePalette(Color32[][] ramps, int row)
        {
            _paletteRow = row;
            ShownRamps = ramps;
            _page = Page.Acquire(_attire);
            _rampTex = _darkRampTex = _stepRampTex = _page.Texture;
        }

        void SetPaletteRows(bool ink)
        {
            if (_attire == null) return;
            int row = _paletteRow;
            _facetMaterial.SetVector(PaletteRows, _page == null ? Vector4.zero :
                new Vector4(row, row + (ink ? 2 : 1) * _attire.Materials.Length, 0, 0));
        }

        // Park geometry and its matching shader bindings together. The clock, animation,
        // skeleton, prop sockets, renderer, depth id and overlay all stay on the wearer.
        sealed class Binding
        {
            Page page;
            int paletteRow;
            Mesh posedMesh;
            Material facetMaterial;
            Texture2D rampTex, darkRampTex, stepRampTex;
            Vector3[] srcVerts, srcNorms, outVerts, outNorms, smoothBind;
            BoneWeight[] weights;
            int[] triangles, faceStarts, faceCounts, smoothFaces;
            Vector4[] marks;
            Vector4 faceUniform;
            bool inkApplied;
            Color32[][] ShownRamps;
            CharacterAttireDef attire;

            public void Exchange(IsoCharacterFigureRenderer f)
            {
                (paletteRow, f._paletteRow) = (f._paletteRow, paletteRow);
                (page, f._page) = (f._page, page);
                (posedMesh, f._posedMesh) = (f._posedMesh, posedMesh);
                (facetMaterial, f._facetMaterial) = (f._facetMaterial, facetMaterial);
                (rampTex, f._rampTex) = (f._rampTex, rampTex);
                (darkRampTex, f._darkRampTex) = (f._darkRampTex, darkRampTex);
                (stepRampTex, f._stepRampTex) = (f._stepRampTex, stepRampTex);
                (srcVerts, f._srcVerts) = (f._srcVerts, srcVerts);
                (srcNorms, f._srcNorms) = (f._srcNorms, srcNorms);
                (outVerts, f._outVerts) = (f._outVerts, outVerts);
                (outNorms, f._outNorms) = (f._outNorms, outNorms);
                (smoothBind, f._smoothBind) = (f._smoothBind, smoothBind);
                (weights, f._weights) = (f._weights, weights);
                (triangles, f._triangles) = (f._triangles, triangles);
                (faceStarts, f._faceStarts) = (f._faceStarts, faceStarts);
                (faceCounts, f._faceCounts) = (f._faceCounts, faceCounts);
                (smoothFaces, f._smoothFaces) = (f._smoothFaces, smoothFaces);
                (marks, f._marks) = (f._marks, marks);
                (faceUniform, f._faceUniform) = (f._faceUniform, faceUniform);
                (inkApplied, f._inkApplied) = (f._inkApplied, inkApplied);
                (ShownRamps, f.ShownRamps) = (f.ShownRamps, ShownRamps);
                (attire, f._attire) = (f._attire, attire);
            }

            public void Dispose()
            {
                DestroySafely(posedMesh);
                DestroySafely(facetMaterial);
                if (page != null) { page.Release(); return; }
                DestroySafely(rampTex);
                DestroySafely(darkRampTex);
                DestroySafely(stepRampTex);
            }
        }

        Binding _winter, _rain, _worn;
        CharacterAttireDef _attire;
        CharacterSkinDef.Material[] ActiveMaterials => _attire != null ? _attire.Materials : _def.Materials;
        public CharacterAttireDef Attire => _attire;

        internal void PrepareOutfits(CharacterVisualDef visual)
        {
            _winter = Prepare(visual.WinterOutfit);
            _rain = Prepare(visual.RainOutfit);
        }

        Binding Prepare(CharacterAttireDef outfit)
        {
            if (!outfit || outfit.Wearer != _def || string.IsNullOrEmpty(outfit.Patch) || !outfit.Palette) return null;
            var parked = new Binding();
            parked.Exchange(this);
            try
            {
                _attire = outfit;
                var expanded = outfit.Expand();
                try { ReadBindMesh(_def, expanded); }
                finally { DestroySafely(expanded); }
                UsePalette(RampsOf(_def, null), outfit.PaletteRow);
                BuildMaterial(_def);
                SetPaletteRows(false);
            }
            finally { parked.Exchange(this); }
            return parked;
        }

        public void Dress(WeatherOutfit outfit)
        {
            Binding next = outfit == WeatherOutfit.Winter ? _winter : outfit == WeatherOutfit.Rain ? _rain : null;
            if (next == _worn) return;
            _worn?.Exchange(this);
            next?.Exchange(this);
            _worn = next;
            _meshFilter.sharedMesh = _posedMesh;
            _meshRenderer.sharedMaterial = _facetMaterial;
            DrawnStateKey = null; // even a paused idle needs its new vertices posed
            SyncInk();
        }

        void ReleaseOutfits()
        {
            _winter?.Dispose();
            _rain?.Dispose();
            _winter = _rain = _worn = null;
            _attire = null;
        }

        void RepaintWardrobe(Color32[][] colours)
        {
            var active = _worn;
            active?.Exchange(this);
            Repaint(RampsOf(_def, colours));
            PaintPerson(_winter, colours);
            PaintPerson(_rain, colours);
            active?.Exchange(this);
        }

        void PaintPerson(Binding binding, Color32[][] colours)
        {
            if (binding == null) return;
            binding.Exchange(this);
            var ramps = RampsOf(_def, null);
            int row = _attire.PaletteRow;
            if (colours != null && _attire.ApplyPerson(ramps, colours))
                row = _attire.MatchesPerson(ramps) ? _attire.PersonRow : -1;
            Repaint(ramps, row);
            binding.Exchange(this);
        }
    }
}
