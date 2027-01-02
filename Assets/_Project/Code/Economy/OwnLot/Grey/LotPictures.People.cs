using HiddenHarbours.Economy.Factory;
using UnityEngine;

namespace HiddenHarbours.Economy.OwnLot
{
    /// <summary>The player and the neighbours: plain figures whose hands go to the thing before it moves.</summary>
    public sealed partial class LotPictures
    {
        private const float Tall = 1.15f, HandsHigh = 0.46f;
        private SpriteRenderer _board, _boardInHand;

        private Figure BuildFigure(Color coat)
        {
            var it = new Figure { Root = new GameObject("Figure").transform };
            it.Root.SetParent(_root, false);
            it.Root.localScale = new Vector3(Tall, Tall, 1f);
            it.Shade = Flat(it.Root, _disc, new Color(0f, 0f, 0f, 0.28f), 0);
            it.Shade.transform.localScale = new Vector3(0.62f, 0.3f, 1f);
            it.Back = Flat(it.Root, _box, LotLooks.Of(LotGoods.MendedPot), 0);
            it.Coat = Flat(it.Root, _box, coat, 0);
            it.Coat.transform.localScale = new Vector3(0.42f, 0.66f, 1f);
            it.Head = Flat(it.Root, _disc, _skin, 0);
            it.Head.transform.localScale = new Vector3(0.38f, 0.38f, 1f);
            it.Tool = Flat(it.Root, _box, _ink, 0);
            it.Tool.transform.localScale = new Vector3(0.09f, 0.95f, 1f);
            it.Load = Flat(it.Root, _box, _chalk, 0);
            it.LoadTop = Flat(it.Root, _box, _chalk, 0);
            it.Arms = Flat(it.Root, _box, Color.Lerp(coat, _ink, 0.35f), 0);
            it.Says = Write(it.Root, "", 0f, 1.75f, 0.3f, _chalk, TopOrder + 5, TextAnchor.LowerCenter);
            return it;
        }

        private static void SetOrder(Figure it, int order)
        {
            if (it.Coat.sortingOrder == order + 2) return;
            it.Shade.sortingOrder = order; it.Back.sortingOrder = order + 1; it.Coat.sortingOrder = order + 2; it.Head.sortingOrder = order + 3;
            it.Tool.sortingOrder = order + 4; it.Load.sortingOrder = order + 5; it.LoadTop.sortingOrder = order + 6; it.Arms.sortingOrder = order + 7;
        }

        private void DrawMe(Lot lot, FactoryWalker walker, LotHands hands, float seconds)
        {
            Figure me = _me;
            var feet = new Vector2(walker.Across, walker.Down);
            Stand(me, feet, walker.Walks || _inside > 0f && _inside < 1f, seconds);
            bool away = _inside >= 1f;
            if (me.Root.gameObject.activeSelf == away) me.Root.gameObject.SetActive(!away);
            if (_inside > 0f)
            {
                Vector3 sill = World(lot.Def.Doorstep.x + 0.1f, lot.Def.Doorstep.y - 0.3f, 0.45f);
                me.Root.localPosition = Vector3.Lerp(me.Root.localPosition, sill, _inside);
            }
            float bob = me.Pace > 0f ? Mathf.Abs(Mathf.Sin(me.Pace)) * 0.06f : 0f;

            // Which way he looks, on the screen, and how far the hands have gone out: 1 at the touch.
            _frame.ToScreen(walker.LookAcross, walker.LookDown, out float right, out float down);
            bool strikes = hands.Act == LotAct.Clear;
            float touch = Mathf.Max(0.01f, hands.TouchAt), reach = 0f;
            if (hands.Act == LotAct.Salt || hands.Act == LotAct.Mend) reach = 0.7f + 0.3f * Mathf.Sin(_clock * 16f);
            else if (hands.Act != LotAct.None || hands.Sets != null)
                reach = hands.Gone < touch ? Mathf.SmoothStep(0f, 1f, hands.Gone / touch) : Mathf.SmoothStep(1f, 0f, (hands.Gone - touch) / Mathf.Max(0.01f, 1f - touch));
            FactoryPiece held = walker.Holding;
            if (held != null) reach = 0.8f;
            var toward = new Vector2(right, -down);
            float bend = strikes ? reach * 0.5f : reach;
            Vector2 lean = toward * (0.2f * bend) + Vector2.down * (0.12f * bend);
            me.Coat.transform.localPosition = new Vector3(lean.x * 0.5f, 0.38f + bob + lean.y * 0.3f, 0f);
            me.Head.transform.localPosition = new Vector3(lean.x, 0.88f + bob + lean.y, 0f);
            Vector2 palm = new Vector2(0f, HandsHigh + bob) + toward * (0.42f * reach) + Vector2.down * (0.1f * reach);
            me.Arms.transform.localPosition = palm;
            me.Arms.transform.localScale = new Vector3(0.52f, 0.13f, 1f);

            Show(me.Tool, strikes);
            if (strikes)
            {
                // Up over the shoulder and down onto the heap.
                float side = right < -0.2f ? 1f : -1f, raised = hands.Gone < touch ? hands.Gone / touch : 1f - (hands.Gone - touch) / Mathf.Max(0.01f, 1f - touch);
                float swing = side * Mathf.Lerp(-35f, 95f, raised * raised);
                me.Tool.transform.localRotation = Quaternion.Euler(0f, 0f, swing);
                me.Tool.transform.localPosition = palm + (Vector2)(Quaternion.Euler(0f, 0f, swing) * Vector3.up) * 0.42f;
            }

            bool setsDown = hands.Sets != null && !hands.Touched;
            DrawLoad(me, setsDown ? LotGoods.MendedPot : lot.Carrying, setsDown ? 4 : lot.CarryCount, palm);
            // Loose boards ride on his back, so how many he has can be seen.
            Show(me.Back, lot.Boards > 0);
            me.Back.transform.localScale = new Vector3(0.16f + 0.03f * Mathf.Min(12, lot.Boards), 0.95f, 1f);
            me.Back.transform.localPosition = new Vector3(0.1f, 0.66f + bob, 0f);
            me.Back.transform.localRotation = Quaternion.Euler(0f, 0f, -14f);
            float solid = held != null ? 0.4f : 1f;
            Fade(me.Coat, solid); Fade(me.Head, solid); Fade(me.Arms, solid); Fade(me.Back, solid);

            bool mine = lot.Floor.ClipboardHolder == walker.Who;
            if (_board == null || _board.transform.parent != _root) { _board = Flat(_root, _box, _chalk, 0); _boardInHand = Flat(_me.Root, _box, _chalk, TopOrder - 2); }
            Show(_board, !mine); Show(_boardInHand, mine);
            _board.transform.localPosition = World(lot.Def.Nail.x + 0.5f, lot.Def.Nail.y + 0.65f, 1.25f);
            _board.transform.localScale = new Vector3(0.36f, 0.46f, 1f);
            LotThing camper = lot.First(LotKind.Camper);
            Look side0 = camper == null ? null : Find(camper.Id);
            if (side0 != null) _board.sortingOrder = side0.Shown.sortingOrder + 1;
            _boardInHand.transform.localPosition = new Vector3(0.3f, 0.5f + bob, 0f);
            _boardInHand.transform.localScale = new Vector3(0.24f, 0.32f, 1f);
        }

        private void Stand(Figure it, Vector2 at, bool walks, float seconds)
        {
            it.At = at;
            it.Pace = walks ? it.Pace + seconds * 10f : 0f;
            it.Root.localPosition = World(at.x, at.y);
            it.Box = new FloorBox(at.x - BodyHalf, at.y - BodyHalf, at.x + BodyHalf, at.y + BodyHalf);
        }

        private static void DrawLoad(Figure it, LotGoods goods, int count, Vector2 palm)
        {
            bool some = goods != LotGoods.None && count > 0;
            Show(it.Load, some); Show(it.LoadTop, some);
            if (!some) return;
            Color colour = LotLooks.Of(goods);
            bool pot = goods == LotGoods.BrokenPot || goods == LotGoods.MendedPot;
            float wide = pot ? 0.66f : 0.5f, high = pot ? 0.4f : 0.1f + 0.07f * Mathf.Min(6, count);
            it.Load.color = new Color(colour.r * 0.62f, colour.g * 0.62f, colour.b * 0.62f, 1f);
            it.LoadTop.color = colour;
            it.Load.transform.localPosition = palm + new Vector2(0f, 0.06f + high * 0.5f);
            it.Load.transform.localScale = new Vector3(wide, high, 1f);
            it.LoadTop.transform.localPosition = palm + new Vector2(0f, 0.12f + high);
            it.LoadTop.transform.localScale = new Vector3(wide, 0.18f, 1f);
        }

        private static void Fade(SpriteRenderer shape, float solid)
        {
            Color colour = shape.color;
            if (colour.a == solid) return;
            colour.a = solid;
            shape.color = colour;
        }

        // ---- neighbours ----

        private void DrawNeighbour(Lot lot, int who, float hour, float seconds)
        {
            Figure it = _neighbours[who];
            OwnLotDef.Neighbour def = lot.Def.Neighbours[who];
            LotThing table = lot.First(LotKind.SellTable);
            float since = hour - def.Hour, away = 0f, stop = lot.Def.StopHours;
            bool here = table != null && since > -_walkHours && since < stop + _walkHours;
            if (it.Root.gameObject.activeSelf != here) it.Root.gameObject.SetActive(here);
            if (!here)
            {
                it.Box = new FloorBox(-90f - who, 90f, -89.9f - who, 90.1f);
                return;
            }
            if (since < 0f) away = -since / _walkHours;
            else if (since > stop) away = -(since - stop) / _walkHours;
            float across = table.Piece.At.Col + 1f + away * (lot.Def.Cols - table.Piece.At.Col + 6f), down = lot.Def.Rows + 0.55f;
            Stand(it, new Vector2(across, down), away != 0f, seconds);
            float bob = it.Pace > 0f ? Mathf.Abs(Mathf.Sin(it.Pace)) * 0.06f : 0f;

            VisitAnswer answer = VisitAnswer.NotYet;
            LotGoods goods = LotGoods.None;
            int count = 0;
            for (int i = lot.Visits.Count - 1; i >= 0 && lot.Visits[i].Day == lot.Day; i--)
                if (lot.Visits[i].Neighbour == who) { answer = lot.Visits[i].Answer; goods = lot.Visits[i].Goods; count = lot.Visits[i].Count; break; }
            bool atTable = since >= 0f && since <= stop;
            bool no = answer == VisitAnswer.TooDear || answer == VisitAnswer.NothingForMe;
            float shake = no && atTable ? Mathf.Sin(_clock * 18f) * 0.07f : 0f;
            _frame.ToScreen(0f, -1f, out float right, out float downward);
            it.Coat.transform.localPosition = new Vector3(0f, 0.38f + bob, 0f);
            it.Head.transform.localPosition = new Vector3(shake, 0.88f + bob, 0f);
            Vector2 palm = new Vector2(0f, HandsHigh + bob) + new Vector2(right, -downward) * (atTable && !no ? 0.3f : 0f);
            it.Arms.transform.localPosition = palm;
            it.Arms.transform.localScale = new Vector3(0.52f, 0.13f, 1f);
            Show(it.Tool, false); Show(it.Back, false);
            DrawLoad(it, goods, count, palm);
            string says = answer == VisitAnswer.TooDear ? "Too dear." : answer == VisitAnswer.NothingForMe ? "Nothing for me." : answer == VisitAnswer.Bought && atTable ? "I'll have that." : "";
            if (!ReferenceEquals(it.Says.text, says) && it.Says.text != says) it.Says.text = says;
        }
    }
}
