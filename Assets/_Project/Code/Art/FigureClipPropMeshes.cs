using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;
using UnityEngine.Rendering;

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
            /// <summary>Drawn this frame set down, under the set-down overlay's id and sort.</summary>
            public bool SetDownSorted;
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
        public int TryDraw(bool switchOn, IsoCharacterFigureRenderer figure) => TryDraw(switchOn, figure, default);

        /// <summary>
        /// <see cref="TryDraw(bool, IsoCharacterFigureRenderer)"/> at a station whose <paramref name="surface"/> says
        /// where a piece the clip sets down rests (<see cref="Place"/>) and how many rungs over her it sorts: a piece
        /// set down with <see cref="ClipPropSurface.SortRungs"/> is composited by an overlay of its own at her sort
        /// plus those rungs (the cloth on the counter in front of the keeper), and a piece in her hand always with her.
        /// </summary>
        public int TryDraw(bool switchOn, IsoCharacterFigureRenderer figure, in ClipPropSurface surface)
        {
            DrawnCount = 0;
            foreach (Piece p in _pieces) { p.Drawn = false; p.SetDownSorted = false; }
            if (switchOn && figure != null && figure.IsConfigured && figure.Visible && figure.SkinDef != null
                && !string.IsNullOrEmpty(figure.DrawnStateKey))
            {
                Resolve(figure.SkinDef, figure.DrawnStateKey);
                // One renderer for the place setting, including on turns with no clip props.
                if (surface.TryDrinkAt(figure.SkinDef, figure.DrawnStateKey, figure.DrawnFrame,
                                       out var vessel, out var drinkKey, out _))
                {
                    Piece drink = Ensure(vessel, figure);
                    if (drink != null && drink.Renderer.Mount(figure, drinkKey.Position, drinkKey.Rotation))
                    {
                        drink.Drawn = true;
                        drink.SetDownSorted = surface.SortRungs != 0;
                        DrawnCount++;
                    }
                }
                if (_hasTrack)
                {
                    int frame = figure.DrawnFrame;
                    for (int s = 0; s < ClipPropTrack.SlotsPerFrame; s++)
                    {
                        if (!_track.TryGetKey(frame, s, out ClipPropKey key)) continue;
                        bool setDown = key.Hand == ClipPropHand.Resting;
                        if (setDown && surface.SetDown == ClipPropSetDown.NoSurfaceInReach) continue;
                        Piece piece = Ensure(_track.Pieces[key.Piece], figure);
                        if (piece == null || piece.Drawn) continue;
                        Vector3 at = Place(key, _clipRestKnown[key.Piece], _clipRest[key.Piece],
                                           _clipReach[key.Piece], surface);
                        if (piece.Renderer.Mount(figure, at, key.Rotation))
                        {
                            piece.Drawn = true;
                            piece.SetDownSorted = setDown && surface.SortRungs != 0;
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
            SettleSetDownOverlay(figure, surface.SortRungs);
            return DrawnCount;
        }

        /// <summary>
        /// <b>Where one key's piece is drawn</b>, in the figure's frame. With the clip's own surface
        /// (<see cref="ClipPropSetDown.ClipsOwn"/>, or a piece the clip never sets down): the key's own point. At a
        /// seat whose table stands elsewhere (<see cref="ClipPropSetDown.AtSetDownPoint"/>): a set-down key rests at
        /// <see cref="ClipPropSurface.SetDownAt"/>, raised by <see cref="ClipPropSurface.RiseMetres"/>; a key in the
        /// hand is moved by the same shift, fading from all of it where the hand takes the piece off the clip's own
        /// set-down point (<paramref name="clipRest"/>) to none at the farthest the clip carries it from there
        /// (<paramref name="clipReach"/>: the lips), so the piece travels from the table to the hand and back with
        /// no jump, and drinks where the clip drinks. Pure; allocation-free.
        /// </summary>
        public static Vector3 Place(in ClipPropKey key, bool clipRestKnown, Vector3 clipRest, float clipReach,
                                    in ClipPropSurface surface)
        {
            if (surface.SetDown != ClipPropSetDown.AtSetDownPoint || !clipRestKnown) return key.Position;
            var shift = new Vector3(surface.SetDownAt.x - clipRest.x, surface.SetDownAt.y - clipRest.y, surface.RiseMetres);
            if (key.Hand == ClipPropHand.Resting)
                return new Vector3(surface.SetDownAt.x, surface.SetDownAt.y, key.Position.z + surface.RiseMetres);
            if (clipReach <= 0f) return key.Position;
            float w = 1f - Mathf.Clamp01(Vector3.Distance(key.Position, clipRest) / clipReach);
            return key.Position + shift * w;
        }

        /// <summary>
        /// The set-down pieces' own overlay: their pixels taken out of the figure's (an id of their own,
        /// <see cref="IsoFacetHeldPropRenderer.SetCompositeId"/>) and laid back at her sort plus
        /// <paramref name="rungs"/>, over the surface they rest on. With none this frame the overlay is hidden and its
        /// id given back; with no id to be had (the registry exhausted) they stay in her overlay, as before.
        /// </summary>
        private void SettleSetDownOverlay(IsoCharacterFigureRenderer figure, int rungs)
        {
            bool any = false;
            Bounds bounds = default;
            foreach (Piece p in _pieces)
            {
                if (!p.Drawn || !p.SetDownSorted) continue;
                Bounds b = p.Renderer.DrawnBounds;
                if (!any) bounds = b; else bounds.Encapsulate(b);
                any = true;
            }
            MeshRenderer hers = figure != null ? figure.AshoreOverlay : null;
            if (!any || hers == null || figure.SkinDef == null || !EnsureSetDownId())
            {
                HideSetDownOverlay();
                return;
            }
            foreach (Piece p in _pieces)
                if (p.Drawn && p.SetDownSorted) p.Renderer.SetCompositeId(_setDownId);

            EnsureSetDownOverlay();
            // The window: the pieces' drawn bounds and one art pixel round them, in the overlay's own space.
            float pad = 1f / Mathf.Max(1f, figure.SkinDef.PxPerMetre);
            Vector3 min = bounds.min - new Vector3(pad, pad, 0f), max = bounds.max + new Vector3(pad, pad, 0f);
            Transform t = _setDownChild;
            _setDownCorners[0] = t.InverseTransformPoint(new Vector3(min.x, min.y, t.position.z));
            _setDownCorners[1] = t.InverseTransformPoint(new Vector3(max.x, min.y, t.position.z));
            _setDownCorners[2] = t.InverseTransformPoint(new Vector3(max.x, max.y, t.position.z));
            _setDownCorners[3] = t.InverseTransformPoint(new Vector3(min.x, max.y, t.position.z));
            _setDownQuad.SetVertices(_setDownCorners);
            _setDownQuad.RecalculateBounds();

            // Her own uniforms (the dither origin, the depth shear the lamps read her faces' heights by), then
            // the pieces' id in place of hers: lit and dithered as she is, drawn at their own sort.
            hers.GetPropertyBlock(_setDownBlock);
            _setDownBlock.SetFloat(IsoFacetShaderIds.HullId, _setDownId / 255f);
            _setDownBlock.SetFloat(IsoFacetShaderIds.HullIdFore, 0f);
            _setDownBlock.SetFloat(IsoFacetShaderIds.HullIdForeSpan, 0f);
            _setDownRenderer.SetPropertyBlock(_setDownBlock);

            int layer = hers.sortingLayerID, order = hers.sortingOrder + rungs;
            if (_setDownGroup.sortingLayerID != layer) _setDownGroup.sortingLayerID = layer;
            if (_setDownGroup.sortingOrder != order) _setDownGroup.sortingOrder = order;
            if (_setDownRenderer.sortingLayerID != layer) _setDownRenderer.sortingLayerID = layer;
            if (_setDownRenderer.sortingOrder != order) _setDownRenderer.sortingOrder = order;
            if (!_setDownRenderer.enabled) _setDownRenderer.enabled = true;
        }

        /// <summary>The set-down overlay's renderer while it draws, else null. For tests and plates.</summary>
        public MeshRenderer SetDownOverlay =>
            _setDownRenderer != null && _setDownRenderer.enabled ? _setDownRenderer : null;

        private int _setDownId;
        private Transform _setDownChild;
        private MeshRenderer _setDownRenderer;
        private SortingGroup _setDownGroup;
        private Mesh _setDownQuad;
        private Material _setDownMaterial;
        private MaterialPropertyBlock _setDownBlock;
        private readonly Vector3[] _setDownCorners = new Vector3[4];

        private bool EnsureSetDownId()
        {
            if (_setDownId == 0) _setDownId = IsoFacetHullRegistry.RegisterFigure();
            return _setDownId != 0;
        }

        private void EnsureSetDownOverlay()
        {
            if (_setDownChild != null) return;
            var shader = Shader.Find("HiddenHarbours/IsoFacetOverlay");
            _setDownMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            _setDownQuad = new Mesh { name = "HHClipPropSetDownQuad", hideFlags = HideFlags.HideAndDontSave };
            _setDownQuad.SetVertices(_setDownCorners);
            _setDownQuad.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
            var go = new GameObject(_name + "SetDown") { hideFlags = HideFlags.DontSave };
            if (_home != null)
            {
                go.transform.SetParent(_home, false);
                go.layer = _home.gameObject.layer;
            }
            go.AddComponent<MeshFilter>().sharedMesh = _setDownQuad;
            _setDownRenderer = go.AddComponent<MeshRenderer>();
            _setDownRenderer.sharedMaterial = _setDownMaterial;
            _setDownRenderer.shadowCastingMode = ShadowCastingMode.Off;
            _setDownRenderer.receiveShadows = false;
            _setDownRenderer.lightProbeUsage = LightProbeUsage.Off;
            _setDownRenderer.enabled = false;
            _setDownGroup = go.AddComponent<SortingGroup>();
            _setDownBlock = new MaterialPropertyBlock();
            _setDownChild = go.transform;
        }

        private void HideSetDownOverlay()
        {
            if (_setDownRenderer != null && _setDownRenderer.enabled) _setDownRenderer.enabled = false;
            if (_setDownId != 0)
            {
                IsoFacetHullRegistry.UnregisterFigure(_setDownId);
                _setDownId = 0;
            }
        }

        private void DestroySetDownOverlay()
        {
            HideSetDownOverlay();
            if (_setDownChild != null) DestroyObject(_setDownChild.gameObject);
            if (_setDownQuad != null) DestroyObject(_setDownQuad);
            if (_setDownMaterial != null) DestroyObject(_setDownMaterial);
            _setDownChild = null;
            _setDownRenderer = null;
            _setDownGroup = null;
            _setDownQuad = null;
            _setDownMaterial = null;
        }

        private static void DestroyObject(Object o)
        {
            if (Application.isPlaying) Object.Destroy(o);
            else Object.DestroyImmediate(o);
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
            HideSetDownOverlay();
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
            DestroySetDownOverlay();
        }

        // Per piece of the track resolved: where the clip itself sets it down (its first set-down key) and the
        // farthest it carries it from there. Grown, never shrunk, so a clip change allocates only past the largest.
        private bool[] _clipRestKnown = new bool[ClipPropTrack.SlotsPerFrame];
        private Vector3[] _clipRest = new Vector3[ClipPropTrack.SlotsPerFrame];
        private float[] _clipReach = new float[ClipPropTrack.SlotsPerFrame];

        private void Resolve(CharacterSkinDef skin, string key)
        {
            // A clip key is the figure's own string reference while it holds a clip, so the lookup runs once per
            // clip change, not per frame.
            if (ReferenceEquals(skin, _skin) && ReferenceEquals(key, _clipKey)) return;
            _skin = skin;
            _clipKey = key;
            _hasTrack = skin.TryGetClipProps(key, out _track);
            if (_hasTrack) MeasureSetDowns(in _track);
        }

        private void MeasureSetDowns(in ClipPropTrack track)
        {
            int n = track.Pieces != null ? track.Pieces.Length : 0;
            if (_clipRest.Length < n)
            {
                _clipRestKnown = new bool[n];
                _clipRest = new Vector3[n];
                _clipReach = new float[n];
            }
            for (int i = 0; i < _clipRest.Length; i++) { _clipRestKnown[i] = false; _clipRest[i] = default; _clipReach[i] = 0f; }
            for (int f = 0; f < track.FrameCount; f++)
                for (int s = 0; s < ClipPropTrack.SlotsPerFrame; s++)
                    if (track.TryGetKey(f, s, out ClipPropKey k) && k.Hand == ClipPropHand.Resting && !_clipRestKnown[k.Piece])
                    {
                        _clipRestKnown[k.Piece] = true;
                        _clipRest[k.Piece] = k.Position;
                    }
            for (int f = 0; f < track.FrameCount; f++)
                for (int s = 0; s < ClipPropTrack.SlotsPerFrame; s++)
                    if (track.TryGetKey(f, s, out ClipPropKey k) && k.Hand != ClipPropHand.Resting && _clipRestKnown[k.Piece])
                        _clipReach[k.Piece] = Mathf.Max(_clipReach[k.Piece], Vector3.Distance(k.Position, _clipRest[k.Piece]));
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
            // A piece plots no line (a mug, a cloth): built whole, its reach the corner farthest from its grip. It is
            // painted by the holding figure's own painter (tavernProps.js: "every material is a ramp the rig's own
            // painter steps"), so it takes her light: her key and form term, folded as her material folds them.
            if (piece.Renderer.Configure(def, LightOf(skin), skin.PivotPx, skin.PxPerMetre, out string why))
                return piece;
            piece.Refused = true;
            Debug.LogWarning($"[{_name}] {why}: '{(def != null ? def.Id : "null")}' is not drawn.");
            return null;
        }

        /// <summary>The build a clip prop is drawn with on <paramref name="skin"/>: shaded by her light when her skin
        /// follows the v9 tone rule (every rig 9 to 12 figure), else by the piece's own. Pure.</summary>
        public static IsoFacetHeldPropMesh.Options LightOf(CharacterSkinDef skin) =>
            skin != null && skin.ToneRule == ToneRule.V9
                ? new IsoFacetHeldPropMesh.Options
                {
                    FigureLight = true,
                    FigureKeyScreen = skin.KeyScreen,
                    FigureForm = skin.Form,
                    FigureFormMid = skin.FormMid,
                }
                : new IsoFacetHeldPropMesh.Options();

        private void KeepReach(IsoCharacterFigureRenderer figure, float metres)
        {
            if (!ReferenceEquals(figure, _reachFigure) && _reachFigure != null)
                _reachFigure.SetHeldReachMetres(IsoCharacterFigureRenderer.HeldReachClipProps, 0f);
            _reachFigure = figure;
            if (figure != null) figure.SetHeldReachMetres(IsoCharacterFigureRenderer.HeldReachClipProps, metres);
        }
    }
}
