using System;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>Seasonal surfaces follow each shell, including the existing see-through rule.</summary>
    [DefaultExecutionOrder(500)]
    public sealed class NmcOutskirtsView : MonoBehaviour
    {
        [Serializable] public struct Fitting
        {
            public string Id, Colour;
            public Vector2 Lens;
            public float Height, Width, Reach, Strength, Limit;
        }

        [Serializable] public class Face
        {
            public SpriteRenderer Surface;
            public Sprite Snow, Trim, Glass, Sign, Chains, Bulbs, Roof, Closed, ClosedSnow;
            public Sprite[] Water;
            public float RippleSeconds;
            public Fitting[] Lamps;
            Sprite _open;
            SpriteRenderer _snow, _trim, _night, _sign, _chains, _bulbs, _roof, _water;
            GameObject _waterLight;

            SpriteRenderer Layer(Sprite sprite, bool lit)
            {
                if (!sprite) return null;
                var child = new GameObject("Decal " + sprite.name);
                child.transform.SetParent(Surface.transform, false);
                var r = child.AddComponent<SpriteRenderer>();
                r.sprite = sprite;
                r.sharedMaterial = Surface.sharedMaterial;
                r.sortingOrder = lit ? SceneLight.MaxSortingOrder : Surface.sortingOrder + 1;
                r.enabled = false;
                if (lit) LitSignSchedule.PinGlowDepth(child.transform, Camera.main);
                return r;
            }

            public void Build()
            {
                _open = Surface.sprite;
                _snow = Layer(Snow ? Snow : ClosedSnow, false);
                _trim = Layer(Trim, false);
                _night = Layer(Glass, true);
                _sign = Layer(Sign, true);
                _chains = Layer(Chains, true);
                _bulbs = Layer(Bulbs, true);
                _roof = Layer(Roof, false);
                if (Closed)
                {
                    _water = Layer(Water[0], false);
                    // The first emitter on the pool row sits under the cover. The other three light the building.
                    _waterLight = Surface.transform.Find("lamp_0").gameObject;
                }
                if (Lamps == null) return;
                foreach (var f in Lamps)
                {
                    var fitting = new GameObject(f.Id);
                    fitting.transform.SetParent(Surface.transform, false);
                    float lift = f.Height * IsoGround.HeightScale;
                    fitting.transform.localPosition = f.Lens - new Vector2(0, lift);
                    var l = fitting.AddComponent<SceneLight>();
                    l.Shape = SceneLight.LightShape.Radial;
                    l.CastsShadows = false;
                    l.LampHeightMeters = f.Height;
                    l.BloomLiftMetres = lift;
                    l.Range = LightPresets.BloomForFitting(f.Width);
                    l.ReachMetres = f.Reach;
                    l.Intensity = f.Strength;
                    l.PoolMaxGain = f.Limit;
                    if (ColorUtility.TryParseHtmlString(f.Colour, out Color colour)) l.Color = colour;
                }
            }

            static void Show(SpriteRenderer r, bool show, int order)
            {
                if (!r) return;
                if (r.enabled != show) r.enabled = show;
                if (show && r.sortingOrder != order) r.sortingOrder = order;
            }

            public void Paint(bool snow, bool festive, bool night, IGameClock clock)
            {
                bool show = Surface.enabled;
                int order = Surface.sortingOrder + 1;
                bool closed = Closed && (clock.Season == Season.HardWinter || snow);
                if (Closed)
                {
                    var day = closed ? Closed : _open;
                    if (Surface.sprite != day)
                    {
                        Surface.sprite = day;
                        _waterLight.SetActive(!closed);
                    }
                    Show(_water, show && !closed && !night, order);
                    if (_water.enabled)
                    {
                        int index = (int)((clock.TotalSeconds / RippleSeconds) % Water.Length);
                        if (_water.sprite != Water[index]) _water.sprite = Water[index];
                    }
                }
                Show(_roof, show, order);
                Show(_snow, show && snow, order);
                Show(_trim, show && festive, order + 1);
                bool lit = show && night && !closed;
                Show(_night, lit, SceneLight.MaxSortingOrder);
                Show(_sign, lit, SceneLight.MaxSortingOrder);
                Show(_chains, lit && festive, SceneLight.MaxSortingOrder);
                Show(_bulbs, lit && festive, SceneLight.MaxSortingOrder);
            }
        }

        public Face[] Faces;
        public GameObject[] Winter, Bare;
        bool? _snow;

        void Awake()
        {
            foreach (var face in Faces) face.Build();
        }

        void LateUpdate()
        {
            var clock = GameServices.Clock;
            if (clock == null) return;
            bool snow = FoliageSnowBridge.SnowOnGround;
            if (_snow != snow)
            {
                _snow = snow;
                foreach (var piece in Winter) piece.SetActive(snow);
                foreach (var piece in Bare) piece.SetActive(!snow);
            }
            bool night = WatchFaceState.NightAt(clock.HourOfDay);
            bool festive = GameServices.Festive;
            foreach (var face in Faces) face.Paint(snow, festive, night, clock);
        }
    }
}
