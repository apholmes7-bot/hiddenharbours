using System.Collections.Generic;
using HiddenHarbours.Core.Placing;
using UnityEngine;

namespace HiddenHarbours.Economy.Factory
{
    /// <summary>Who can get where: the walking crew, arrows on the squares people need, crosses where nobody can come, and the ways.</summary>
    public sealed partial class FactoryGreyPictures
    {
        private const int MostMarks = 48, MarkOrder = FirstOrder * 3 - 20;
        private const float DotSize = 0.13f, Patience = 1.5f;

        /// <summary>One set of feet for everybody but the one at the controls.</summary>
        private RoomWalkers _crewFeet;
        private readonly List<string> _crew = new List<string>();
        private readonly SpriteRenderer[] _arrows = new SpriteRenderer[MostMarks], _crossA = new SpriteRenderer[MostMarks],
            _crossB = new SpriteRenderer[MostMarks], _crossRim = new SpriteRenderer[MostMarks];
        private readonly List<SpriteRenderer> _dots = new List<SpriteRenderer>();
        private readonly List<FloorCell> _way = new List<FloorCell>();
        private int _waysAt = -1;

        /// <summary>Draw the walk from the door to everything on the floor.</summary>
        public bool WaysShown { get; set; }

        private void LayWays(FactoryFloor floor)
        {
            _crewFeet = null; _crew.Clear(); _dots.Clear(); _waysAt = -1;
            for (int i = 0; i < MostMarks; i++)
            {
                _arrows[i] = Make(_root, _arrowhead, _chalk, MarkOrder);
                _arrows[i].transform.localScale = new Vector3(0.5f, 0.5f, 1f);
                _crossRim[i] = Disc(_root, 0.62f, _muddy, MarkOrder);
                _crossA[i] = Bar(_root, 45f, 0.48f, 0.12f, MarkOrder + 1);
                _crossB[i] = Bar(_root, -45f, 0.48f, 0.12f, MarkOrder + 1);
                HideMark(i);
            }
        }

        private SpriteRenderer Bar(Transform parent, float turned, float wide, float high, int order)
        {
            SpriteRenderer bar = Box(parent, 0f, 0f, wide, high, _chalk, order);
            bar.transform.localEulerAngles = new Vector3(0f, 0f, turned);
            return bar;
        }

        // ---- the crew's feet ----

        private void MoveFeet(FactoryFloor floor, FactoryWalker walker, float seconds)
        {
            bool same = _crewFeet != null && _crew.Count == floor.PersonCount;
            for (int i = 0; same && i < _crew.Count; i++) same = ReferenceEquals(_crew[i], floor.PersonAt(i).Name);
            float pace = floor.Spec.WalkMsASquare > 0 ? 1000f / floor.Spec.WalkMsASquare : walker.Feel.WalkSpeed;
            if (!same)
            {
                _crewFeet = new RoomWalkers(floor.Room, Patience);
                _crew.Clear();
                for (int i = 0; i < floor.PersonCount; i++)
                {
                    _crew.Add(floor.PersonAt(i).Name);
                    _crewFeet.Add(floor.PersonAt(i).Cell, pace);
                }
            }
            for (int i = 0; i < floor.PersonCount; i++)
            {
                FactoryFloor.Person person = floor.PersonAt(i);
                if (person.Name == walker.Who) { _crewFeet.Steered(i, walker.Across, walker.Down); continue; }
                bool atWork = person.Working && person.Post != null && !person.Post.Worn;
                _crewFeet.Want(i, person.Cell, atWork || person.Errand != FloorErrand.None);
            }
            _crewFeet.Step(seconds);
        }

        private Vector2 FeetOf(int index) => new Vector2(_crewFeet.Across(index), _crewFeet.Down(index));
        private bool HasArrived(int index) => _crewFeet.Arrived(index);

        /// <summary>The eye sees them arrive a little after the count does, so the head is shaken when the feet are there.</summary>
        private void DrawHeadShake(FactoryFloor.Person person, PersonLook look, bool there, float bob, int order, float seconds)
        {
            const float Lasts = 1.8f;
            if (person.Errand == FloorErrand.SeeWhy && look.Errand != FloorErrand.SeeWhy) look.WillShake = true;
            look.Errand = person.Errand;
            if (look.WillShake && there)
            {
                look.WillShake = false; look.ShakeLeft = Lasts;
            }
            look.ShakeLeft = Mathf.Max(0f, look.ShakeLeft - seconds);
            bool shakes = look.ShakeLeft > 0f;
            if (shakes) look.Head.transform.localPosition += new Vector3(Mathf.Sin(look.ShakeLeft * 14f) * 0.11f, 0f, 0f);
            var above = new Vector3(0f, 1.42f + bob, 0f);
            Show(look.NoRim, shakes); Show(look.NoA, shakes); Show(look.NoB, shakes);
            if (!shakes) return;
            look.NoRim.transform.localPosition = look.NoA.transform.localPosition = look.NoB.transform.localPosition = above;
            look.NoA.transform.localEulerAngles = new Vector3(0f, 0f, 45f);
            look.NoB.transform.localEulerAngles = new Vector3(0f, 0f, -45f);
            Order(look.NoRim, order + 40); Order(look.NoA, order + 41); Order(look.NoB, order + 41);
        }

        // ---- on the things ----

        private void SeeWhoMends(FactoryFloor floor)
        {
            for (int i = 0; i < floor.PersonCount; i++)
            {
                FactoryFloor.Person person = floor.PersonAt(i);
                if (person.Errand != FloorErrand.Mend || person.ErrandEndsMs == 0 || person.ErrandPiece.Id >= _pieces.Count) continue;
                PieceLook look = _pieces[person.ErrandPiece.Id];
                if (look != null) look.Mending = 1f - Mathf.Clamp01((person.ErrandEndsMs - floor.NowMs) / (float)person.ErrandPiece.Spec.MendMs);
            }
        }

        private void DrawCare(FactoryFloor floor, FactoryPiece piece, PieceLook look, int left, int right, int order)
        {
            bool cross = !floor.PeopleCanCome(piece);
            Show(look.CrossRim, cross); Show(look.CrossA, cross); Show(look.CrossB, cross);
            if (cross)
            {
                var at = new Vector3((left + right) * 0.5f, 0.2f, 0f);
                look.CrossRim.transform.localPosition = look.CrossA.transform.localPosition = look.CrossB.transform.localPosition = at;
                look.CrossA.transform.localEulerAngles = new Vector3(0f, 0f, 45f);
                look.CrossB.transform.localEulerAngles = new Vector3(0f, 0f, -45f);
                Order(look.CrossRim, order + 9); Order(look.CrossA, order + 10); Order(look.CrossB, order + 10);
            }
            if (look.Arrow == null) return;
            Show(look.Arrow, !cross || piece.Spec.Length > 1);
            // Worn out: it has slipped out of true and blinks.
            look.Arrow.transform.localEulerAngles = new Vector3(0f, 0f, piece.Worn ? 28f : 0f);
            if (piece.Worn) look.Arrow.color = Blink(_chalk, _dark);
            look.Deck.transform.localEulerAngles = new Vector3(0f, 0f, piece.Worn ? 5f : 0f);
        }

        // ---- squares and ways ----

        private bool ArrowsShown(FactoryFloor floor, FactoryWalker walker) => WaysShown || floor.ClipboardHolder == walker.Who;

        private void HideMark(int i) { Show(_arrows[i], false); Show(_crossA[i], false); Show(_crossB[i], false); Show(_crossRim[i], false); }

        private void DrawWays(FactoryFloor floor, FactoryWalker walker)
        {
            int used = 0;
            bool all = ArrowsShown(floor, walker);
            for (int i = 0; i < floor.PieceCount; i++)
            {
                FactoryPiece piece = floor.PieceAt(i);
                bool held = piece == walker.Holding, cut = !floor.PeopleCanCome(piece);
                if (!all && !cut) continue;
                PlaceShape shape = piece.Spec.Shape;
                for (int free = 0; free < shape.FreeCount && used < MostMarks; free++)
                {
                    bool reached = floor.Room.FreeReached(piece.Id, free);
                    if (!reached && !cut) continue;   // another square stands in for it
                    FloorCell cell = shape.FreeCell(free, piece.At, piece.Facing);
                    if (!floor.Room.Has(cell)) continue;
                    var at = new Vector3(cell.Col + 0.5f, -(cell.Row + 0.5f), 0f);
                    Show(_arrows[used], reached && all);
                    Show(_crossA[used], !reached); Show(_crossB[used], !reached); Show(_crossRim[used], !reached);
                    _arrows[used].transform.localPosition = _crossA[used].transform.localPosition =
                        _crossB[used].transform.localPosition = _crossRim[used].transform.localPosition = at;
                    _arrows[used].transform.localEulerAngles = new Vector3(0f, 0f, AngleOf(shape.Free(free).Looks.Turned(piece.Facing)));
                    Color colour = _chalk;
                    colour.a = held ? 1f : 0.45f;
                    _arrows[used].color = colour;
                    Order(_arrows[used], held ? MarkOrder : 6);
                    used++;
                }
            }
            for (int i = used; i < MostMarks; i++) HideMark(i);
            DrawDots(floor);
        }

        private void DrawDots(FactoryFloor floor)
        {
            if (!WaysShown)
            {
                if (_waysAt >= 0) for (int i = 0; i < _dots.Count; i++) Show(_dots[i], false);
                _waysAt = -1;
                return;
            }
            if (_waysAt == floor.Room.Version) return;
            _waysAt = floor.Room.Version;
            for (int i = 0; i < _dots.Count; i++) Show(_dots[i], false);
            for (int i = 0; i < floor.PieceCount; i++)
            {
                FactoryPiece piece = floor.PieceAt(i);
                PlaceShape shape = piece.Spec.Shape;
                int group = 0;
                for (int free = 0; free < shape.FreeCount; free++)
                {
                    if (!floor.Room.FreeReached(piece.Id, free) || (shape.Free(free).AnyOf != 0 && shape.Free(free).AnyOf == group)) continue;
                    group = shape.Free(free).AnyOf;
                    if (!floor.Room.TryWayFromDoor(shape.FreeCell(free, piece.At, piece.Facing), Goer.Staff, _way)) continue;
                    for (int step = 0; step < _way.Count; step++)
                    {
                        Dot(floor.Room.Cols, _way[step], _way[step]);
                        if (step > 0) Dot(floor.Room.Cols, _way[step - 1], _way[step]);
                    }
                }
            }
        }

        /// <summary>One dot in the middle of a square or on the edge between two; the same spot is only drawn once.</summary>
        private void Dot(int cols, FloorCell a, FloorCell b)
        {
            int spot = (a.Row + b.Row) * cols * 2 + a.Col + b.Col;
            while (_dots.Count <= spot) { SpriteRenderer made = Disc(_root, DotSize, _chalk, 7); made.enabled = false; _dots.Add(made); }
            _dots[spot].transform.localPosition = new Vector3((a.Col + b.Col + 1) * 0.5f, -(a.Row + b.Row + 1) * 0.5f, 0f);
            Show(_dots[spot], true);
        }
    }
}
