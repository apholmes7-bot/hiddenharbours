using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    /// <summary>A track's mounds as they are seen and ridden over, and the shade under the machine that has left one.</summary>
    public sealed class TrackMoundView : MonoBehaviour
    {
        private Sprite[] _made;
        private Sprite _round;
        private SpriteRenderer _shade;
        private DirtMounds _mounds;
        private DirtLoopDef _loop;
        private DirtTrack _track;

        public static TrackMoundView PutUp(DirtLoopDef loop, DirtTrack track, Transform under)
        {
            var view = new GameObject("TrackMounds").AddComponent<TrackMoundView>();
            view.transform.SetParent(under, false);
            view._loop = loop;
            view._mounds = new DirtMounds(track, loop.Mounds);
            view._made = new Sprite[loop.Mounds.Length];
            for (int i = 0; i < loop.Mounds.Length; i++)
            {
                view._made[i] = TrackPictures.Mound(track, view._mounds, in loop.Mounds[i], loop.MoundTones, out Vector2 place);
                // Ground like the rest of it: what rolls over leaves its marks on top.
                view.Draw("Mound", view._made[i], GroundPrintSettings.Current.SortingOrder - 1).transform.position = place;
            }
            view._round = TrackPictures.Shade(loop.ShadeMetres);
            view._shade = view.Draw("JumpShade", view._round, SortingBands.ContactShade);
            view._shade.enabled = false;
            MoundGround.Set(view._mounds);
            view._track = track;
            GroundZoneSources.Register(track);
            return view;
        }

        private SpriteRenderer Draw(string called, Sprite picture, int order)
        {
            var drawn = new GameObject(called).AddComponent<SpriteRenderer>();
            drawn.transform.SetParent(transform, false);
            drawn.sprite = picture;
            if (_loop.StakeMaterial != null) drawn.sharedMaterial = _loop.StakeMaterial;
            drawn.sortingOrder = order;
            return drawn;
        }

        /// <summary>Under a machine in the air the shade stays on the ground, smaller and fainter the higher she is.</summary>
        public void Follow(VehicleController machine)
        {
            bool shown = machine != null && machine.InAir;
            if (_shade.enabled != shown) _shade.enabled = shown;
            if (!shown) return;
            float air = Mathf.Max(0f, machine.HeightMetres - machine.MoundMetres);
            float left = 1f / (1f + air * _loop.ShadeShrinkPerMetre);
            _shade.transform.position = machine.transform.position + Vector3.up * (machine.MoundMetres * TrackPictures.RisePerMetre);
            _shade.transform.localScale = new Vector3(left, left, 1f);
            Color c = _loop.ShadeTint;
            c.a *= left;
            _shade.color = c;
        }

        private void OnDestroy()
        {
            MoundGround.Clear(_mounds);
            if (_track != null) GroundZoneSources.Unregister(_track);
            if (_made != null) foreach (Sprite made in _made) TrackPictures.Drop(made);
            TrackPictures.Drop(_round);
        }
    }
}
