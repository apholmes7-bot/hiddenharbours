using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tools.Editor
{
    /// <summary>
    /// Makes the game's helm dash assets from the art's own records
    /// (<c>docs/art/rigs/ui/helm-dashes-1/data/dashes</c>), so no place or size is typed by hand. Run it
    /// again after a record changes: assets are updated in place and keep their guids.
    /// </summary>
    public static class HelmDashImport
    {
        public const string Records = "docs/art/rigs/ui/helm-dashes-1/data/dashes";
        public const string DashFolder = "Assets/_Project/Data/Resources/Boats/HelmDashes";
        public const string PieceFolder = "Assets/_Project/Data/Boats/HelmPieces";
        /// <summary>The pieces a dash draws in her own cut: a tiller with the parts her card shows and no others.</summary>
        public const string CardPieceFolder = "Assets/_Project/Data/Boats/HelmDashPieces";
        const string Ledger = "Assets/Tests/EditMode/Fixtures/DefIdentityAdditions/";
        static readonly string[] CardParts = { HelmDashDef.ArmPart, HelmDashDef.ThrottlePart, HelmDashDef.RunLampsPart };
        public const string BoatFolder = "Assets/_Project/Data/Boats";
        const string GearPiece = "helm_piece.gear";
        const string TankKind = "new:PortableTank";
        const string TillerCardKind = "stern";

        [Serializable] sealed class Record
        {
            public string id, kind, tiller;
            public string[] hulls;
            public SternRecord stern;
            public Lists lists;
        }
        [Serializable] sealed class SternRecord { public int[] pivot, canvas; }
        [Serializable] sealed class Lists { public List full; }
        [Serializable] sealed class List { public Slot[] pieces; }
        [Serializable] sealed class Slot { public string kind, piece; public int[] at; }

        [MenuItem("Hidden Harbours/Art/Import Helm Dashes")]
        public static void Run()
        {
            Directory.CreateDirectory(DashFolder);
            Directory.CreateDirectory(CardPieceFolder);
            AssetDatabase.Refresh();
            var pieces = Load<HelmPieceDef>(PieceFolder).ToDictionary(p => p.Id);
            var inGame = new HashSet<string>(Load<BoatHullDef>(BoatFolder).Select(h => h.Id));

            // One hull, one dash: a record of her own beats one she shares with others.
            var records = Directory.GetFiles(Records, "*.json").OrderBy(p => p, StringComparer.Ordinal)
                .Select(p => JsonUtility.FromJson<Record>(File.ReadAllText(p)))
                .Where(r => r.kind == TillerCardKind && r.hulls != null).ToArray();
            var wears = new SortedDictionary<string, Record>(StringComparer.Ordinal);
            foreach (Record r in records)
                foreach (string hull in r.hulls)
                    if (inGame.Contains(hull) && (!wears.TryGetValue(hull, out Record other) || r.hulls.Length < other.hulls.Length))
                        wears[hull] = r;

            var index = new List<string>();
            foreach (var group in wears.GroupBy(w => w.Value))
            {
                string name = AssetName(group.Key.id);
                string path = DashFolder + "/" + name + ".asset";
                var dash = AssetDatabase.LoadAssetAtPath<HelmDashDef>(path);
                bool made = dash == null;
                if (made) dash = ScriptableObject.CreateInstance<HelmDashDef>();
                Fill(dash, group.Key, group.Select(w => w.Key).ToArray(), pieces);
                if (!dash.HasTillerCard) throw new InvalidDataException(group.Key.id + ": her record makes no tiller card");
                if (made) AssetDatabase.CreateAsset(dash, path);
                EditorUtility.SetDirty(dash);
                index.AddRange(group.Select(w => w.Key + " " + name));
            }
            index.Sort(StringComparer.Ordinal);
            File.WriteAllText(DashFolder + "/index.txt", string.Join("\n", index) + "\n");
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(DashFolder + "/index.txt");
            HelmDashLibrary.ResetIndex();
            Debug.Log("[helm dashes] " + index.Count + " hulls, " + wears.Values.Distinct().Count() + " dashes");
        }

        static void Fill(HelmDashDef dash, Record r, string[] hulls, IReadOnlyDictionary<string, HelmPieceDef> pieces)
        {
            dash.Id = r.id;
            dash.HullIds = hulls;
            dash.CardSize = At(r.stern.canvas);
            dash.Clamp = At(r.stern.pivot);
            dash.Tiller = CardPiece(pieces["helm_piece." + r.tiller]);
            dash.Gear = pieces[GearPiece];
            // The gear lamps stand in the corner across from the fuel tank, as far in from the edge as it is.
            Slot tank = r.lists.full.pieces.First(p => p.kind == TankKind);
            Vector2Int tankAt = At(tank.at), tankSize = pieces[TankPiece].Size;
            int left = tankAt.x, right = dash.CardSize.x - tankAt.x - tankSize.x;
            dash.FuelTank = pieces[TankPiece];
            dash.FuelTankAt = tankAt;
            dash.GearAt = new Vector2Int(left < right ? dash.CardSize.x - left - dash.Gear.Size.x : right,
                                         dash.CardSize.y - dash.Gear.Size.y);
        }

        const string TankPiece = "helm_piece.portable_tank";

        // The tiller without what the card never draws (its body, its overlay, the broken arm), so none of
        // them is loaded with it. It carries the art's own sheets and frame tables.
        static HelmPieceDef CardPiece(HelmPieceDef art)
        {
            string path = CardPieceFolder + "/" + art.name + "Card.asset";
            var piece = AssetDatabase.LoadAssetAtPath<HelmPieceDef>(path);
            bool made = piece == null;
            if (made) piece = ScriptableObject.CreateInstance<HelmPieceDef>();
            piece.Id = art.Id + "_card";
            piece.Size = art.Size;
            piece.Body = piece.Overlay = null;
            piece.Parts = art.Parts.Where(p => CardParts.Contains(p.Name)).ToArray();
            if (made) AssetDatabase.CreateAsset(piece, path);
            EditorUtility.SetDirty(piece);
            string guid = AssetDatabase.AssetPathToGUID(path);
            File.WriteAllText(Ledger + guid + ".json",
                "{\n  \"Type\": \"" + typeof(HelmPieceDef).FullName + "\",\n  \"Guid\": \"" + guid + "\",\n  \"Id\": \"" + piece.Id + "\"\n}\n");
            return piece;
        }

        static Vector2Int At(int[] xy) => new Vector2Int(xy[0], xy[1]);

        static string AssetName(string id)
            => "HelmDash" + string.Concat(id.Substring(id.IndexOf('.') + 1).Split('_')
                .Select(w => char.ToUpperInvariant(w[0]) + w.Substring(1)));

        static T[] Load<T>(string folder) where T : UnityEngine.Object
            => AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { folder })
                .Select(g => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(a => a != null).ToArray();
    }
}