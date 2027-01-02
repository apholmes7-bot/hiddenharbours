#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.Art;
using HiddenHarbours.Art.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Json = HiddenHarbours.App.Editor.KeySceneImport.Json;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// The Big Pot's room: every piece of furniture where the manifest stands it, solid by its own footprint, and the
    /// three hanging lamps. Sorting: a chair is ranked behind its sitter and a table at its front edge
    /// (<see cref="SeatSorting"/>); a counter and what stands on it are one <see cref="CafeFurnitureSet"/>.
    /// </summary>
    public static partial class StPetersBigPot
    {
        /// <summary>The manifest's names for what it stands, where the picture is called something else.</summary>
        static string ThingKey(string stands, Json options)
        {
            if (stands == "bpPriceCard") return "bigPot_PriceCard_" + options.Get("edge").Text;
            return "bigPot_" + (stands.StartsWith("bp", StringComparison.Ordinal) ? stands.Substring(2) : stands);
        }

        const string LampStem = "bigPot_Lamp", LampLitStem = "bigPot_Lamp_lit", LampNightStem = "bigPot_Lamp_lit_night";

        /// <summary>What hangs on or stands against the back wall is ranked this much further back, m: nothing passes behind it.</summary>
        const float WallLeadMetres = 0.6f;

        /// <summary>A hanging lamp is ranked this far in front of its table's middle: past the table's front edge.</summary>
        const float LampLeadMetres = 0.65f;

        /// <summary>Which counter a piece stands on, by its place east: the glass counter's end and the oak one's.</summary>
        const string GlassCounter = "bigPot_glassCounter", Counter = "bigPot_counter";

        /// <summary>The big pot stands against the west wall, 0.85 m from where the art has it: the square it filled is the
        /// only way round the end of the counter, and whoever keeps the shop walks there.</summary>
        static readonly Vector2 PotStands = new Vector2(-2.55f, -0.12f);

        /// <summary>That square, column and row from the street: floor, now the pot is off it.</summary>
        static readonly Vector2Int KeepersWay = new Vector2Int(0, 3);

        struct Stood
        {
            public string Key;
            public float East, North, Up;
            public int Eighth;
            public bool Seat, Table;
        }

        static Stood Read(Json j, Vector2 from, bool atTable)
        {
            string stands = j.Items[0].Text;
            var at = new Vector2(j.Items[1].Float(stands), j.Items[2].Float(stands));
            if (stands == "bpBigPot") at = PotStands;
            return new Stood
            {
                Key = ThingKey(stands, j.Items[4]),
                East = from.x + at.x, North = from.y + at.y,
                Eighth = j.Items[3].Int(stands), Up = j.Items.Count > 5 ? j.Items[5].Float(stands) : 0f,
                Seat = atTable && stands == "chair", Table = atTable && stands != "chair",
            };
        }

        /// <summary>Everything the room stands, in the manifest's order: the fixed pieces, then each table with its chairs.</summary>
        static List<Stood> AllOf(Json room)
        {
            List<Stood> all = room.Get("fixed").Items.Select(j => Read(j, Vector2.zero, false)).ToList();
            foreach (Json t in room.Get("tables").Items)
                all.AddRange(t.Get("stands").Items.Select(j => Read(j, Pair(t.Get("metres"), "a table"), true)));
            return all;
        }

        static Json Thing(Json manifest, string key) =>
            manifest.Get("things").Items.FirstOrDefault(t => t.Get("pictures").Fields.Any(f => f.Key == key + ".png"))
            ?? throw new InvalidOperationException("the manifest has no thing drawn as " + key);

        static IEnumerable<string> RoomStems(Json manifest) =>
            AllOf(manifest.Get("room")).Select(s => s.Key).Concat(new[] { LampStem, LampLitStem, LampNightStem }.Concat(ServingStems)).Distinct();

        static string CellName(string stem, int cell) => stem + "_" + cell;

        static partial void BringRoom(Json manifest)
        {
            BringServing();
            foreach (string stem in RoomStems(manifest))
            {
                Json thing = Thing(manifest, stem);
                Bring(stem);
                int cells = thing.Get("cellOfHeading").Items.Max(c => c.Int(stem)) + 1;
                if (!ApplianceSheetSlicer.Slice(SpritePath(stem), 1, cells, thing.Get("cell").Items[0].Int(stem), thing.Get("cell").Items[1].Int(stem),
                                                Pair(thing.Get("pivot"), stem), StPetersTavern.PixelsPerUnit, (r, c) => CellName(stem, c)))
                    throw new InvalidOperationException("slicing " + stem + " failed; see above.");
            }
        }

        static Sprite Facing(Json manifest, string stem, int eighth) =>
            Load(SpritePath(stem), CellName(stem, Thing(manifest, stem).Get("cellOfHeading").Items[eighth].Int(stem)));

        static partial void Furnish(GameObject building, CafeHouse house, CafeDef def, Json manifest)
        {
            Json room = manifest.Get("room");
            Transform props = building.transform.Find(BuildingInteriorStander.PropsChildName);
            float lift = house.FloorLift;
            Vector2 Place(float e, float n, float up) => At(e, n, up) + new Vector2(0f, lift);
            var sets = new Dictionary<string, Transform>();
            var names = new Dictionary<string, int>();
            float wall = room.Get("fixed").Items.Max(f => f.Items[2].Float("a fixed piece"));

            foreach (Stood s in AllOf(room))
            {
                names.TryGetValue(s.Key, out int nth);
                names[s.Key] = nth + 1;
                string name = s.Key.Substring("bigPot_".Length) + (nth > 0 || s.Seat ? " " + (nth + 1) : "");
                Json thing = Thing(manifest, s.Key);
                Vector2 foot = Pair(thing.Get("footMetres"), s.Key);
                if (s.Eighth % 4 == 2) foot = new Vector2(foot.y, foot.x);
                Sprite sprite = Facing(manifest, s.Key, s.Eighth);

                if (s.Key == "bigPot_BigPot")
                {
                    def.Serving.PotLadleOut = Soup(LadleOut, thing.Get("cellOfHeading").Items[s.Eighth].Int(s.Key));
                    EditorUtility.SetDirty(def);
                    AssetDatabase.SaveAssetIfDirty(def);
                }

                Transform on = s.Up > 0f && s.North < wall - 1f
                    ? sets.Values.OrderBy(t => Mathf.Abs(t.localPosition.x - s.East)).First() : null;
                if (on != null)
                {
                    GameObject small = Child(on, name, Place(s.East, s.North, s.Up) - (Vector2)on.localPosition);
                    Picture(small, sprite).sortingOrder = 1;
                    continue;
                }

                GameObject go = Child(props, name, Place(s.East, s.North, s.Up));
                SpriteRenderer sr = Picture(go, sprite);
                if (s.Key == GlassCounter || s.Key == Counter)
                {
                    go.AddComponent<SortingGroup>();
                    go.AddComponent<CafeFurnitureSet>().RankOffsetY = 0f;
                    sets[s.Key] = go.transform;
                }
                else if (thing.Get("stands").Text == "floor" && !thing.Get("blocks").IsTrue && s.Key.EndsWith("doormat", StringComparison.Ordinal))
                    sr.sortingOrder = SortingBands.DecorFloor;
                else
                {
                    float rank = -s.Up * IsoGround.HeightScale;
                    if (s.Seat)
                        rank += SeatSorting.SeatSortY(Place(s.East, s.North, 0f), Compass(s.Eighth), SeatSorting.SeatBehindFeetMetres) - Place(s.East, s.North, 0f).y;
                    else if (s.Table) rank += SeatSorting.TableSortY(Vector2.zero, -foot.y * 0.5f * North);
                    else if (!thing.Get("blocks").IsTrue && s.North > 0f) rank += WallLeadMetres * North;
                    go.AddComponent<YSortSprite>().SortPivotYOffset = rank;
                }

                if (!thing.Get("blocks").IsTrue) continue;
                // The player's foot circle lies under the feet he is drawn with. Here, where he works close to everything,
                // a thing is solid by that much lower too: he comes up to it, and stops, where the picture says.
                Block(go, new Vector2(foot.x, foot.y * North)).offset = Vector2.down * StPetersTavernKit.WalkerFootBelowPivotMetres;
            }

            var lit = new List<GameObject>();
            int i = 0;
            foreach (Json l in room.Get("lamps").Items)
            {
                float e = l.Items[0].Float("a lamp"), n = l.Items[1].Float("a lamp"), up = l.Items[2].Float("a lamp");
                Vector2 at = Place(e, n, up);
                float rank = -up * IsoGround.HeightScale - LampLeadMetres * North;
                GameObject lamp = Child(props, "Lamp " + ++i, at);
                Picture(lamp, Facing(manifest, LampStem, 0));
                lamp.AddComponent<YSortSprite>().SortPivotYOffset = rank;

                GameObject on = Child(props, "Lamp lit " + i, at);
                Picture(on, Facing(manifest, LampLitStem, 0));
                on.AddComponent<YSortSprite>().SortPivotYOffset = rank - 1f / SortingBands.OrdersPerMetre;
                Glow(on.transform, "Glow", Vector2.zero, Facing(manifest, LampNightStem, 0));
                RoomLamp(on.transform, def, manifest, up);
                lit.Add(on);
            }
            house.ConfigureRoomLamps(lit.ToArray());
        }

        /// <summary>A hanging lamp's light: over its table, its glass where the picture draws it, kept to the room.</summary>
        static void RoomLamp(Transform lamp, CafeDef def, Json manifest, float up)
        {
            Json thing = Thing(manifest, LampStem);
            float glassUp = (Pair(thing.Get("pivot"), "the lamp").y - thing.Get("cell").Items[1].Int("the lamp") * 0.75f) / Px;
            GameObject go = Child(lamp, "Light", new Vector2(0f, -up * IsoGround.HeightScale));
            var light = go.AddComponent<SceneLight>();
            light.BloomLiftMetres = up * IsoGround.HeightScale + glassUp;
            light.LampHeightMeters = up + glassUp / IsoGround.HeightScale;
            light.Indoor = true;
            var preset = go.AddComponent<PreconfiguredLight>();
            preset.Preset = StPetersTavern.LampGlowPreset;
            preset.LampType = StPetersTavern.LampKind;
            preset.FittingWidthMetres = thing.Get("cell").Items[0].Int("the lamp") / Px;
            preset.ReachOverrideMetres = def.RoomLampReachMetres;
            preset.IntensityScale = def.RoomLampIntensityScale;
        }
    }
}
#endif
