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
            _lights = new SceneLight[def.HeadLenses.Length * 2 + def.TailLenses.Length];
            for (int i = 0; i < _lights.Length; i++)
            {
                int heads = def.HeadLenses.Length;
                bool beam = i >= heads && i < heads * 2;
                bool head = i < heads * 2;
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
                int tail = i - 2 * heads;
                var lens = tail < 0 ? _def.HeadLenses[i % heads] : _def.TailLenses[tail];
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
