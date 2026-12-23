using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using UnityEngine;
using Json = HiddenHarbours.App.Editor.KeySceneImport.Json;

namespace HiddenHarbours.App.Editor
{
    public sealed partial class CumberlandExteriors
    {
        readonly List<GameObject> _riders = new();
        readonly List<FloatingPlatform> _floats = new();
        readonly List<(GameObject go, KeyScenePiece row)> _gangways = new();
        readonly Dictionary<string, KeySceneLight> _lights = new();
        readonly Json _water = Read(Kit + "MarinaWater/cmbMarinaWater.today.json").Get("world");
        readonly Json _bar = Read(Kit + "BarFloat/cmbBarFloat.today.json");

        Sprite Frame(string key, int frame)
        {
            var f = _parts[key].Get("frames").Items[frame];
            return Load(Kit + _folders[key] + "/" + Text(f, "file"), Text(f, "sprite"));
        }

        static Rect Foot(Vector2 centre, float width, float depth)
        {
            var size = new Vector2(width, depth);
            return new Rect(centre - size / 2, size);
        }

        void Float(GameObject go, Rect rect, float freeboard, float draught)
        {
            var deck = go.AddComponent<FloatingPlatform>();
            deck.Configure(go.name, rect, Number(_water.Get("bedZ")), draught, freeboard);
            _floats.Add(deck);
        }

        void Water(GameObject go, KeyScenePiece row, Json bake)
        {
            string key = Text(bake, "part") ?? bake.Get("parts").Items[0].Text;
            string piece = Text(bake, "piece");
            Vector2 at = row.At;
            float draught = Number(_settings.Get("floatDraught"));
            if (bake.Has("part"))
            {
                // All three pictures share the same origin, including the reversed stage.
                Vector2 centre = Point(bake.Get("drawnAt"));
                go.transform.position = centre;
                var bar = _plan.Get("marina").Get("docks").Items.Single(d => d.Has("outline"));
                if (piece == "barFloat")
                {
                    var outline = bar.Get("outline").Items.Select(Point).ToArray();
                    Float(go, new Rect(outline[0], outline[2] - outline[0]), row.Z, Number(bar.Get("draught")));
                }
                else
                {
                    var footprint = bar.Get("parts").Items.Single(p => Text(p, "id") == row.Id).Get("footprint");
                    go.AddComponent<PolygonCollider2D>().points = footprint.Items.Select(p => Point(p) - centre).ToArray();
                }
                var carrier = Child(go.transform, key, centre);
                Draw(carrier, Frame(key, 4), SortingBands.WharfDeckMax);
                if (piece != "barFloat") carrier.AddComponent<YSortSprite>().SortPivotYOffset = row.At.y - centre.y;
                foreach (var lamp in _bar.Get("lamps").Items.Where(l => Text(l, "part") == key))
                {
                    var xy = lamp.Get("at");
                    Lamp(carrier.transform, Offset(xy, 0), Number(xy.Items[2]), Text(lamp, "lampKind"),
                        Number(lamp.Get("reachM")), Number(lamp.Get("intensity")));
                }
                _riders.Add(carrier);
                return;
            }
            if (piece == "gangway") { _gangways.Add((go, row)); return; }
            if (piece == "walkwayFloat")
            {
                var run = _plan.Get("marina").Get("docks").Items.Single(d => Text(d, "id") == row.Id);
                var pts = run.Get("pts").Items;
                Vector2 a = Point(pts[0]), b = Point(pts[1]);
                bool across = a.y == b.y;
                float length = Vector2.Distance(a, b);
                float width = Number(run.Get("width"));
                Float(go, Foot(at, across ? length : width, across ? width : length), row.Z, draught);
                float step = Number(_parts[key].Get("lengthM"));
                int count = Mathf.RoundToInt(length / step);
                for (int i = 0; i < count; ++i)
                {
                    var cell = Child(go.transform, key + i, Vector2.Lerp(a, b, (i + .5f) / count));
                    Draw(cell, Frame(bake.Get("parts").Items[i == count - 1 ? 1 : 0].Text, across ? 4 : 2),
                        SortingBands.WharfDeckMin + 1);
                    if (!across) cell.transform.localScale = new Vector3(width / Number(_parts[key].Get("widthM")),
                        length / (count * step * IsoGround.GroundDepthScale), 1);
                    _riders.Add(cell);
                }
                return;
            }

            Json part = _parts[key];
            if (part.Has("fixture"))
            {
                var fixture = Child(go.transform, key, at);
                var f = part.Get("frames").Items[row.Dir];
                Draw(fixture, Frame(key, row.Dir), 0);
                fixture.AddComponent<YSortSprite>();
                if (f.Get("glow").IsTrue)
                    Glass(fixture.transform, Load(Kit + "MarinaWater/" + Text(f, "file").Replace(".png", "_glow.png"),
                        Text(f, "sprite") + "_glow"));
                if (_lights.TryGetValue(row.Id, out var light))
                    Lamp(fixture.transform, light.At, light.At.z, Text(part.Get("lamp"), "lampKind"), light.ReachMetres, light.Intensity);
                if (row.Z == Number(_water.Get("freeboard"))) _riders.Add(fixture);
                return;
            }

            float span = Number(part.Get("lengthM")), beam = Number(part.Get("widthM"));
            int frame = row.Dir;
            bool alongY = piece == "fixedPier" || piece == "jettyDeck" || piece == "launchRamp";
            if (alongY) frame = 2;
            if (piece == "fingerFloat") frame = 4;
            if (piece == "bulkheadFace") at.y += beam / 2;
            var picture = Child(go.transform, key, at);
            Draw(picture, Frame(key, frame), SortingBands.WharfDeckMin + (alongY ? 1 : 0));
            if (piece == "bulkheadFace")
            {
                float lip = at.y - beam * .5f * IsoGround.GroundDepthScale + row.Z * IsoGround.HeightScale;
                picture.AddComponent<TidalFaceWaterline>().Configure(lip, row.Z);
            }
            if (piece == "fingerFloat")
            {
                Float(go, Foot(at, span, beam), row.Z, draught);
                _riders.Add(picture);
            }
            if (piece == "fixedPier" || piece == "jettyDeck")
            {
                go.AddComponent<StandablePlatform>().Configure(row.Id, Foot(at, beam, span), row.Z);
                // Fit the foreshortened plan run to the actual abutments without raising the deck again.
                picture.transform.localScale = new Vector3(1, 1 / IsoGround.GroundDepthScale, 1);
                picture.transform.position = at - Vector2.up * row.Z * IsoGround.HeightScale * (1 / IsoGround.GroundDepthScale - 1);
            }
        }

        static float Distance(Rect r, Vector2 v) => (v - new Vector2(Mathf.Clamp(v.x, r.xMin, r.xMax), Mathf.Clamp(v.y, r.yMin, r.yMax))).sqrMagnitude;

        void ConnectDocks()
        {
            foreach (var (go, row) in _gangways)
            {
                var spec = _water.Get("gangway");
                float half = Number(spec.Get("length")) / 2;
                Vector2 hinge = row.At + Vector2.up * half, toe = row.At - Vector2.up * half;
                var landing = _floats.OrderBy(f => Distance(f.Footprint, toe)).First();
                var ramp = go.AddComponent<GangwayPlatform>();
                float apron = Number(_water.Get("apronZ"));
                ramp.Configure(row.Id, hinge, toe, Number(spec.Get("width")) / 2, apron, landing);
                var rungs = _parts.Values.Where(p => p.Has("gangway")).OrderBy(p => Number(p.Get("gangway").Get("step"))).ToArray();
                var picture = Child(go.transform, "Brow", hinge + Vector2.up * apron * IsoGround.HeightScale);
                var frames = rungs.Select(p => Frame(Text(p, "key"), 2)).ToArray();
                Draw(picture, frames[0], SortingBands.WharfDeckMax);
                picture.transform.localScale = new Vector3(1, 1 / IsoGround.GroundDepthScale, 1);
                picture.AddComponent<GangwayVisual>().Configure(ramp, frames,
                    rungs.Select(p => Number(p.Get("gangway").Get("drop"))).ToArray());
            }
            foreach (var picture in _riders)
            {
                Vector2 at = picture.transform.position;
                var deck = _floats.OrderBy(f => Distance(f.Footprint, at)).First();
                float baked = deck.FreeboardMetres;
                picture.AddComponent<FloatingPlatformVisual>().Configure(deck, baked, at.y);
            }
        }
    }
}
