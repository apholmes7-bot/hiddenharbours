using System;
using System.Collections.Generic;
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

        /// <summary>Only the album print is reframed. Scoring and the viewfinder keep the entire frame.</summary>
        public static Rect AlbumFrame(PhotoCameraDef def, Rect frame, in PhotoSubjectResult best)
        {
            var subject = def != null ? def.Subject(best.SubjectId) : null;
            if (subject == null) return frame;
            float w = subject.CropWidthMetres, h = subject.CropHeightMetres;
            if (!(w > 0f && h > 0f && w <= frame.width && h <= frame.height)) return frame;
            return new Rect(Mathf.Clamp(best.WorldPosition.x - w * 0.5f, frame.xMin, frame.xMax - w),
                            Mathf.Clamp(best.WorldPosition.y - h * 0.5f, frame.yMin, frame.yMax - h), w, h);
        }

        /// <summary>
        /// The picture of <paramref name="frame"/> as it is now, handed to <paramref name="kept"/> a frame or two
        /// later: it is drawn at once and read back when the graphics card has finished it, so the press does not
        /// wait for the card. Where that cannot be done it is read at once.
        /// </summary>
        public static void TakeLater(PhotoCameraDef def, Rect frame, in PhotoSubjectResult best, Action<string> kept)
        {
            RenderTexture drawn = Draw(def, AlbumFrame(def, frame, best));
            if (drawn == null) return;
            int sourceW = drawn.width, sourceH = drawn.height, w = def.ThumbnailWidthPx, h = def.ThumbnailHeightPx;
            if (!SystemInfo.supportsAsyncGPUReadback)
            {
                string now = Read(drawn, w, h);
                RenderTexture.ReleaseTemporary(drawn);
                kept(now);
                return;
            }
            Waiting.Add(AsyncGPUReadback.Request(drawn, 0, TextureFormat.RGBA32, read =>
            {
                Waiting.RemoveAll(r => r.done);
                try { if (!read.hasError) kept(Keep(read.GetData<Color32>().ToArray(), sourceW, sourceH, w, h)); }
                finally { RenderTexture.ReleaseTemporary(drawn); }
            }));
        }

        /// <summary>Wait for the pictures still being read: before the game is left or put away.</summary>
        public static void Finish()
        {
            for (int i = Waiting.Count - 1; i >= 0 && i < Waiting.Count; i--) Waiting[i].WaitForCompletion();
            Waiting.Clear();
        }

        /// <summary>The stored thumbnail of <paramref name="frame"/> (world metres), or null when there is
        /// nothing to render with.</summary>
        public static string Take(PhotoCameraDef def, Rect frame)
        {
            RenderTexture drawn = Draw(def, frame);
            if (drawn == null) return null;
            try { return Read(drawn, def.ThumbnailWidthPx, def.ThumbnailHeightPx); }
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
                cam.Render();
                return target;
            }
            finally
            {
                cam.targetTexture = null;
                RenderTexture.active = previous;
            }
        }

        private static string Read(RenderTexture drawn, int w, int h)
        {
            RenderTexture previous = RenderTexture.active;
            var read = new Texture2D(drawn.width, drawn.height, TextureFormat.RGBA32, false);
            try
            {
                RenderTexture.active = drawn;
                read.ReadPixels(new Rect(0, 0, drawn.width, drawn.height), 0, 0, false);
                return Keep(read.GetPixels32(), drawn.width, drawn.height, w, h);
            }
            finally
            {
                RenderTexture.active = previous;
                UnityEngine.Object.Destroy(read);
            }
        }

        private static string Keep(Color32[] source, int sourceW, int sourceH, int w, int h)
        {
            var small = new Color32[w * h];
            return PhotoThumbnail.Average(source, sourceW, sourceH, small, w, h) ? PhotoThumbnail.Encode(small, w, h) : null;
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
