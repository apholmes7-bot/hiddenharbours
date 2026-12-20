using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Art
{
    public sealed partial class IsoCharacterFigureRenderer
    {
        // Park geometry and its matching shader bindings together. The clock, animation,
        // skeleton, prop sockets, renderer, depth id and overlay all stay on the wearer.
        sealed class Binding
        {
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
            if (!outfit || outfit.Wearer != _def || !outfit.BindMesh) return null;
            var parked = new Binding();
            parked.Exchange(this);
            try
            {
                _attire = outfit;
                ReadBindMesh(_def);
                BuildRampTextures(_def);
                BuildMaterial(_def);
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
            // Map by name. Garment palettes and even the material order change with the cut.
            if (colours != null)
                for (int i = 0; i < ramps.Length; ++i)
                {
                    string slot = ActiveMaterials[i].Name;
                    if (!(slot.StartsWith("hair", System.StringComparison.Ordinal) ||
                          slot.StartsWith("beard", System.StringComparison.Ordinal) || slot == "brow")) continue;
                    for (int j = 0; j < colours.Length; ++j)
                        if (slot == _def.Materials[j].Name && colours[j].Length == ramps[i].Length)
                            ramps[i] = colours[j];
                }
            Repaint(ramps);
            binding.Exchange(this);
        }
    }
}
