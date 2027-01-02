using System.Collections.Generic;
using HiddenHarbours.Core.Placing;
using HiddenHarbours.Economy.Factory;
using UnityEngine;

namespace HiddenHarbours.Economy.OwnLot
{
    /// <summary>
    /// The player, the neighbours and the hens in the game's own figures. What a hand takes leaves its place in
    /// the frame the hand is on it, and travels to the arms from there; what is put down goes the same way back.
    /// </summary>
    public sealed partial class LotPictures
    {
        private const float InsideSpeed = 1.5f;

        private sealed class Body
        {
            public SpriteRenderer Shade, Shown, Tool, Load;
            public FloorBox Box;
            public float Walked;
            public int Way = 4, Order;
            public bool LoadBehind, ToolBehind;
            /// <summary>A load on its way to or from a thing is drawn over that thing.</summary>
            public int LoadOver;

            public void SetOrder(int order)
            {
                Order = order;
                Set(Shade, order); Set(Shown, order + 3);
                if (Tool != null) Set(Tool, order + (ToolBehind ? 2 : 4));
                if (Load != null) Set(Load, Mathf.Max(LoadOver, order + (LoadBehind ? 1 : 5)));
            }

            private static void Set(SpriteRenderer it, int order) { if (it.sortingOrder != order) it.sortingOrder = order; }
        }

        private readonly List<Body> _bodies = new List<Body>();
        private Body _artMe;
        private Body[] _artNeighbours, _hens;
        private TextMesh[] _says;
        private bool _indoors;
        private float _insideFor;
        private Vector3 _grab;
        private LotAct _wasAct;

        private Body NewBody(bool carries)
        {
            var it = new Body { Shade = Drawn(_root, _shade, 0), Shown = Drawn(_root, null, 0) };
            if (carries) { it.Tool = Drawn(_root, null, 0); it.Load = Drawn(_root, null, 0); }
            _bodies.Add(it);
            return it;
        }

        private void OpenPeople(Lot lot)
        {
            _bodies.Clear();
            _indoors = false; _insideFor = 0f; _wasAct = LotAct.None;
            _artMe = NewBody(true);
            _artNeighbours = new Body[lot.Def.Neighbours.Count];
            _says = new TextMesh[_artNeighbours.Length];
            for (int i = 0; i < _artNeighbours.Length; i++)
            {
                _artNeighbours[i] = NewBody(true);
                _says[i] = Write(_root, "", 0f, 0f, 0.3f, _chalk, TopOrder + 5, TextAnchor.LowerCenter);
            }
            _hens = new Body[_art.Hens.Count];
            for (int i = 0; i < _hens.Length; i++) _hens[i] = NewBody(false);
        }

        /// <summary>Which of eight ways a figure looks: 0 away from the watcher, then clockwise.</summary>
        private int WayOf(float lookAcross, float lookDown)
        {
            float east = _frame.East(lookAcross, lookDown), south = _frame.South(lookAcross, lookDown);
            return (Mathf.RoundToInt(Mathf.Atan2(east, -south) * Mathf.Rad2Deg / 45f) + 8) % 8;
        }

        private static void Put(SpriteRenderer it, Sprite picture, Vector3 at)
        {
            Show(it, picture != null);
            if (picture == null) return;
            if (!ReferenceEquals(it.sprite, picture)) it.sprite = picture;
            it.transform.localPosition = at;
        }

        private static string ClipFor(LotAct act, LotThing thing, LotHands hands)
        {
            switch (act)
            {
                case LotAct.Clear:
                    if (hands.Bars) return hands.Loosens ? "bar_loose" : "bar";
                    LotGoods is_ = thing == null ? LotGoods.None : thing.Def.CarriedAs;
                    return is_ == LotGoods.Stump || is_ == LotGoods.Stone || is_ == LotGoods.Barrel || is_ == LotGoods.Net ? "dig" : "chop";
                case LotAct.Mow: return "mow";
                case LotAct.Chop: return "split";
                case LotAct.Wash: case LotAct.Paint: return "scrub";
                case LotAct.Take: return "lift";
                case LotAct.PutIn: return "place";
                case LotAct.Salt: case LotAct.Mend: return "bench";
                case LotAct.Sow: case LotAct.Water: case LotAct.Pull: case LotAct.Gather: return "reach_ground";
                default: return "reach_side";
            }
        }

        private Vector3 HandsAt(Vector2 feet, int way, OwnLotArtDef.Load load = null)
        {
            float outward = load != null && load.Out > 0f ? load.Out : _art.HandsOut;
            Vector3 at = Place(feet.x, feet.y, load != null && load.High > 0f ? load.High : _art.HandsHigh);
            float turn = way * 45f * Mathf.Deg2Rad;
            at.x += Mathf.Sin(turn) * outward;
            at.y += Mathf.Cos(turn) * outward * _frame.Depth;
            return Snap(at);
        }

        /// <summary>The spot of a thing nearest to the feet, where the hand meets it.</summary>
        private Vector3 WhereItIsTouched(Look look, Vector2 feet, bool loose)
        {
            if (loose) return look.Root.localPosition;
            const float In = 0.4f;
            FloorBox box = look.Box;
            return Place(Mathf.Clamp(feet.x, box.Left + In, box.Right - In), Mathf.Clamp(feet.y, box.Top + In, box.Bottom - In), 0.45f);
        }

        private void DrawMeInArt(Lot lot, FactoryWalker walker, LotHands hands, float dark, float seconds)
        {
            Body me = _artMe;
            me.LoadOver = 0; me.LoadBehind = false; me.ToolBehind = false;
            if (hands.Asleep) { DrawInside(lot, me, dark, seconds); return; }
            _indoors = false; _insideFor = 0f;
            var feet = new Vector2(walker.Across, walker.Down);
            me.Box = new FloorBox(feet.x - BodyHalf, feet.y - BodyHalf, feet.x + BodyHalf, feet.y + BodyHalf);
            me.Way = WayOf(walker.LookAcross, walker.LookDown);
            Vector3 stands = Place(feet.x, feet.y);
            Put(me.Shade, _shade, stands);

            OwnLotArtDef.Load load = lot.Carrying == LotGoods.None ? null : _art.LoadOf(lot.Carrying);
            LotPicture carried = lot.CarriedDef != null && lot.CarriedDef.Picture.Has("carried") ? lot.CarriedDef.Picture : null;
            bool dragged = load != null && load.Dragged, full = load != null && !dragged, rolls = load != null && lot.CarriedDef != null && lot.CarriedDef.Rolls && load.Rolled.Length > 0;
            float went = Vector2.Distance(feet, _feetWere);
            _feetWere = feet;
            if (!rolls) _rolled = 0f; else if (walker.Walks && went < 1f) _rolled += went;
            LotAct act = hands.Sets != null ? LotAct.PutIn : hands.Act;
            LotThing thing = hands.Sets != null ? null : lot.Find(hands.ActsOn);
            OwnLotArtDef.Clip clip;
            int frame;
            if (walker.Holding != null && act == LotAct.None)
            {
                // Hands on it while it stands; one square of the clip for one square of the floor.
                clip = _art.Me.Find("push");
                frame = walker.SlideLeft > 0f ? (int)((1f - walker.SlideLeft) * (clip.Frames - 0.001f)) : 0;
            }
            else if (rolls && (act == LotAct.None || act == LotAct.PutIn))
            {
                clip = _art.Me.Find("roll");
                frame = (int)(_rolled / RollLoop * clip.Frames) % clip.Frames;
            }
            else if (act != LotAct.None)
            {
                clip = _art.Me.Find(act == LotAct.Take && (rolls || thing != null && thing.IsLoose && thing.Def.Rolls) ? "roll_start" : ClipFor(act, thing, hands));
                bool runs = act == LotAct.Salt || act == LotAct.Mend;
                // One swing for one piece: it begins where the last left off, and the edge is in the wood as the wood is split.
                if (act == LotAct.Chop) frame = (clip.Touch + 1 + (int)(Mathf.Min(1f, hands.Gone / Mathf.Max(0.01f, hands.TouchAt)) * (clip.Frames - 0.001f))) % clip.Frames;
                else if (runs) frame = (int)(_clock / clip.FrameSeconds) % clip.Frames;
                else if (hands.Gone < hands.TouchAt) frame = Mathf.Min(clip.Touch, (int)(hands.Gone / Mathf.Max(0.01f, hands.TouchAt) * (clip.Touch + 0.999f)));
                else frame = clip.Touch + (int)((hands.Gone - hands.TouchAt) / Mathf.Max(0.01f, 1f - hands.TouchAt) * (clip.Frames - clip.Touch - 0.001f));
                me.Walked = 0f;
            }
            else
            {
                clip = _art.Me.Find(walker.Walks ? full ? "walk_tray" : "walk" : full ? "idle_tray" : "idle");
                me.Walked = walker.Walks ? me.Walked + seconds : 0f;
                frame = (int)((walker.Walks ? me.Walked : _clock) / clip.FrameSeconds) % clip.Frames;
            }
            frame = Mathf.Clamp(frame, 0, clip.Frames - 1);
            Put(me.Shown, clip.Cell(me.Way, frame), stands);
            me.ToolBehind = me.Way == 0 || me.Way == 1 || me.Way == 7;

            Vector3 palm = HandsAt(feet, me.Way);
            Put(me.Tool, act != LotAct.None && clip.Tool.Length > 0 ? clip.Tool[me.Way * clip.Frames + frame] : null, stands);

            // What the hands hold, and where it is on its way.
            if (act != _wasAct && act == LotAct.Take && thing != null)
            {
                Look from = Find(thing.Id);
                if (from != null) _grab = WhereItIsTouched(from, feet, thing.IsLoose);
            }
            _wasAct = act;
            float before = Mathf.Clamp01(hands.Gone / Mathf.Max(0.01f, hands.TouchAt)), after = Mathf.Clamp01((hands.Gone - hands.TouchAt) / Mathf.Max(0.01f, 1f - hands.TouchAt));
            Sprite shows = null;
            Vector3 lies = palm;
            if (hands.Sets != null)
            {
                if (!hands.Touched)
                {
                    LotPieceDef sets = hands.Sets;
                    Vector2 middle = MiddleOf(sets, hands.ChosenAt, hands.ChosenFacing);
                    shows = sets.Picture.Find(sets.Kind == LotKind.Gate ? "white_shut" : sets.Kind == LotKind.StoreBox ? "shut" : "").Cell(CellFor(hands.ChosenFacing));
                    lies = Vector3.Lerp(palm + new Vector3(0f, 0.1f, 0f), Place(middle.x, middle.y), Mathf.SmoothStep(0f, 1f, before));
                    me.LoadOver = GhostOrder;
                }
            }
            else if (load != null)
            {
                shows = carried != null ? carried.Find("carried").Cell(me.Way) : load.Cell(me.Way);
                if (carried == null) lies = HandsAt(feet, me.Way, load);
                if (rolls)
                {
                    float turn = me.Way * 45f * Mathf.Deg2Rad;
                    lies = stands + new Vector3(Mathf.Sin(turn) * RollAhead, Mathf.Cos(turn) * RollAhead * _frame.Depth, 0f);
                    int turns = load.Rolled.Length / 8;
                    shows = load.Rolled[me.Way * turns + (int)(_rolled / RollLoop * RollTurn / 360f * turns) % turns];
                    me.LoadBehind = me.ToolBehind;
                }
                else if (dragged)
                {
                    float turn = me.Way * 45f * Mathf.Deg2Rad;
                    lies = stands - new Vector3(Mathf.Sin(turn) * 0.75f, Mathf.Cos(turn) * 0.75f * _frame.Depth, 0f);
                    me.LoadBehind = me.Way >= 3 && me.Way <= 5;
                }
                else me.LoadBehind = me.ToolBehind;
                if (act == LotAct.Take && hands.Touched) { lies = Vector3.Lerp(_grab, lies, Mathf.SmoothStep(0f, 1f, after)); if (after < 0.7f) me.LoadOver = OrderOver(thing, me); }
                else if (act == LotAct.PutIn && !hands.Touched && thing != null)
                {
                    Look to = Find(thing.Id);
                    if (to != null) { lies = Vector3.Lerp(lies, WhereItIsTouched(to, feet, false), Mathf.SmoothStep(0f, 1f, before)); me.LoadOver = OrderOver(thing, me); }
                }
                else if (act == LotAct.Gather) lies = Vector3.Lerp(Place(hands.Ground.Col + 0.5f, hands.Ground.Row + 0.5f), lies, Mathf.SmoothStep(0f, 1f, after));
            }
            Put(me.Load, shows, Snap(lies));

            bool mine = lot.Floor.ClipboardHolder == walker.Who;
            if (_board == null || _board.transform.parent != _root) { _board = Drawn(_root, _boardPicture, 0); _boardInHand = Drawn(_root, _boardPicture, 0); }
            Show(_board, !mine); Show(_boardInHand, mine && hands.Sets == null);
            _board.transform.localPosition = Snap(Place(lot.Def.Nail.x + 0.5f, lot.Def.Nail.y + 1f, 1.1f));
            LotThing camper = lot.First(LotKind.Camper);
            Look side = camper == null ? null : Find(camper.Id);
            if (side != null) _board.sortingOrder = side.Picture.sortingOrder + (_frame.South(0f, 1f) > -0.1f ? 1 : -1);   // behind it, seen from its other side
            _boardInHand.transform.localPosition = Snap(palm + new Vector3(0f, 0.12f, 0f));
            _boardInHand.sortingOrder = me.Order + (me.ToolBehind ? 2 : 5);
        }


        // The rolling clip's own numbers: metres and degrees in one round of it, and how far ahead the stone goes.
        private const float RollLoop = 0.549f, RollTurn = 125.8f, RollAhead = 0.62f;
        private Vector2 _feetWere;
        private float _rolled;

        private int OrderOver(LotThing thing, Body me)
        {
            Look look = thing == null ? null : Find(thing.Id);
            return look == null ? 0 : Mathf.Max(look.Picture.sortingOrder + 6, me.Order + 5);
        }

        // ---- to bed ----

        private LotPicture.State RoomState(LotThing camper)
            => _art.Room.Find(camper.Tended == 0 ? "musty" : camper.Tended == 1 ? "swept" : _lamps > 0.05f ? "warm_lit" : "warm");

        /// <summary>A thin strip along the side of these squares that is nearest the watcher.</summary>
        private FloorBox NearEdge(int left, int top, int wide, int deep)
        {
            const float Thin = 0.01f;
            float down = _frame.South(0f, 1f), across = _frame.South(1f, 0f);
            if (Mathf.Abs(down) > 0.1f)
                return down > 0f ? new FloorBox(left, top + deep, left + wide, top + deep + Thin) : new FloorBox(left, top - Thin, left + wide, top);
            return across > 0f ? new FloorBox(left + wide, top, left + wide + Thin, top + deep) : new FloorBox(left - Thin, top, left, top + deep);
        }

        /// <summary>In at the door, over to the bed and down; in the morning the same way back.</summary>
        private void DrawInside(Lot lot, Body me, float dark, float seconds)
        {
            LotThing camper = lot.First(LotKind.Camper);
            if (camper == null) return;
            _indoors = true;
            _insideFor += seconds;
            Show(me.Tool, false); Show(me.Load, false); Show(me.Shade, false);
            Extent(camper.Piece, out int left, out int top, out int wide, out int deep);
            var middle = new Vector2(left + wide * 0.5f, top + deep * 0.5f);
            me.Box = NearEdge(left, top, wide, deep);   // over the room it is in
            Vector2 door = _art.InsideDoor, bed = _art.BesideBed;
            float far = Vector2.Distance(door, bed), gone;
            bool morning = _wakes <= 0.05f && dark < 1f;
            gone = morning ? far - Mathf.Clamp01((1f - dark - 0.35f) / 0.6f) * far : _wakes <= 0.05f ? far : _insideFor * InsideSpeed;
            int cell = CellFor(camper.Piece.Facing);
            if (gone >= far)
            {
                OwnLotArtDef.Clip sleep = _art.Me.Find("sleep");
                Vector2 at = middle + Turned(camper.Piece.Facing, _art.InBed.x, _art.InBed.y);
                Put(me.Shown, sleep.Cell((_art.SleepsWay + cell + 4) % 8, (int)(_clock / sleep.FrameSeconds) % sleep.Frames), Place(at.x, at.y, _art.BedHigh));
                return;
            }
            Vector2 on = Vector2.Lerp(door, bed, gone / far), way = morning ? door - bed : bed - door;
            Vector2 look = Turned(Facing.Right, way.x, way.y), spot = middle + Turned(camper.Piece.Facing, on.x, on.y);
            int faces = (Mathf.RoundToInt(Mathf.Atan2(look.x, -look.y) * Mathf.Rad2Deg / 45f) + 8 + cell + 4) % 8;
            OwnLotArtDef.Clip walk = _art.Me.Find("walk");
            Put(me.Shown, walk.Cell(faces, (int)(_clock / walk.FrameSeconds) % walk.Frames), Place(spot.x, spot.y, _art.RoomFloorHigh));
        }

        // ---- neighbours and hens ----

        private void DrawArtNeighbour(Lot lot, int who, float hour, float seconds)
        {
            Body it = _artNeighbours[who];
            OwnLotDef.Neighbour def = lot.Def.Neighbours[who];
            LotThing table = lot.First(LotKind.SellTable);
            float since = hour - def.Hour, stop = lot.Def.StopHours;
            bool here = table != null && since > -_walkHours && since < stop + _walkHours;
            if (!here)
            {
                Show(it.Shown, false); Show(it.Shade, false); Show(it.Load, false); Show(it.Tool, false);
                it.Box = new FloorBox(-90f - who, 90f, -89.9f - who, 90.1f);
                if (_says[who].text.Length > 0) _says[who].text = "";
                return;
            }
            float away = since < 0f ? -since / _walkHours : since > stop ? (since - stop) / _walkHours : 0f;
            // Along the lane, and the last steps up to the table.
            float across = table.Piece.At.Col + 1f + away * (lot.Def.Cols - table.Piece.At.Col + 6f), down = lot.Def.Rows + 0.45f + Mathf.Min(1f, away * 6f) * (_art.LaneBelow - 0.45f);
            bool walks = away > 0f;
            it.Way = !walks ? WayOf(0f, -1f) : WayOf(since < 0f ? -1f : 1f, 0f);
            OwnLotArtDef.Person person = _art.Neighbours[who % _art.Neighbours.Count];
            OwnLotArtDef.Clip clip = person.Find(walks ? "walk" : "idle");
            it.Walked += seconds;
            Vector3 stands = Place(across, down);
            it.Box = new FloorBox(across - BodyHalf, down - BodyHalf, across + BodyHalf, down + BodyHalf);
            Put(it.Shade, _shade, stands);
            Put(it.Shown, clip.Cell(it.Way, (int)(it.Walked / clip.FrameSeconds) % clip.Frames), stands);
            Show(it.Tool, false);

            VisitAnswer answer = VisitAnswer.NotYet;
            LotGoods goods = LotGoods.None;
            for (int i = lot.Visits.Count - 1; i >= 0 && lot.Visits[i].Day == lot.Day; i--)
                if (lot.Visits[i].Neighbour == who) { answer = lot.Visits[i].Answer; goods = lot.Visits[i].Goods; break; }
            bool bought = answer == VisitAnswer.Bought && goods != LotGoods.None;
            it.LoadBehind = it.Way == 0 || it.Way == 1 || it.Way == 7;
            Put(it.Load, bought ? _art.LoadOf(goods).Cell(it.Way) : null, HandsAt(new Vector2(across, down), it.Way));
            string says = walks ? "" : answer == VisitAnswer.TooDear ? "Too dear." : answer == VisitAnswer.NothingForMe ? "Nothing for me." : bought ? "I'll have that." : "";
            if (_says[who].text != says) _says[who].text = says;
            _says[who].transform.localPosition = stands + new Vector3(0f, 1.5f, 0f);
        }

        /// <summary>A few hens about their house: they walk to a free square, peck there, and walk on.</summary>
        private void DrawHens(Lot lot)
        {
            const float Round = 5f, Walks = 1.4f;
            LotThing house = lot.First(LotKind.HenPen);
            for (int i = 0; i < _hens.Length; i++)
            {
                Body hen = _hens[i];
                if (house == null || house.Def.Picture.IsDrawn == false || _lamps > 0.5f)
                {
                    Show(hen.Shown, false); Show(hen.Shade, false);
                    hen.Box = new FloorBox(-80f - i, 90f, -79.9f - i, 90.1f);
                    continue;
                }
                float time = _clock + i * 1.7f;
                int round = (int)(time / Round);
                Vector2 from = HenSpot(lot, house, i, round), to = HenSpot(lot, house, i, round + 1);
                float into = time - round * Round;
                bool walks = into > Round - Walks && (to - from).sqrMagnitude > 0.01f;
                Vector2 at = walks ? Vector2.Lerp(from, to, (into - Round + Walks) / Walks) : from, look = to - from;
                if (look.sqrMagnitude > 0.001f && walks) hen.Way = WayOf(look.x, look.y);
                OwnLotArtDef.Clip clip = _art.Hens[i].Find(walks ? "walk" : (int)(into * 0.8f) % 3 == 1 ? "stand" : "peck");
                hen.Box = new FloorBox(at.x - 0.1f, at.y - 0.1f, at.x + 0.1f, at.y + 0.1f);
                Show(hen.Shade, false);
                Put(hen.Shown, clip.Cell(hen.Way, (int)(_clock / clip.FrameSeconds) % clip.Frames), Place(at.x, at.y));
            }
        }

        private static Vector2 HenSpot(Lot lot, LotThing house, int hen, int round)
        {
            int mixed = LotGrass.Mixed(hen * 7 + 3, round);
            for (int go = 0; go < 8; go++)
            {
                FloorCell at = house.Piece.Square((mixed + go) % (house.Def.Length + 2) - 1, house.Def.Depth + (mixed / 16 + go / 4) % 2);
                if (lot.Floor.OnFloor(at) && lot.Floor.On(at) == null)
                    return new Vector2(at.Col + 0.25f + mixed % 7 * 0.08f, at.Row + 0.25f + mixed / 7 % 7 * 0.08f);
            }
            FloorCell last = house.Piece.Square(0, house.Def.Depth);
            return new Vector2(last.Col + 0.5f, last.Row + 0.5f);
        }
    }
}
