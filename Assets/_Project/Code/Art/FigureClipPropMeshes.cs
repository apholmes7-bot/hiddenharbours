using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// <b>The props a clip puts in view of its own, drawn where its frame puts them</b>: a mesh figure's mug at the
    /// lips, the keeper's cloth on the bar, the jug over the mug. The clip has no tool track to aim by, and one
    /// frame may show two pieces (one per hand, or one set down), so this reads the skin's baked
    /// <see cref="ClipPropTrack"/> for the clip drawn: on the frame drawn, each key's piece is mounted on the
    /// figure's facet frame at the key's grip point and attitude, as <see cref="FigureHeldPropMesh"/> mounts a tool.
    /// A piece the clip has set down stays where the clip put it for as long as the clip shows it.
    ///
    /// <para>One <see cref="IsoFacetHeldPropRenderer"/> per piece seen, made the first time the piece is drawn and
    /// kept: a clip that hands a mug back and forth costs no rebuild, and nothing allocates per frame once each piece
    /// is built (rule 7). The track is looked up once per clip change.</para>
    /// </summary>
    public sealed class FigureClipPropMeshes
    {
        private sealed class Piece
        {
            public HeldPropMeshDef Def;
            public IsoFacetHeldPropRenderer Renderer;
            public bool Refused;
            public bool Drawn;
        }

        private readonly Transform _home;
        private readonly string _name;
        private readonly List<Piece> _pieces = new List<Piece>();
        private IsoCharacterFigureRenderer _reachFigure;

        // Resolved once per skin / clip, never per frame.
        private CharacterSkinDef _skin;
        private string _clipKey;
        private bool _hasTrack;
        private ClipPropTrack _track;

        /// <param name="home">Where the renderers' objects are made and given back to when hidden.</param>
        /// <param name="name">The renderer objects' name.</param>
        public FigureClipPropMeshes(Transform home, string name)
        {
            _home = home;
            _name = string.IsNullOrEmpty(name) ? "FigureClipProp" : name;
        }

        /// <summary>How many pieces were drawn on the last <see cref="TryDraw"/>.</summary>
        public int DrawnCount { get; private set; }

        /// <summary>True on a frame at least one piece is drawn.</summary>
        public bool Drawing => DrawnCount > 0;

        /// <summary>The renderer drawing <paramref name="def"/> this frame, or null. For tests and plates.</summary>
        public IsoFacetHeldPropRenderer RendererOf(HeldPropMeshDef def)
        {
            foreach (Piece p in _pieces)
                if (ReferenceEquals(p.Def, def) && p.Drawn) return p.Renderer;
            return null;
        }

        /// <summary>The pieces drawn this frame, appended to <paramref name="into"/>. For tests and plates.</summary>
        public void DrawnPieces(List<HeldPropMeshDef> into)
        {
            foreach (Piece p in _pieces)
                if (p.Drawn) into.Add(p.Def);
        }

        /// <summary>
        /// Draw the props of the clip <paramref name="figure"/> drew this frame, on the frame it drew; hide every
        /// piece that frame does not show. <paramref name="switchOn"/> is <see cref="GameConfig.MeshHandToolInHand"/>.
        /// Returns how many pieces are drawn.
        /// </summary>
        public int TryDraw(bool switchOn, IsoCharacterFigureRenderer figure)
        {
            DrawnCount = 0;
            foreach (Piece p in _pieces) p.Drawn = false;
            if (switchOn && figure != null && figure.IsConfigured && figure.Visible && figure.SkinDef != null
                && !string.IsNullOrEmpty(figure.DrawnStateKey))
            {
                Resolve(figure.SkinDef, figure.DrawnStateKey);
                if (_hasTrack)
                {
                    int frame = figure.DrawnFrame;
                    for (int s = 0; s < ClipPropTrack.SlotsPerFrame; s++)
                    {
                        if (!_track.TryGetKey(frame, s, out ClipPropKey key)) continue;
                        Piece piece = Ensure(_track.Pieces[key.Piece], figure);
                        if (piece == null || piece.Drawn) continue;
                        if (piece.Renderer.Mount(figure, key.Position, key.Rotation))
                        {
                            piece.Drawn = true;
                            DrawnCount++;
                        }
                    }
                }
            }

            float reach = 0f;
            foreach (Piece p in _pieces)
            {
                if (p.Drawn) reach = Mathf.Max(reach, p.Renderer.TipLocal.magnitude);
                else if (p.Renderer != null) p.Renderer.Hide();
            }
            KeepReach(DrawnCount > 0 ? figure : null, reach);
            return DrawnCount;
        }

        /// <summary>
        /// How many pieces <paramref name="track"/> draws on <paramref name="frame"/>: its keys that resolve, one per
        /// piece (the rule <see cref="TryDraw"/> mounts by). Pure; allocation-free.
        /// </summary>
        public static int PiecesOn(in ClipPropTrack track, int frame)
        {
            int n = 0, first = ClipPropKey.NoPiece;
            for (int s = 0; s < ClipPropTrack.SlotsPerFrame; s++)
            {
                if (!track.TryGetKey(frame, s, out ClipPropKey key) || key.Piece == first) continue;
                if (n == 0) first = key.Piece;
                n++;
            }
            return n;
        }

        /// <summary>Stop drawing every piece.</summary>
        public void Hide()
        {
            DrawnCount = 0;
            foreach (Piece p in _pieces)
            {
                p.Drawn = false;
                if (p.Renderer != null) p.Renderer.Hide();
            }
            KeepReach(null, 0f);
        }

        /// <summary>Destroy what this made.</summary>
        public void Dispose()
        {
            Hide();
            foreach (Piece p in _pieces)
            {
                if (p.Renderer == null) continue;
                if (Application.isPlaying) Object.Destroy(p.Renderer.gameObject);
                else Object.DestroyImmediate(p.Renderer.gameObject);
            }
            _pieces.Clear();
        }

        private void Resolve(CharacterSkinDef skin, string key)
        {
            // A clip key is the figure's own string reference while it holds a clip, so the lookup runs once per
            // clip change, not per frame.
            if (ReferenceEquals(skin, _skin) && ReferenceEquals(key, _clipKey)) return;
            _skin = skin;
            _clipKey = key;
            _hasTrack = skin.TryGetClipProps(key, out _track);
        }

        private Piece Ensure(HeldPropMeshDef def, IsoCharacterFigureRenderer figure)
        {
            Piece piece = null;
            foreach (Piece p in _pieces)
                if (ReferenceEquals(p.Def, def)) { piece = p; break; }
            if (piece == null)
            {
                piece = new Piece { Def = def };
                _pieces.Add(piece);
            }
            if (piece.Refused) return null;
            if (piece.Renderer != null && piece.Renderer.IsConfigured) return piece;

            if (piece.Renderer == null)
            {
                var go = new GameObject(_name) { hideFlags = HideFlags.DontSave };
                if (_home != null)
                {
                    go.transform.SetParent(_home, false);
                    go.layer = _home.gameObject.layer;
                }
                piece.Renderer = go.AddComponent<IsoFacetHeldPropRenderer>();
            }
            CharacterSkinDef skin = figure.SkinDef;
            // A piece plots no line (a mug, a cloth): built whole, its reach the corner farthest from its grip.
            if (piece.Renderer.Configure(def, new IsoFacetHeldPropMesh.Options(), skin.PivotPx, skin.PxPerMetre,
                                         out string why))
                return piece;
            piece.Refused = true;
            Debug.LogWarning($"[{_name}] {why}: '{(def != null ? def.Id : "null")}' is not drawn.");
            return null;
        }

        private void KeepReach(IsoCharacterFigureRenderer figure, float metres)
        {
            if (!ReferenceEquals(figure, _reachFigure) && _reachFigure != null)
                _reachFigure.SetHeldReachMetres(IsoCharacterFigureRenderer.HeldReachClipProps, 0f);
            _reachFigure = figure;
            if (figure != null) figure.SetHeldReachMetres(IsoCharacterFigureRenderer.HeldReachClipProps, metres);
        }
    }
}
