using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>What a villager's work puts in her hands goes where her hands are drawn.</b> The work says each frame which
    /// pictures she carries and which stand where she left them (a pure function of her plan and the clock); this moves
    /// the carried ones with her palms, and takes up what is left between a thing's own place and her hand over a moment
    /// after she grips it or lets it go, so nothing leaps. Before she is posed, and while she is drawn from her sheet,
    /// a carried picture keeps the fixed place <see cref="CarriedDressing.Place"/> gave it. No allocation per frame.
    /// </summary>
    public sealed class CarriedByHand : IFigureHands
    {
        private struct Thing
        {
            public SpriteRenderer Picture;
            public bool Known, InHands, Carried, BothHands, Left;
            public float GripAboveFoot, HeadingDegrees, Toward;
            public Vector2 Drawn, Off;
        }

        private readonly SpriteRenderer _body;
        private readonly List<Thing> _things = new List<Thing>();
        private readonly float _seconds, _farthest;

        /// <inheritdoc/>
        public CharacterCarryPoseDef.Row Sockets { get; }

        /// <summary>Where her hands were last drawn, in the world (for tests and plates).</summary>
        public Vector2 LeftHand { get; private set; }
        /// <summary>As <see cref="LeftHand"/>.</summary>
        public Vector2 RightHand { get; private set; }

        private CarriedByHand(CharacterCarryPoseDef.Row sockets, SpriteRenderer body, float seconds, float farthest)
        {
            Sockets = sockets;
            _body = body;
            _seconds = seconds;
            _farthest = farthest;
        }

        /// <summary>Hands for this villager, or null when she has no figure or the game has no carry table.
        /// <paramref name="seconds"/>: how long a thing takes to come the last of the way to her palm, or from it;
        /// farther than <paramref name="farthest"/> metres it is another day or another place, and is simply there.</summary>
        public static CarriedByHand For(Component villager, SpriteRenderer body, float seconds, float farthest)
        {
            if (villager == null || !villager.TryGetComponent(out IsoCharacterSprite figure)) return null;
            var poses = Resources.Load<CharacterCarryPoseDef>(CharacterCarryPoseDef.ResourcesPath);
            if (poses == null) return null;
            var hands = new CarriedByHand(poses.TwoHandItem, body, seconds, farthest);
            figure.FigureHands = hands;
            return hands;
        }

        /// <summary>The picture in place <paramref name="slot"/> is in her hands this frame (already at its fixed place).</summary>
        public void Carry(int slot, SpriteRenderer picture, bool bothHands, bool left, float gripAboveFoot, float headingDegrees)
        {
            Thing t = At(slot, picture);
            Turned(ref t, true);
            t.Carried = true;
            t.BothHands = bothHands;
            t.Left = left;
            t.GripAboveFoot = gripAboveFoot;
            t.HeadingDegrees = headingDegrees;
            if (!t.Known) t.Drawn = picture.transform.position;
            t.Known = true;
            _things[slot] = t;
        }

        /// <summary>The picture stands on its own place this frame (already put there).</summary>
        /// <returns>False while it is still on its way there from a hand.</returns>
        public bool Stand(int slot, SpriteRenderer picture)
        {
            Thing t = At(slot, picture);
            Turned(ref t, false);
            t.Carried = false;
            Move(ref t, picture.transform.position);
            t.Known = true;
            _things[slot] = t;
            return t.Toward <= 0f;
        }

        /// <summary>It is not drawn this frame.</summary>
        public void Away(int slot)
        {
            if (slot < _things.Count) _things[slot] = default;
        }

        /// <inheritdoc/>
        public void HandsAt(in Matrix4x4 figure, Vector3 left, Vector3 right, Vector3 body)
        {
            LeftHand = figure.MultiplyPoint3x4(left);
            RightHand = figure.MultiplyPoint3x4(right);
            for (int i = 0; i < _things.Count; i++)
            {
                Thing t = _things[i];
                if (!t.Carried || t.Picture == null) continue;
                Vector3 grip = t.BothHands ? (left + right) * 0.5f : t.Left ? left : right;
                Vector2 at = figure.MultiplyPoint3x4(grip);
                // Its foot goes no lower than the ground under her hands, however low she bends with it.
                float above = at.y - figure.MultiplyPoint3x4(new Vector3(grip.x, grip.y, 0f)).y;
                Move(ref t, at + Vector2.down * Mathf.Min(t.GripAboveFoot, Mathf.Max(0f, above)));
                if (_body != null) t.Picture.sortingOrder = _body.sortingOrder + (Nearer(figure, grip, body, t.HeadingDegrees) ? 1 : -1);
                t.Carried = false;   // until her work says so again
                _things[i] = t;
            }
        }

        // Nearer the camera than her body; beside it, whichever way she faces decides.
        private bool Nearer(in Matrix4x4 figure, Vector3 grip, Vector3 body, float headingDegrees)
        {
            float toward = figure.MultiplyPoint3x4(new Vector3(body.x, body.y, 0f)).z - figure.MultiplyPoint3x4(new Vector3(grip.x, grip.y, 0f)).z;
            if (Mathf.Abs(toward) > Sockets.DepthDeadbandMeters) return toward > 0f;
            return Mathf.Cos(headingDegrees * Mathf.Deg2Rad) < 0f;
        }

        private Thing At(int slot, SpriteRenderer picture)
        {
            while (_things.Count <= slot) _things.Add(default);
            Thing t = _things[slot];
            if (t.Picture != picture) t = new Thing { Picture = picture };
            return t;
        }

        private void Turned(ref Thing t, bool inHands)
        {
            if (t.Known && t.InHands != inHands) t.Toward = -1f;   // it changes hands: measured where it is next put
            t.InHands = inHands;
        }

        private void Move(ref Thing t, Vector2 to)
        {
            if (t.Toward < 0f)
            {
                t.Off = t.Drawn - to;
                t.Toward = t.Off.magnitude <= _farthest ? _seconds : 0f;
            }
            Vector2 at = to;
            if (t.Toward > 0f && _seconds > 0f)
            {
                at += t.Off * (t.Toward / _seconds);
                t.Toward = Mathf.Max(0f, t.Toward - Time.deltaTime);
            }
            Transform picture = t.Picture.transform;
            picture.position = new Vector3(at.x, at.y, picture.position.z);
            t.Drawn = at;
        }
    }
}
