using System.Linq;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Art
{
    // Use the mesh's own projection for lens height and heading. SceneLight supplies the night gate.
    [DefaultExecutionOrder(200)]
    public sealed class RoadLamps : MonoBehaviour
    {
        Transform _pose;
        IRoadLightSwitch _power;
        IRoadEngine _engine;
        VehicleMeshDef _def;
        Vector3[] _beamOrigins;
        SceneLight[] _lights;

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
            _lights = null;
        }

        public void Fit(Transform pose, VehicleMeshDef def)
        {
            Clear();
            _power = transform.parent.GetComponent<IRoadLightSwitch>();
            _engine = transform.parent.GetComponent<IRoadEngine>();
            _pose = pose;
            _def = def;
            // Overlapping pools multiply. Keep every lens visible, but share a
            // throw per side (or one on the centreline for a single headlamp).
            _beamOrigins = def.HeadLenses.GroupBy(p => System.Math.Sign(p.x))
                .Select(side => side.Aggregate((a, b) => a + b) / side.Count()).ToArray();
            int heads = def.HeadLenses.Length;
            int firstTail = heads + _beamOrigins.Length;
            _lights = new SceneLight[firstTail + def.TailLenses.Length];
            for (int i = 0; i < _lights.Length; i++)
            {
                bool head = i < firstTail;
                bool beam = head && i >= heads;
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
                _lights[i] = light;
            }
            LateUpdate();
        }

        void LateUpdate()
        {
            if (_lights == null || _pose == null) return;
            bool on = _engine != null ? _engine.Running : _power != null && _power.RunningLights;
            int heads = _def.HeadLenses.Length;
            for (int i = 0; i < _lights.Length; i++)
            {
                if (_lights[i].gameObject.activeSelf != on) _lights[i].gameObject.SetActive(on);
                if (!on) continue;
                int beam = i - heads;
                var lens = beam < 0 ? _def.HeadLenses[i] :
                    beam < _beamOrigins.Length ? _beamOrigins[beam] : _def.TailLenses[beam - _beamOrigins.Length];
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
