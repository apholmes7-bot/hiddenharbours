using System.Collections.Generic;
using System;
using HiddenHarbours.Core;
using HiddenHarbours.Economy.Factory;
using UnityEngine;

namespace HiddenHarbours.Economy.OwnLot
{
    /// <summary>
    /// The words of the test: the day and the purse above, one line below saying what E does now, the card with
    /// the keys, and at the end the place as it was given beside the place as it is. They are placeholders.
    /// </summary>
    public sealed partial class LotPictures
    {
        private const float WideCard = 15.4f, HighCard = 8.6f;
        private const string Start =
            "This camper and the ground in front of it are yours.\n" +
            "Clear it, set it out as you like, and sleep. See what the morning brings.\n\n" +
            "1.  Clear a heap: hold {act} beside it. Some have boards in them.\n" +
            "2.  Take the clipboard off the camper with {act}. Q picks something new, {act} sets it down.\n" +
            "     Hold {act} and walk to push a thing about; tap {act} to turn it. Hang the clipboard up again.\n" +
            "3.  Fish: from the blue tub to the salting table, hold {act} to salt, then to the drying rack.\n" +
            "4.  Sleep: hold {act} at the camper's door. Sell what is ready at the table by the gate.";
        private const string What = "Walk, run\nDo it, take, put down\nSomething new, turn it\nTake a move back\nThis card\nStart again\nClose";
        private const string OnKeys = "W A S D or arrows, Shift\nE\nQ,  R   (clipboard in hand)\nBackspace\nF1\n1 straight,  2 on a slant\nEsc";
        private const string PadOnKeys = "left stick, left trigger\nA\nX,  Y\nB\nMenu\n\n";

        private Transform _words;
        private Vector3 _doorstep;
        private Font _font;
        private TextMesh _day, _purse, _hintLine, _news;
        private GameObject _card, _album;
        private MeshRenderer _thenShown, _nowShown;
        private RenderTexture _then, _now;
        private int _dayShown = -1, _purseShown = -1, _hintShown = -1;

        public bool CardShown => _card != null && _card.activeSelf;
        public bool AlbumShown => _album != null && _album.activeSelf;

        public void ShowCard(bool shown) => _card.SetActive(shown);

        private void LayWords(Lot lot)
        {
            if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _dayShown = _purseShown = _hintShown = -1;
            _doorstep = World(lot.Def.Doorstep.x + 0.1f, lot.Def.Doorstep.y - 0.6f, 0.5f);
            _words = new GameObject("Words").transform;
            _words.SetParent(_root, false);
            float left = -_halfHeight * 16f / 9f + 0.4f, high = _halfHeight - 0.25f;
            Back(_words, 0f, high - 0.2f, -left * 2f + 0.8f, 0.95f, 0.55f);
            Back(_words, 0f, -high + 0.2f, -left * 2f + 0.8f, 0.85f, 0.55f);
            _day = Write(_words, "", left, high, 0.4f, _chalk, WordOrder + 2, TextAnchor.UpperLeft);
            _purse = Write(_words, "", -left, high, 0.4f, _chalk, WordOrder + 2, TextAnchor.UpperRight);
            _hintLine = Write(_words, "", 0f, -high + 0.42f, 0.38f, _chalk, WordOrder + 2, TextAnchor.UpperCenter);
            _news = Write(_words, "", 0f, 0.6f, 0.9f, _chalk, WordOrder + 2, TextAnchor.MiddleCenter);
            LayCard();
            LayAlbum();
        }

        private void LayCard()
        {
            _card = new GameObject("Card");
            _card.transform.SetParent(_words, false);
            Back(_card.transform, 0f, 0f, WideCard, HighCard, 0.94f, WordOrder + 10);
            float left = -WideCard * 0.5f + 0.5f, top = HighCard * 0.5f;
            Write(_card.transform, "A place of your own", left, top - 0.35f, 0.56f, _chalk, WordOrder + 12, TextAnchor.UpperLeft);
            Write(_card.transform, "Press E to start", -left, top - 0.42f, 0.42f, _chalk, WordOrder + 12, TextAnchor.UpperRight);
            Write(_card.transform, KeyNames.Fill(_art != null ? _art.Card : Start), left, top - 1.3f, 0.34f, _chalk, WordOrder + 12, TextAnchor.UpperLeft);
            Write(_card.transform, What, left, -0.75f, 0.32f, new Color(0.75f, 0.76f, 0.74f), WordOrder + 12, TextAnchor.UpperLeft);
            Write(_card.transform, OnKeys, -2.6f, -0.75f, 0.32f, _chalk, WordOrder + 12, TextAnchor.UpperLeft);
            Write(_card.transform, PadOnKeys, 3.6f, -0.75f, 0.32f, _chalk, WordOrder + 12, TextAnchor.UpperLeft);
            _card.SetActive(false);
        }

        private void LayAlbum()
        {
            _album = new GameObject("Album");
            _album.transform.SetParent(_words, false);
            Back(_album.transform, 0f, 0f, WideCard + 1f, HighCard, 0.94f, WordOrder + 10);
            float half = WideCard * 0.25f, top = HighCard * 0.5f;
            Write(_album.transform, "Three days", 0f, top - 0.3f, 0.6f, _chalk, WordOrder + 12, TextAnchor.UpperCenter);
            _thenShown = Page(-half - 0.1f, half * 2f - 0.1f);
            _nowShown = Page(half + 0.1f, half * 2f - 0.1f);
            Write(_album.transform, "The first morning", -half, -2.35f, 0.36f, _chalk, WordOrder + 12, TextAnchor.UpperCenter);
            Write(_album.transform, "This morning", half, -2.35f, 0.36f, _chalk, WordOrder + 12, TextAnchor.UpperCenter);
            Write(_album.transform, "E  go on        1  start again        Esc  close", 0f, -3.3f, 0.36f, _chalk, WordOrder + 12, TextAnchor.UpperCenter);
            _album.SetActive(false);
        }

        private MeshRenderer Page(float x, float wide)
        {
            var page = new GameObject("Picture") { layer = OwnLayer };
            page.transform.SetParent(_album.transform, false);
            page.transform.localPosition = new Vector3(x, 0.3f, 0f);
            float high = wide * 9f / 16f;
            var mesh = new Mesh { hideFlags = HideFlags.DontSave };
            mesh.vertices = new[] { new Vector3(-wide, -high) * 0.5f, new Vector3(-wide, high) * 0.5f, new Vector3(wide, high) * 0.5f, new Vector3(wide, -high) * 0.5f };
            mesh.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
            mesh.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            page.AddComponent<MeshFilter>().sharedMesh = mesh;
            var shown = page.AddComponent<MeshRenderer>();
            shown.sharedMaterial = new Material(_plain) { hideFlags = HideFlags.DontSave };
            shown.sortingOrder = WordOrder + 11;
            return shown;
        }

        /// <summary>Keeps a picture of the whole place without its words: first as it was given, later as it is.</summary>
        internal void Photograph(bool first)
        {
            RenderTexture page = first ? _then : _now;
            if (page == null)
            {
                page = new RenderTexture(_art != null ? 1280 : 960, _art != null ? 720 : 540, 24) { hideFlags = HideFlags.DontSave };
                if (first) _then = page; else _now = page;
            }
            bool words = _words.gameObject.activeSelf;
            RenderTexture before = _camera.targetTexture;
            _words.gameObject.SetActive(false);
            _camera.targetTexture = page;
            FitTheCamera();
            _camera.Render();
            _camera.targetTexture = before;
            FitTheCamera();
            _words.gameObject.SetActive(words);
            (first ? _thenShown : _nowShown).sharedMaterial.mainTexture = page;
        }

        public void ShowAlbum(bool shown)
        {
            if (shown && _then != null) _thenShown.sharedMaterial.mainTexture = _then;
            _album.SetActive(shown);
        }

        private void DrawWords(Lot lot, FactoryWalker walker, LotHands hands, float hour)
        {
            int minutes = (int)(hour * 6f), day = lot.Day * 1000 + minutes;   // the clock moves in tens of minutes
            if (day != _dayShown)
            {
                _dayShown = day;
                _day.text = "Day " + (lot.Day + 1) + "    " + minutes / 6 + ":" + minutes % 6 + "0" + (lot.IsLate ? "    time for bed" : lot.Foggy(lot.Day) ? "    fog tonight" : "");
            }
            int purse = lot.Boards + 100 * (lot.Coins + 1000 * lot.StrokesLeft);
            if (purse != _purseShown)
            {
                _purseShown = purse;
                _purse.text = "arms " + Mathf.CeilToInt(100f * lot.StrokesLeft / lot.Def.StrokesADay) + "%      boards " + lot.Boards + "      coins " + lot.Coins;
            }
            int hint = HintNumber(lot, walker, hands);
            if (hint == _hintShown) return;
            _hintShown = hint;
            _hintLine.text = Hint(lot, walker, hands);
        }

        internal void Say(string words) { if (_news.text != words) _news.text = words; }

        private static int HintNumber(Lot lot, FactoryWalker walker, LotHands hands)
        {
            int number = walker.Target * 40 + (walker.AtNail ? 1 : 0) + (lot.Floor.ClipboardHolder == walker.Who ? 2 : 0) + (walker.Holding != null ? 4 : 0)
                + (!Blocked(walker) ? 0 : walker.ShoveAnswer == FloorAnswer.BlocksTheWay ? 8 : walker.ShoveAnswer == FloorAnswer.ShutsSomeoneIn ? 16 : 24);
            number = number * 40 + (int)Does(hands);
            number = number * 40 + (hands.NoLeft > 0f ? (int)hands.No : 0);
            number = number * 20 + (int)lot.Carrying;
            return number * 500 + (hands.Chosen == null ? 0 : (1 + lot.Def.ToSetDown.IndexOf(hands.Chosen)) * 40 + (int)hands.ChosenAnswer % 40);
        }

        /// <summary>He leans on a thing that does not go that way.</summary>
        private static bool Blocked(FactoryWalker walker)
            => walker.Holding != null && walker.Shoves && walker.SlideLeft <= 0f && walker.ShoveAnswer != FloorAnswer.Done;

        private static LotAct Does(LotHands hands) => hands.Act != LotAct.None ? hands.Act : hands.Offers;

        private static string Hint(Lot lot, FactoryWalker walker, LotHands hands)
        {
            if (hands.NoLeft > 0f) return Why(hands.No);
            LotPieceDef chosen = hands.Chosen;
            if (chosen != null)
                return chosen.Name + ":  " + Cost(chosen) + (hands.ChosenAnswer == LotAct.None ? "      E  set it down" : "      " + Why(hands.ChosenAnswer)) + "      R  turn      Q  next";
            if (lot.Floor.ClipboardHolder == walker.Who)
                return Blocked(walker) ? Why(Lot.WhyNot(walker.ShoveAnswer)) : walker.Holding != null ? "walk to push, let go to leave it" : walker.AtNail ? "E  hang the clipboard up" : "Q  something new      hold E and walk  push      tap E  turn      Backspace  undo";
            if (walker.AtNail) return "E  take the clipboard, to move things and set down new ones";
            LotThing thing = lot.Find(hands.Act != LotAct.None ? hands.ActsOn : walker.Target);
            LotAct act = Does(hands);
            if (act == LotAct.Mow) return "hold E  cut the grass";
            if (act == LotAct.Gather) return "E  gather the hay";
            if (thing == null) return act.IsNo() && act != LotAct.None ? Why(act) : lot.Carrying == LotGoods.None ? "" : Joined("carrying ", NameOf(lot.Carrying));
            switch (act)
            {
                case LotAct.Wash: return "hold E  scrub the camper";
                case LotAct.Paint: return "hold E  paint the camper" + (thing.StrokesDone == 0 ? ":  " + thing.Def.PaintCoins + " coins for the tin" : "");
                case LotAct.Chop: return "hold E  split it for the stove";
                case LotAct.OpenGate: return "E  open the gate";
                case LotAct.ShutGate: return "E  shut the gate";
                case LotAct.Clear: return Joined("hold E  clear the ", thing.Def.Name);
                case LotAct.Take: return Joined("E  take the ", NameOf(lot.NextOut(thing)));
                case LotAct.PutIn: return Joined(thing.Kind == LotKind.DryRack ? "E  hang up the " : "E  put down the ", NameOf(lot.Carrying));
                case LotAct.Salt: return "hold E  salt the fish";
                case LotAct.Mend: return "hold E  mend it with a board";
                case LotAct.Sow: return Joined("E  sow ", NameOf(lot.NextCrop));
                case LotAct.Water: return "E  water the bed";
                case LotAct.Pull: return Joined("E  pull the ", NameOf(thing.Crop));
                case LotAct.TakeCoins: return "E  take the coins out of the tin";
                case LotAct.ChangePrice: return Joined("E  change the price:  now ", lot.PriceStep == 0 ? "cheap" : lot.PriceStep == 1 ? "plain" : "dear");
                case LotAct.Sleep: return "hold E  go to bed";
                default: return Why(act);
            }
        }

        private static readonly Dictionary<(string, string), string> Said = new Dictionary<(string, string), string>();

        /// <summary>The same few hints come and go as the player walks by, so each is put together once.</summary>
        internal static string Joined(string begins, string name)
        {
            if (name.Length == 0) return "";   // the hands are still at it, but it is already lifted or set down
            if (!Said.TryGetValue((begins, name), out string all)) Said[(begins, name)] = all = begins + name.ToLowerInvariant();
            return all;
        }

        internal static string Cost(LotPieceDef def)
            => def.CostBoards + (def.CostBoards == 1 ? " board" : " boards") + (def.CostCoins > 0 ? " and " + def.CostCoins + (def.CostCoins == 1 ? " coin" : " coins") : "");

        internal static string NameOf(LotGoods goods)
        {
            switch (goods)
            {
                case LotGoods.RawFish: return "fresh fish";
                case LotGoods.SaltedFish: return "salted fish";
                case LotGoods.DriedFish: return "dried fish";
                case LotGoods.Egg: return "eggs";
                case LotGoods.Radishes: return "radishes";
                case LotGoods.BrokenPot: return "broken pot";
                case LotGoods.MendedPot: return "mended pot";
                case LotGoods.Brushwood: return "brushwood";
                case LotGoods.Stump: return "stump";
                case LotGoods.Stone: return "stones";
                case LotGoods.Planks: return "old boards";
                case LotGoods.Net: return "old net";
                case LotGoods.Barrel: return "rusted barrel";
                case LotGoods.Hay: return "hay";
                case LotGoods.Potatoes: return "potatoes";
                case LotGoods.Carrots: return "carrots";
                case LotGoods.Cabbage: return "cabbages";
                case LotGoods.Firewood: return "firewood";
                case LotGoods.MendedNet: return "mended net";
                default: return "";
            }
        }

        private const string Tired = "You are tired.";

        // The box beside him holds fewer letters than a line that is said: there it is the first half only.
        internal static string InTheBox(LotAct no) => no == LotAct.ArmsDone ? Tired : Why(no);

        internal static string Why(LotAct no)
        {
            switch (no)
            {
                case LotAct.ArmsDone: return Tired + " Rest till morning.";
                case LotAct.NotDryYet: return "Not dry yet.";
                case LotAct.StillGrowing: return "Watered. Now it grows.";
                case LotAct.NoEggYet: return "No egg yet.";
                case LotAct.NoRoom: return "No room there.";
                case LotAct.NotHere: return "That does not go here.";
                case LotAct.NeedsBoard: return "Not enough boards.";
                case LotAct.NeedsPay: return "Not enough coins.";
                case LotAct.DoesNotFit: return "It does not fit there.";
                case LotAct.Empty: return "Nothing there yet.";
                case LotAct.GrassInTheWay: return "The grass has to go first.";
                case LotAct.BlocksTheWay: return "It would block the way.";
                case LotAct.ShutsYouIn: return "It would shut you in.";
                default: return "";
            }
        }

        private void Back(Transform parent, float x, float y, float wide, float high, float solid, int order = WordOrder)
        {
            Color colour = _ink;
            colour.a = solid;
            SpriteRenderer back = Flat(parent, _box, colour, order);
            back.transform.localPosition = new Vector3(x, y, 0f);
            back.transform.localScale = new Vector3(wide, high, 1f);
        }

        private TextMesh Write(Transform parent, string words, float x, float y, float high, Color colour, int order, TextAnchor anchor)
        {
            const int Sharp = 64;
            var text = new GameObject("Words").AddComponent<TextMesh>();
            text.transform.SetParent(parent, false);
            text.transform.localPosition = new Vector3(x, y, 0f);
            text.gameObject.layer = OwnLayer;
            text.font = _font != null ? _font : _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = Sharp;
            text.characterSize = high * 10f / Sharp;
            text.anchor = anchor;
            text.alignment = anchor == TextAnchor.LowerCenter || anchor == TextAnchor.UpperCenter || anchor == TextAnchor.MiddleCenter ? TextAlignment.Center : TextAlignment.Left;
            text.lineSpacing = 1.05f;
            text.color = colour;
            text.text = words;
            var shown = text.GetComponent<MeshRenderer>();
            shown.sharedMaterial = _font.material;
            shown.sortingOrder = order;
            return text;
        }
    }
}
