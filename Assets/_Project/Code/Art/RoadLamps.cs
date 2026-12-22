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
            _pose = pose;
            _def = def;
            _lights = new SceneLight[def.HeadLenses.Length + def.TailLenses.Length];
            for (int i = 0; i < _lights.Length; i++)
            {
                bool head = i < def.HeadLenses.Length;
                var lamp = new GameObject(head ? "Headlamp" : "Tail lamp");
                lamp.transform.SetParent(transform, false);
                var light = lamp.AddComponent<SceneLight>();
                light.Shape = head ? SceneLight.LightShape.Cone : SceneLight.LightShape.Radial;
                light.Color = head ? Color.white : Color.red;
                light.Intensity = head ? def.HeadlightIntensity : def.TailIntensity;
                light.FlickerAmount = 0;
                light.Staggers = false;
                light.Range = head ? def.HeadlightRange : def.TailGlowRange;
                light.ReachMetres = light.Range;
                light.ConeHalfAngle = def.HeadlightHalfAngle;
                _lights[i] = light;
            }
            LateUpdate();
        }

        void LateUpdate()
        {
            if (_lights == null || _pose == null) return;
            for (int i = 0; i < _lights.Length; i++)
            {
                bool on = _power != null && _power.RunningLights;
                if (_lights[i].gameObject.activeSelf != on) _lights[i].gameObject.SetActive(on);
                if (!on) continue;
                int tail = i - _def.HeadLenses.Length;
                var lens = tail < 0 ? _def.HeadLenses[i] : _def.TailLenses[tail];
                _lights[i].transform.SetPositionAndRotation(_pose.TransformPoint(lens), transform.parent.rotation);
            }
        }
    }
}
