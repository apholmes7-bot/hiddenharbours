using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>Only the differences from the wearer's rig 12 bind. No extra joints or clips.</summary>
    public sealed class CharacterAttireDef : ScriptableObject
    {
        public string Id;
        public CharacterSkinDef Wearer;
        public CharacterSkinDef.Material[] Materials;
        [HideInInspector] public string Patch;
        public TextAsset Palette;
        public int PaletteRow;
        public int PaletteWidth;
        public int PersonRow;

        // Clothes keep their own colours. Hair and brow slots can move between
        // cuts, so map by name both in the baker and during a live repaint.
        public bool ApplyPerson(Color32[][] ramps, Color32[][] colours)
        {
            bool changed = false;
            for (int i = 0; i < ramps.Length; ++i)
            {
                string slot = Materials[i].Name;
                if (!(slot.StartsWith("hair", StringComparison.Ordinal) ||
                      slot.StartsWith("beard", StringComparison.Ordinal) || slot == "brow")) continue;
                for (int j = 0; j < colours.Length; ++j)
                    if (slot == Wearer.Materials[j].Name && colours[j].Length == ramps[i].Length)
                    {
                        for (int k = 0; k < ramps[i].Length; ++k)
                            changed |= !ramps[i][k].Equals(colours[j][k]);
                        ramps[i] = colours[j];
                    }
            }
            return changed;
        }

        // A custom recipe can differ from both the preset and the named cast
        // repaint. Check once at repaint time, never when switching outfits.
        public bool MatchesPerson(Color32[][] ramps)
        {
            if (PersonRow == PaletteRow) return false;
            byte[] rgb = Convert.FromBase64String(Palette.text);
            for (int m = 0; m < ramps.Length; m++)
                for (int x = 0; x < ramps[m].Length; x++)
                {
                    int i = 3 * ((PersonRow + m) * PaletteWidth + x);
                    Color32 c = ramps[m][x];
                    if (rgb[i] != c.r || rgb[i + 1] != c.g || rgb[i + 2] != c.b) return false;
                }
            return true;
        }

        // Each stream is independent: a new material number needn't copy the geometry.
        // A nonzero span copies consecutive values from the ordinary bind. Zero
        // introduces one literal. RigMeshBuilder's triangle fans need only their sizes.
        static T[] Read<T>(BinaryReader input, T[] source, int count, Func<BinaryReader,T> literal)
        {
            var result = new T[count];
            for (int i = 0; i < count;)
            {
                int length = input.ReadUInt16();
                if (length == 0) result[i++] = literal(input);
                else
                {
                    Array.Copy(source, input.ReadUInt16(), result, i, length);
                    i += length;
                }
            }
            return result;
        }

        static Vector3 Position(BinaryReader r) => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
        static Vector4 Attribute(BinaryReader r) => new Vector4(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
        static BoneWeight Weight(BinaryReader r) => new BoneWeight
        {
            boneIndex0 = r.ReadByte(), weight0 = r.ReadSingle(),
            boneIndex1 = r.ReadByte(), weight1 = r.ReadSingle()
        };

        static BoneWeight SkirtWeight(BinaryReader r)
        {
            BoneWeight weight = Weight(r);
            weight.boneIndex2 = r.ReadByte();
            weight.weight2 = r.ReadSingle();
            return weight;
        }

        public static Vector4[] Channel(Mesh mesh, int channel)
        {
            var values = new List<Vector4>(mesh.vertexCount);
            mesh.GetUVs(channel, values);
            return values.ToArray();
        }

        // Called only during setup. The caller owns the temporary mesh.
        public Mesh Expand()
        {
            Mesh source = Wearer.BindMesh;
            using var data = new MemoryStream(Convert.FromBase64String(Patch));
            using var input = new BinaryReader(new DeflateStream(data, CompressionMode.Decompress));
            // Zero cannot be a vertex count. It marks three-weight literals.
            int count = input.ReadUInt16();
            bool skirtWeights = count == 0;
            if (skirtWeights) count = input.ReadUInt16();
            var vertices = Read(input, source.vertices, count, Position);
            var normals = Read(input, source.normals, count, Position);
            var weights = Read(input, source.boneWeights, count, skirtWeights ? (Func<BinaryReader, BoneWeight>)SkirtWeight : Weight);
            var attributes = Read(input, Channel(source, 0), count, Attribute);
            var face = Read(input, Channel(source, 1), count, Attribute);
            var mark = Read(input, Channel(source, 2), count, Attribute);
            var triangles = new List<int>();
            for (int first = 0; first < count;)
            {
                int corners = input.ReadByte();
                if (corners < 3 || first + corners > count) throw new InvalidDataException(Id);
                for (int i = 1; i < corners - 1; i++)
                {
                    triangles.Add(first);
                    triangles.Add(first + i);
                    triangles.Add(first + i + 1);
                }
                first += corners;
            }
            var mesh = new Mesh { vertices = vertices, normals = normals, boneWeights = weights };
            mesh.SetUVs(0, attributes);
            mesh.SetUVs(1, face);
            mesh.SetUVs(2, mark);
            mesh.SetTriangles(triangles, 0);
            return mesh;
        }
    }
}
