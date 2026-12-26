using System;
using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Player
{
    /// <summary>What a press of the shutter came to.</summary>
    public enum PhotoShotOutcome
    {
        /// <summary>Too soon after the last picture: nothing happened.</summary>
        Cooling = 0,

        /// <summary>The frame held nothing the album can name: nothing kept.</summary>
        NothingInFrame = 1,

        /// <summary>The album is full: nothing kept.</summary>
        AlbumFull = 2,

        /// <summary>The picture is in the album.</summary>
        Kept = 3,

        /// <summary>The picture is taken; what it holds is known in a few frames (<see cref="PhotoCameraModel.Settle"/>).</summary>
        Looking = 4,
    }

    /// <summary>
    /// <b>The camera's own logic, with no scene in it</b>: up or down, where the frame is aimed, and what a
    /// press of the shutter keeps. The <see cref="PlayerPhotoCamera"/> behaviour feeds it the player's place,
    /// the intents and the clock; an EditMode test feeds it the same by hand.
    ///
    /// <para><b>Presentation until the shutter.</b> Raising, aiming and lowering change nothing but this
    /// object. Only <see cref="Shoot"/> touches the save, and only to add the one album row.</para>
    ///
    /// <para><b>No allocation per frame</b> (rule 7): the read buffers are made once, here; the shutter
    /// allocates the one row it keeps and the one line it shows.</para>
    /// </summary>
    public sealed class PhotoCameraModel
    {
        private readonly PhotoCameraDef _def;
        private readonly WildlifeSighting[] _scratch;
        private readonly WildlifeSighting[] _inFrame;
        private readonly WildlifeSighting[] _pressed;
        private readonly WildlifeSighting[] _wide;
        private readonly PhotoSubjectResult[] _results;
        private Vector2 _lastFacing = Vector2.right;
        private float _readyAt;
        // The picture taken but not yet named: what was in it, and where and when it was taken.
        private int _pressedCount;
        private string _pressedKey, _pressedRegion;
        private double _pressedAt;
        private Vector2 _pressedFrom;
        // How many of _inFrame the last press at once saw, and from where.
        private int _shotCount;
        private Vector2 _shotFrom;

        public PhotoCameraModel(PhotoCameraDef def)
        {
            _def = def;
            int read = def != null ? Mathf.Max(1, def.MaxSightingsRead) : 1;
            _scratch = new WildlifeSighting[read];
            _inFrame = new WildlifeSighting[read];
            _pressed = new WildlifeSighting[read];
            _wide = new WildlifeSighting[read];
            _results = new PhotoSubjectResult[def != null ? Mathf.Max(1, def.MaxSubjectsPerPhoto) : 1];
        }

        public PhotoCameraDef Def => _def;

        /// <summary>True while the camera is up.</summary>
        public bool IsUp { get; private set; }

        /// <summary>The frame's centre less where he stands (world metres).</summary>
        public Vector2 Aim { get; private set; }

        /// <summary>The kinds of animal the last kept (or judged) picture held, best first.</summary>
        public PhotoSubjectResult[] LastResults => _results;

        /// <summary>How many of <see cref="LastResults"/> are meaningful.</summary>
        public int LastCount { get; private set; }

        /// <summary>The row the last press kept, or null.</summary>
        public PhotoRecordDto LastKept { get; private set; }

        /// <summary>A picture is taken and not yet named.</summary>
        public bool IsLooking { get; private set; }

        /// <summary>The frame of the picture <see cref="Settle"/> named last.</summary>
        public Rect PressedFrame { get; private set; }

        /// <summary>The save that picture belongs to, whichever is loaded by the time it is named.</summary>
        public SaveData PressedSave { get; private set; }

        /// <summary>Remember which way he faces (a zero facing, as on deck, keeps the last one).</summary>
        public void NoteFacing(Vector2 facing)
        {
            if (facing.sqrMagnitude > 1e-6f) _lastFacing = facing.normalized;
        }

        /// <summary>Lift the camera: the frame starts <see cref="PhotoCameraDef.StartReachMetres"/> ahead of
        /// the way he last faced.</summary>
        public void Raise()
        {
            if (_def == null) return;
            IsUp = true;
            Aim = PhotoScoring.ClampAim(_def, _lastFacing * _def.StartReachMetres);
        }

        public void Lower() => IsUp = false;

        /// <summary>Slide the frame by <paramref name="axis"/> (the aim keys, -1..1 a side) for
        /// <paramref name="dt"/> seconds, held inside the camera's reach.</summary>
        public void Steer(Vector2 axis, float dt)
        {
            if (!IsUp || _def == null || dt <= 0f) return;
            if (axis.sqrMagnitude > 1f) axis = axis.normalized;
            Aim = PhotoScoring.ClampAim(_def, Aim + axis * (_def.AimSpeedMetresPerSecond * dt));
        }

        /// <summary>One frame of what the camera has in focus (<see cref="PhotoFocus"/>). Allocates nothing.</summary>
        public void Focus(PhotoSoftBackgroundDef soft, Vector2 standingAt, float now, float dt)
        {
            if (!IsUp || soft == null || !soft.IsOn) { PhotoFocus.Clear(); return; }
            Rect frame = FrameFor(standingAt);
            int n = WildlifePresences.CopyInFrame(PhotoFocus.ReadFrame(soft, frame), _scratch, _inFrame, true);
            n = PhotoSeen.WhileAiming(_def, standingAt, frame, _inFrame, n, now);
            PhotoFocus.Step(_def, soft, standingAt, frame, _inFrame, n, now, dt);
        }

        /// <summary>The picture just taken is to be drawn with its animals in focus and the rest soft, though the view
        /// is not soft yet; <see cref="PhotoFocus.EndPrint"/> when it is drawn. While it is not yet known which of
        /// them can be seen they are told apart in it.</summary>
        public void FocusPressed(PhotoSoftBackgroundDef soft)
        {
            if (soft == null) return;
            Vector2 from = IsLooking ? _pressedFrom : _shotFrom;
            Rect frame = IsLooking ? PressedFrame : FrameFor(from);
            // Those at the edge too, as in the view.
            int n = WildlifePresences.CopyInFrame(PhotoFocus.ReadFrame(soft, frame), _scratch, _wide, true), left = 0;
            for (int i = 0; i < n; i++)
                if (IsLooking || AtTheEdge(_wide[i], frame) || Has(_inFrame, _shotCount, _wide[i])) _wide[left++] = _wide[i];
            PhotoFocus.BeginPrint(_def, soft, from, frame, _wide, left, IsLooking);
        }

        private static bool AtTheEdge(in WildlifeSighting s, Rect frame) => !s.Visible || !frame.Contains(s.WorldPosition);

        private static bool Has(WildlifeSighting[] all, int count, in WildlifeSighting animal)
        {
            for (int i = 0; i < count; i++)
                if (all[i].Key == animal.Key && string.Equals(all[i].SubjectId, animal.SubjectId, StringComparison.Ordinal)) return true;
            return false;
        }

        /// <summary>Is there room in this album for one more?</summary>
        public bool HasRoom(SaveData save, string playerKey) => save != null && _def != null && PhotoAlbumRows.Count(save, playerKey) < _def.AlbumCapacity;

        /// <summary>Was this animal seen in the picture <see cref="Settle"/> named last? One at the edge is not looked up.</summary>
        public bool SawPressed(in WildlifeSighting animal) => AtTheEdge(animal, PressedFrame) || Has(_pressed, _pressedCount, animal);

        /// <summary>The patch of world the picture takes in, for a camera at <paramref name="standingAt"/>.</summary>
        public Rect FrameFor(Vector2 standingAt) => PhotoScoring.FrameAt(_def, standingAt + Aim);

        /// <summary>
        /// Press the shutter, judging what the wildlife seam reports (<see cref="WildlifePresences"/>). When it is not
        /// known yet which of them can be seen, the outcome is <see cref="PhotoShotOutcome.Looking"/>: the caller draws
        /// the picture now and asks <see cref="Settle"/> in the next frames.
        /// </summary>
        public PhotoShotOutcome Shoot(SaveData save, string playerKey, Vector2 standingAt, double gameSeconds,
                                      string regionId, float now)
        {
            Rect frame = FrameFor(standingAt);
            int n = WildlifePresences.CopyInFrame(frame, _scratch, _inFrame);
            if (IsUp && _def != null && now >= _readyAt && !IsLooking)
            {
                if (!PhotoSeen.IsKnown(_def, frame, _inFrame, n, now))
                {
                    LastKept = null;
                    _readyAt = now + _def.ShutterCooldownSeconds;
                    Array.Copy(_inFrame, _pressed, n);
                    _pressedCount = n;
                    PressedSave = save;
                    _pressedKey = playerKey;
                    _pressedRegion = regionId;
                    _pressedAt = gameSeconds;
                    _pressedFrom = standingAt;
                    PressedFrame = frame;
                    IsLooking = true;
                    PhotoSeen.Pressed(_def, frame, _pressed, n);
                    return PhotoShotOutcome.Looking;
                }
                n = PhotoSeen.AtThePress(_def, standingAt, frame, _inFrame, n, now);
            }
            _shotCount = n;
            _shotFrom = standingAt;
            return Shoot(save, playerKey, standingAt, gameSeconds, regionId, now, _inFrame, n);
        }

        /// <summary>
        /// Go on looking at the picture taken: a share of the work in every frame, or all of it
        /// <paramref name="atOnce"/> when there will be no next frame. Then it is judged, as it was at the press, and
        /// kept. <see cref="PhotoShotOutcome.Looking"/> until that is done.
        /// </summary>
        public PhotoShotOutcome Settle(float now, bool atOnce = false)
        {
            if (!IsLooking) return PhotoShotOutcome.Cooling;
            if (atOnce) _pressedCount = PhotoSeen.AtThePress(_def, _pressedFrom, PressedFrame, _pressed, _pressedCount, now);
            else if (!PhotoSeen.Settle(_def, _pressedFrom, PressedFrame, _pressed, ref _pressedCount, now)) return PhotoShotOutcome.Looking;
            IsLooking = false;
            return Judge(PressedSave, _pressedKey, _pressedFrom, _pressedAt, _pressedRegion, PressedFrame, _pressed, _pressedCount);
        }

        /// <summary>
        /// Press the shutter over a list of sightings the caller holds (what a test drives). Kept only when
        /// the camera is up, the cooldown has run, the frame holds a kind the album names and the album has
        /// room. <paramref name="now"/> is unscaled seconds, for the cooldown only: nothing about the
        /// picture depends on it, so it is the same picture on every machine (rule 5).
        /// </summary>
        public PhotoShotOutcome Shoot(SaveData save, string playerKey, Vector2 standingAt, double gameSeconds,
                                      string regionId, float now, WildlifeSighting[] sightings, int count)
        {
            LastKept = null;
            if (!IsUp || _def == null || now < _readyAt || IsLooking) return PhotoShotOutcome.Cooling;
            _readyAt = now + _def.ShutterCooldownSeconds;
            return Judge(save, playerKey, standingAt, gameSeconds, regionId, FrameFor(standingAt), sightings, count);
        }

        private PhotoShotOutcome Judge(SaveData save, string playerKey, Vector2 standingAt, double gameSeconds,
                                       string regionId, Rect frame, WildlifeSighting[] sightings, int count)
        {
            LastCount = PhotoScoring.Evaluate(_def, standingAt, frame, sightings, count, _results);
            if (LastCount == 0) return PhotoShotOutcome.NothingInFrame;

            LastKept = PhotoAlbumRows.Add(save, playerKey, gameSeconds, regionId, _results, LastCount,
                                          _def.AlbumCapacity);
            return LastKept != null ? PhotoShotOutcome.Kept : PhotoShotOutcome.AlbumFull;
        }

        /// <summary>The words for what a press came to ("3 grey seals: a fine picture.").</summary>
        public string LineFor(PhotoShotOutcome outcome)
        {
            if (_def == null) return "";
            switch (outcome)
            {
                case PhotoShotOutcome.NothingInFrame: return _def.NothingInFrameLine;
                case PhotoShotOutcome.AlbumFull: return _def.AlbumFullLine;
                case PhotoShotOutcome.Kept:
                    if (LastKept == null || LastKept.Subjects.Count == 0) return "";
                    PhotoSubjectDto best = LastKept.Subjects[0];
                    return string.Format(System.Globalization.CultureInfo.InvariantCulture, _def.TakenFormat,
                                         Capitalised(_def.CountedName(best.SubjectId, best.Count)),
                                         _def.QualityWord(LastKept.Score));
                default: return "";
            }
        }

        private static string Capitalised(string s) =>
            string.IsNullOrEmpty(s) ? "" : char.ToUpperInvariant(s[0]) + s.Substring(1);
    }
}
