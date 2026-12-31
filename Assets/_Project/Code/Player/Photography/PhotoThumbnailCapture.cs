using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;
using HiddenHarbours.Core;

namespace HiddenHarbours.Player
{
    /// <summary>
    /// <b>Takes the album's little picture</b> (save v28; owner 2026-11-26: "yes photoalbum should save small
    /// pictures as little poloraids"). On a kept shutter it renders the frame once, at the art grid
    /// (<see cref="FigurePixelGrid.ArtPixelsPerMetre"/> pixels a metre), from a hidden camera copied off the
    /// main one, then averages that down to the def's thumbnail size (<see cref="PhotoThumbnail.Average"/>) and
    /// hands back the stored string: one flat colour a pixel.
    ///
    /// <para><b>Once per shutter, never per frame.</b> The render target is made for the one picture
    /// and released when it has been read. With no main camera or no graphics device (a headless test) it
    /// gives null and the picture keeps an empty thumbnail; the record is kept either way.</para>
    /// </summary>
    public static class PhotoThumbnailCapture
    {
        private static Camera _capture;
        private static readonly List<AsyncGPUReadbackRequest> Waiting = new List<AsyncGPUReadbackRequest>();
        private static readonly List<Working> Prints = new List<Working>();

        // A print being worked beside the game.
        private struct Working
        {
            public Task<string> Work;
            public Action<string> Kept;
        }

        /// <summary>Only the album print is reframed. Scoring and the viewfinder keep the entire frame.</summary>
        public static Rect AlbumFrame(PhotoCameraDef def, Rect frame, in PhotoSubjectResult best)
        {
            var subject = def != null ? def.Subject(best.SubjectId) : null;
            if (subject == null) return frame;
            float w = subject.CropWidthMetres, h = subject.CropHeightMetres;
            if (!(w > 0f && h > 0f && w <= frame.width && h <= frame.height)) return frame;
            return new Rect(Mathf.Clamp(best.WorldPosition.x - w * 0.5f, frame.xMin, frame.xMax - w),
                            Mathf.Clamp(best.WorldPosition.y + subject.CropRaiseMetres - h * 0.5f, frame.yMin, frame.yMax - h), w, h);
        }

        /// <summary>
        /// The picture of <paramref name="frame"/> as it is now, handed to <paramref name="kept"/> a frame or two
        /// later: it is drawn at once and read back when the graphics card has finished it, so the press does not
        /// wait for the card. Where that cannot be done it is read at once.
        /// </summary>
        public static void TakeLater(PhotoCameraDef def, Rect frame, in PhotoSubjectResult best, Action<string> kept)
        {
            Rect print = AlbumFrame(def, frame, best);
            RenderTexture drawn = Draw(def, print);
            if (drawn == null) return;
            // As it was at the press, whatever comes into focus before the card has finished.
            PhotoSoftBackgroundDef soft = PhotoFocus.Def;
            float amount = PhotoFocus.Amount;
            Vector3 calm = PhotoFocus.Calm;
            int sourceW = drawn.width, sourceH = drawn.height, w = def.ThumbnailWidthPx, h = def.ThumbnailHeightPx;
            if (!SystemInfo.supportsAsyncGPUReadback)
            {
                string now = Read(drawn, w, h, print.width, soft, amount, calm);
                RenderTexture.ReleaseTemporary(drawn);
                kept(now);
                return;
            }
            Waiting.Add(AsyncGPUReadback.Request(drawn, 0, TextureFormat.RGBA32, read =>
            {
                Waiting.RemoveAll(r => r.done);
                try { if (!read.hasError) KeepLater(kept, read.GetData<Color32>().ToArray(), sourceW, sourceH, w, h, print.width, soft, amount, calm); }
                finally { RenderTexture.ReleaseTemporary(drawn); }
            }));
        }

        /// <summary>A picture of the whole frame, taken before it is known which animal it is of.</summary>
        public sealed class Held
        {
            internal PhotoCameraDef Def;
            internal PhotoSoftBackgroundDef Soft;
            internal bool Come;
            internal Rect Print;
            internal Action<string> Kept;
            internal WildlifeSighting[] Animals;
            internal byte[] Sharp;

            /// <summary>The frame, and its pixels when they have come: what is in focus is in the alpha.</summary>
            public Rect Frame { get; internal set; }
            public Color32[] Pixels { get; internal set; }
            public int Width { get; internal set; }
            public int Height { get; internal set; }
            /// <summary><see cref="PhotoFocus.Amount"/> and <see cref="PhotoFocus.Calm"/> at the press.</summary>
            public float Amount { get; internal set; }
            public Vector3 Calm { get; internal set; }
        }

        /// <summary>Draw the whole of <paramref name="frame"/> as it is now; <see cref="Develop"/> makes the print
        /// of it. Null with nothing to draw it with.</summary>
        public static Held Hold(PhotoCameraDef def, Rect frame)
        {
            RenderTexture drawn = Draw(def, frame);
            if (drawn == null) return null;
            var held = new Held { Def = def, Frame = frame, Width = drawn.width, Height = drawn.height,
                                  Soft = PhotoFocus.Def, Amount = PhotoFocus.Amount, Calm = PhotoFocus.Calm, Animals = PhotoFocus.CopyPrinted() };
            if (!SystemInfo.supportsAsyncGPUReadback)
            {
                held.Pixels = Pixels(drawn);
                held.Come = true;
                RenderTexture.ReleaseTemporary(drawn);
                return held;
            }
            Waiting.Add(AsyncGPUReadback.Request(drawn, 0, TextureFormat.RGBA32, read =>
            {
                Waiting.RemoveAll(r => r.done);
                try
                {
                    if (!read.hasError) held.Pixels = read.GetData<Color32>().ToArray();
                    held.Come = true;
                    if (held.Kept != null) Out(held);
                }
                finally { RenderTexture.ReleaseTemporary(drawn); }
            }));
            return held;
        }

        /// <summary>The print of <paramref name="print"/>, a part of the frame held, handed to
        /// <paramref name="kept"/> as soon as the card has given the pixels. <paramref name="seen"/> says which of its animals
        /// were seen after all.</summary>
        public static void Develop(Held held, Rect print, Action<string> kept, Predicate<WildlifeSighting> seen = null)
        {
            if (held == null || kept == null) return;
            if (seen != null && held.Animals.Length > 0)
            {
                // One that turned out to be hidden is ground like the rest: a patch of wall in its shape must not stay sharp.
                held.Sharp = new byte[256];
                bool any = false, dark = true;
                for (int i = 0; i < held.Animals.Length; i++)
                {
                    if (!seen(held.Animals[i])) continue;
                    held.Sharp[PhotoFocus.PrintSharp(i)] = 255;
                    if (!held.Animals[i].Visible || !held.Frame.Contains(held.Animals[i].WorldPosition)) continue;   // at the edge
                    any = true;
                    dark &= held.Soft.IsDark(held.Animals[i].SubjectId);
                }
                held.Calm = dark ? held.Soft.CalmForDark : held.Soft.Calm;
                if (!any) held.Amount = 0f;
            }
            held.Print = print;
            held.Kept = kept;
            if (held.Come) Out(held);
        }

        private static void Out(Held held)
        {
            if (held.Pixels == null) return;
            float px = held.Width / held.Frame.width;
            int w = Mathf.Clamp(Mathf.RoundToInt(held.Print.width * px), 1, held.Width), h = Mathf.Clamp(Mathf.RoundToInt(held.Print.height * px), 1, held.Height);
            int left = Mathf.Clamp(Mathf.RoundToInt((held.Print.xMin - held.Frame.xMin) * px), 0, held.Width - w);
            int low = Mathf.Clamp(Mathf.RoundToInt((held.Print.yMin - held.Frame.yMin) * px), 0, held.Height - h);
            var part = new Color32[w * h];
            for (int y = 0; y < h; y++) Array.Copy(held.Pixels, (low + y) * held.Width + left, part, y * w, w);
            if (held.Sharp != null) for (int i = 0; i < part.Length; i++) part[i].a = held.Sharp[part[i].a];
            held.Pixels = null;
            KeepLater(held.Kept, part, w, h, held.Def.ThumbnailWidthPx, held.Def.ThumbnailHeightPx, held.Print.width, held.Soft, held.Amount, held.Calm);
        }

        /// <summary>Wait for the pictures still being read: before the game is left or put away.</summary>
        public static void Finish()
        {
            for (int i = Waiting.Count - 1; i >= 0 && i < Waiting.Count; i--) Waiting[i].WaitForCompletion();
            Waiting.Clear();
            Deliver(true);
        }

        /// <summary>Hand over the prints that are ready, or with <paramref name="wait"/> every one.</summary>
        public static void Deliver(bool wait = false)
        {
            for (int i = 0; i < Prints.Count;)
            {
                Working p = Prints[i];
                if (!wait && !p.Work.IsCompleted) { i++; continue; }
                Prints.RemoveAt(i);
                try { p.Kept(p.Work.GetAwaiter().GetResult()); }
                catch (Exception e) { Debug.LogException(e); }
            }
        }

        // The softening is plain arithmetic of some fifteen milliseconds: too much for one frame, so it is done beside it.
        private static void KeepLater(Action<string> kept, Color32[] source, int sourceW, int sourceH, int w, int h, float metres,
                                      PhotoSoftBackgroundDef soft, float amount, Vector3 calm)
            => Prints.Add(new Working { Kept = kept, Work = Task.Run(() => Keep(source, sourceW, sourceH, w, h, metres, soft, amount, calm)) });

        /// <summary>The stored thumbnail of <paramref name="frame"/> (world metres), or null when there is
        /// nothing to render with.</summary>
        public static string Take(PhotoCameraDef def, Rect frame)
        {
            RenderTexture drawn = Draw(def, frame);
            if (drawn == null) return null;
            try { return Read(drawn, def.ThumbnailWidthPx, def.ThumbnailHeightPx, frame.width, PhotoFocus.Def, PhotoFocus.Amount, PhotoFocus.Calm); }
            finally { RenderTexture.ReleaseTemporary(drawn); }
        }

        /// <summary>The frame as <see cref="DrawBright"/> draws it, brought down to the 8 bits a print is read from, in a
        /// temporary target the caller releases.</summary>
        private static RenderTexture Draw(PhotoCameraDef def, Rect frame)
        {
            RenderTexture bright = DrawBright(def, frame);
            if (bright == null) return null;
            RenderTexture print = RenderTexture.GetTemporary(bright.width, bright.height, 0, RenderTextureFormat.ARGB32);
            print.filterMode = FilterMode.Point;
            RenderTexture previous = RenderTexture.active;
            bool write = GL.sRGBWrite;
            try
            {
                GL.sRGBWrite = QualitySettings.activeColorSpace == ColorSpace.Linear;
                Graphics.Blit(bright, print);
                return print;
            }
            finally
            {
                GL.sRGBWrite = write;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(bright);
            }
        }

        // The game draws in more than 8 bits, and the light of its lamps needs them: a lamp's pool multiplies the dark
        // ground by up to a dozen, and in an 8-bit frame what one drawing adds is cut off at the ground once more. So a
        // photograph is drawn as the game is and only then brought down.
        /// <summary>The frame drawn at the art grid, in a temporary target the caller releases; null with nothing
        /// to draw it with.</summary>
        private static RenderTexture DrawBright(PhotoCameraDef def, Rect frame)
        {
            if (def == null || frame.width <= 0f || frame.height <= 0f) return null;
            Camera main = Camera.main;
            if (main == null) return null;
            // Without a graphics device (the build machine) a render of the island takes the editor down.
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return null;

            int sourceW = Mathf.Max(1, Mathf.RoundToInt(frame.width * FigurePixelGrid.ArtPixelsPerMetre));
            int sourceH = Mathf.Max(1, Mathf.RoundToInt(frame.height * FigurePixelGrid.ArtPixelsPerMetre));

            Camera cam = CaptureCamera();
            if (cam == null) return null;
            cam.CopyFrom(main);
            // The copy brings along the view that pixel snapping fixed on the main camera, which would keep it
            // looking where the main camera looks; without it the copy looks from where it stands.
            cam.ResetWorldToCameraMatrix();
            cam.enabled = false;
            cam.orthographic = true;
            cam.orthographicSize = frame.height * 0.5f;
            cam.aspect = frame.width / frame.height;
            Vector3 at = main.transform.position;
            cam.transform.SetPositionAndRotation(new Vector3(frame.center.x, frame.center.y, at.z),
                                                 main.transform.rotation);

            RenderTexture target = RenderTexture.GetTemporary(sourceW, sourceH, 24, RenderTextureFormat.ARGBHalf);
            target.filterMode = FilterMode.Point;
            RenderTexture previous = RenderTexture.active;
            try
            {
                cam.targetTexture = target;
                PhotoFocus.Print = cam;   // what is in focus comes out in the alpha
                // Who stands before whom is brought up to date only after every LateUpdate; without this a thing just
                // taken up or set down can be missing from the print.
                SortingGroup.UpdateAllSortingGroups();
                cam.Render();
                return target;
            }
            finally
            {
                PhotoFocus.Print = null;
                cam.targetTexture = null;
                RenderTexture.active = previous;
            }
        }

        private static string Read(RenderTexture drawn, int w, int h, float metres, PhotoSoftBackgroundDef soft, float amount, Vector3 calm)
            => Keep(Pixels(drawn), drawn.width, drawn.height, w, h, metres, soft, amount, calm);

        private static Color32[] Pixels(RenderTexture drawn)
        {
            RenderTexture previous = RenderTexture.active;
            var read = new Texture2D(drawn.width, drawn.height, TextureFormat.RGBA32, false);
            try
            {
                RenderTexture.active = drawn;
                read.ReadPixels(new Rect(0, 0, drawn.width, drawn.height), 0, 0, false);
                return read.GetPixels32();
            }
            finally
            {
                RenderTexture.active = previous;
                UnityEngine.Object.Destroy(read);
            }
        }

        private static string Keep(Color32[] source, int sourceW, int sourceH, int w, int h, float metres,
                                   PhotoSoftBackgroundDef soft, float amount, Vector3 calm)
        {
            var small = new Color32[w * h];
            return PhotoSoftBackground.Average(soft, amount, calm, w / metres, source, sourceW, sourceH, small, w, h)
                ? PhotoThumbnail.Encode(small, w, h) : null;
        }

        /// <summary>What is slow the first time is done before his first press: here a small print is worked, while
        /// the game loads, and thrown away.</summary>
        public static void Ready(PhotoCameraDef def)
        {
            var part = new Color32[48];
            for (int i = 0; i < part.Length; i++) part[i] = new Color32(90, 90, 90, (byte)(i % 3 == 0 ? 255 : 0));
            Keep(part, 8, 6, 8, 6, 0.25f, PhotoSoftBackgroundDef.Load(), 1f, Vector3.one);
        }

        /// <summary>And here a small patch of the world is drawn, when there is one. False: not yet.</summary>
        public static bool ReadyToDraw(PhotoCameraDef def)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return true;
            Camera main = Camera.main;
            if (main == null) return false;
            var patch = new Rect((Vector2)main.transform.position, new Vector2(3f, 2.125f));
            Develop(Hold(def, patch), patch, _ => { });
            return true;
        }

        private static Camera CaptureCamera()
        {
            if (_capture != null) return _capture;
            var go = new GameObject("PhotoThumbnailCapture") { hideFlags = HideFlags.HideAndDontSave };
            UnityEngine.Object.DontDestroyOnLoad(go);
            _capture = go.AddComponent<Camera>();
            _capture.enabled = false;
            return _capture;
        }
    }
}
