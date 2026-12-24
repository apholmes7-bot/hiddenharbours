using System.Linq;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Art
{
    // Use the mesh's own projection for lens height and heading. SceneLight supplies the night gate.
    [DefaultExecutionOrder(200)]
    public sealed class RoadLamps : MonoBehaviour, IHeadlampStatus
    {
        Transform _pose;
        IRoadLightSwitch _power;
        IRoadEngine _engine;
        Vector3[] _sockets;
        SceneLight[] _lights;
        static readonly int Tint = Shader.PropertyToID("_DayNightTint");
        SceneLight _head;

        public bool HeadlampsLit
        {
            get
            {
                if (_head == null || !_head.isActiveAndEnabled) return false;
                float luma = LightMath.Luminance(Shader.GetGlobalColor(Tint));
                return _head.NightGateNow(luma, luma >= BoatLampGlowSystem.CycleActiveLuminance) > 0f;
            }
        }

        public void Clear()
        {
            if (_lights == null) return;
            foreach (var light in _lights)
                if (light != null)
                {
                    light.gameObject.SetActive(false);
                    if (Application.isPlaying) Destroy(light.gameObject);
                    else DestroyImmediate(light.gameObject);
                }
            _head = null;
            _lights = null;
            _sockets = null;
        }

        public void Fit(Transform pose, VehicleMeshDef def)
        {
            Clear();
            // Older trailer meshes omit the lens arrays entirely.
            var heads = def.HeadLenses ?? System.Array.Empty<Vector3>();
            var tails = def.TailLenses ?? System.Array.Empty<Vector3>();
            if (heads.Length == 0 && tails.Length == 0) return;
            _power = transform.parent.GetComponent<IRoadLightSwitch>();
            _engine = transform.parent.GetComponent<IRoadEngine>();
            _pose = pose;
            // Overlapping pools multiply. Keep every lens visible, but share a
            // throw per side (or one on the centreline for a single headlamp).
            var beams = heads.GroupBy(p => System.Math.Sign(p.x))
                .Select(side => side.Aggregate((a, b) => a + b) / side.Count());
            _sockets = heads.Concat(beams).Concat(tails).ToArray();
            int firstTail = _sockets.Length - tails.Length;
            _lights = new SceneLight[_sockets.Length];
            for (int i = 0; i < _lights.Length; i++)
            {
                bool head = i < firstTail;
                bool beam = head && i >= heads.Length;
                var lamp = new GameObject(beam ? "Road pool" : head ? "Headlamp" : "Tail lamp");
                lamp.transform.SetParent(transform, false);
                var light = lamp.AddComponent<SceneLight>();
                light.FlickerAmount = 0;
                light.Staggers = false;
                light.CastsShadows = false;
                light.Color = head ? def.HeadlightColour : Color.red;
                light.Shape = beam ? SceneLight.LightShape.Cone : SceneLight.LightShape.Radial;
                light.DrawsBloom = !beam;
                light.Range = head ? def.LensGlowMetres : Mathf.Min(def.TailGlowRange, def.LensGlowMetres);
                light.EdgeSoftness = 1;
                if (!beam)
                {
                    var glass = GlassLook.Current;
                    var lens = glass.NavLens;
                    lens.Bands = 0;
                    light.SetGlass(lens, !head, glass.PixelsPerMetre);
                }
                light.Intensity = beam ? def.RoadPoolIntensity : head ? def.HeadlightIntensity : def.TailIntensity;
                light.ReachMetres = beam ? def.HeadlightRange : head ? 0 : def.TailPoolMetres;
                if (beam)
                {
                    light.ConeHalfAngle = def.HeadlightHalfAngle;
                    light.SetThrow(0, def.ThrowFullMetres);
                }
                if (!head) light.PoolMaxGain = def.TailPoolGain;
                if (i == 0 && heads.Length > 0) _head = light;
                _lights[i] = light;
            }
            LateUpdate();
        }

        void LateUpdate()
        {
            if (_lights == null || _pose == null) return;
            bool on = _engine != null ? _engine.Running : _power != null && _power.RunningLights;
            for (int i = 0; i < _lights.Length; i++)
            {
                if (_lights[i].gameObject.activeSelf != on) _lights[i].gameObject.SetActive(on);
                if (!on) continue;
                var lens = _sockets[i];
                // Project the lamp and its foot separately. Only the lens rises
                // above the road, even on a pitched or rolled body.
                var foot = _pose.TransformPoint(new Vector3(lens.x, lens.y, 0));
                var light = _lights[i];
                light.LampHeightMeters = lens.z;
                light.BloomLiftMetres = _pose.TransformPoint(lens).y - foot.y;
                light.transform.SetPositionAndRotation(foot, transform.parent.rotation);
            }
        }
    }
}
