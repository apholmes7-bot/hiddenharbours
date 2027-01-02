using System.Collections.Generic;
using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Boats
{
    /// <summary>The coils: the one in a thrower's hand, and those lying by her fittings once their lines were let
    /// go. Pictures only.</summary>
    public partial class BoatMooring
    {
        private sealed class DeckCoil
        {
            public IMooringCleat By;
            public SpriteRenderer Picture;
        }

        private readonly List<DeckCoil> _coils = new List<DeckCoil>(2);
        private SpriteRenderer _heldCoil;

        private SpriteRenderer NewCoil(string name, float scale)
        {
            DockLineArtDef art = DockLineArtDef.Shipped;
            if (art == null || art.Coil == null || art.Coil.Length == 0 || art.Coil[0] == null) return null;
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localScale = new Vector3(scale, scale, 1f);
            var picture = go.AddComponent<SpriteRenderer>();
            picture.sprite = art.Coil[0];
            picture.sortingOrder = _rope != null ? _rope.sortingOrder : 0;
            HullSorting.EscapeTheBoat(go, SortingBands.AboveDecor);
            return picture;
        }

        private void ShowHeldCoil(Vector2 at)
        {
            if (_heldCoil == null) _heldCoil = NewCoil("CoilInHand", DockLineArtDef.Shipped != null ? DockLineArtDef.Shipped.InHandScale : 1f);
            if (_heldCoil == null) return;
            _heldCoil.transform.SetPositionAndRotation(new Vector3(at.x, at.y, transform.position.z), Quaternion.identity);
            _heldCoil.enabled = true;
        }

        private void HideHeldCoil()
        {
            if (_heldCoil != null) _heldCoil.enabled = false;
        }

        /// <summary>Lay the line that was on this fitting down beside it, coiled.</summary>
        public void LayCoil(IMooringCleat by)
        {
            if (by == null || CoilBy(by) >= 0) return;
            SpriteRenderer picture = NewCoil("CoilOnDeck", DockLineArtDef.Shipped != null ? DockLineArtDef.Shipped.OnDeckScale : 1f);
            if (picture == null) return;
            _coils.Add(new DeckCoil { By = by, Picture = picture });
            PlaceCoils();
        }

        /// <summary>He has taken the coil by this fitting in his hand.</summary>
        public void TakeCoil(IMooringCleat by)
        {
            int i = by != null ? CoilBy(by) : -1;
            if (i < 0) return;
            if (_coils[i].Picture != null) Destroy(_coils[i].Picture.gameObject);
            _coils.RemoveAt(i);
        }

        private void ClearCoils()
        {
            for (int i = 0; i < _coils.Count; i++) if (_coils[i].Picture != null) Destroy(_coils[i].Picture.gameObject);
            _coils.Clear();
        }

        private int CoilBy(IMooringCleat by)
        {
            for (int i = 0; i < _coils.Count; i++) if (_coils[i].By.Id == by.Id) return i;
            return -1;
        }

        private void PlaceCoils()
        {
            for (int i = 0; i < _coils.Count; i++)
            {
                DeckCoil c = _coils[i];
                if (c.Picture == null) continue;
                // On her boards, not out over the rail: towards the picture of her middle.
                Vector2 middle = _madeFastVisual != null ? _madeFastVisual.position : transform.position;
                Vector2 at = Vector2.MoveTowards(PicturedFitting(c.By), middle,
                                                 DockLineArtDef.Shipped != null ? DockLineArtDef.Shipped.InFromFittingMetres : 0f);
                c.Picture.transform.SetPositionAndRotation(new Vector3(at.x, at.y, transform.position.z), Quaternion.identity);
            }
        }
    }
}
