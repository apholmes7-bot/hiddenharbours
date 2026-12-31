using System;
using System.Collections.Generic;
using HiddenHarbours.Core;
using Unity.Profiling;
using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// Once a frame, after everybody has moved and sorted: tells the plant shaders who is near and which way they
    /// came (PlantGive.hlsl), and has each field draw the few plants somebody stands in in two parts. With
    /// nobody near a plant it costs a short loop.
    /// </summary>
    [DefaultExecutionOrder(1200)]
    public sealed class PlantGiveRunner : MonoBehaviour
    {
        static readonly int MoverId = Shader.PropertyToID("_PlantMover"), BodyId = Shader.PropertyToID("_PlantMoverBody");
        static readonly int SplitId = Shader.PropertyToID("_PlantMoverSplit"), WayId = Shader.PropertyToID("_PlantWay");
        static readonly int TrodId = Shader.PropertyToID("_PlantTrod"), ClockId = Shader.PropertyToID("_PlantGiveClock");
        static readonly int LookId = Shader.PropertyToID("_PlantGiveLook");
        static readonly Vector4 Nobody = new Vector4(0f, 0f, -1f, 0f);

        readonly Vector4[] _mover = new Vector4[PlantGiveMath.MaxMovers], _body = new Vector4[PlantGiveMath.MaxMovers];
        readonly Vector4[] _split = new Vector4[PlantGiveMath.MaxMovers];
        readonly Vector4[] _way = new Vector4[PlantGiveMath.MaxMovers * PlantGiveMath.WayPoints];
        readonly Vector4[] _trod = new Vector4[PlantGiveMath.MaxMovers * PlantGiveMath.WayPoints];
        readonly List<PlantMover> _near = new List<PlantMover>();
        float _now;
        bool _published;

        static readonly Comparison<PlantMover> ByRank = (a, b) => a.Rank.CompareTo(b.Rank);

        /// <summary>For the before-and-after pictures: off draws every plant whole, as it was.</summary>
        public static bool Off { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            PlantMover.Active.RemoveAll(m => m == null);
            Off = false;
            var host = new GameObject("PlantGiveRunner") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(host);
            host.AddComponent<PlantGiveRunner>();
        }

        void OnEnable() => Clear();
        void OnDisable() => Clear();

        void Clear()
        {
            _near.Clear();
            for (int i = 0; i < _mover.Length; i++) _mover[i] = Nobody;
            Publish(null);
            _published = false;
        }

        static readonly ProfilerMarker Work = new ProfilerMarker(ProfilerCategory.Scripts, "PlantGive");

        void LateUpdate() { using (Work.Auto()) Run(); }

        void Run()
        {
            PlantGiveDef give = null;
            foreach (var field in PlantField.Fields) if (field.Give != null) { give = field.Give; break; }
            Camera camera = give != null && !Off ? Camera.main : null;
            if (camera == null)
            {
                if (_published) { Clear(); foreach (var field in PlantField.Fields) field.StandAround(_near, _now, 0f); }
                return;
            }
            float dt = AmbientGlobals.GameHeld ? 0f : Time.deltaTime;
            _now += dt;
            Gather(give, camera.transform.position, dt);
            for (int i = 0; i < PlantGiveMath.MaxMovers; i++)
            {
                if (i >= _near.Count) { _mover[i] = Nobody; continue; }
                PlantMover m = _near[i];
                PlantBody b = m.Body;
                _mover[i] = new Vector4(b.Foot.x, b.Foot.y, m.WayRadius, b.SortY);
                _body[i] = new Vector4(b.Nose.x, b.Nose.y, b.HalfWidth, b.HalfLength);
                _split[i] = new Vector4(b.HalfPicture, b.Near, b.Cover, m.IsMachine ? give.MachinePressSeconds : give.PersonPressSeconds);
                m.WriteWay(_way, _trod, i * PlantGiveMath.WayPoints);
            }
            Publish(give);
            _published = true;
            foreach (var field in PlantField.Fields) field.StandAround(_near, _now, dt);
        }

        void Gather(PlantGiveDef give, Vector2 eye, float dt)
        {
            _near.Clear();
            foreach (var m in PlantMover.Active)
            {
                Vector2 at = m.transform.position;
                if (!m.Shown || (at - eye).sqrMagnitude > give.WorkRadius * give.WorkRadius) { m.Forget(); continue; }
                m.Track(_now, dt, give);
                m.Riding = false;
                m.Rank = m.IsPlayer ? -1f : (at - eye).sqrMagnitude;
                _near.Add(m);
            }
            // Whoever sits on a machine is drawn one rung over her, on her: she is what the plants meet.
            foreach (var rider in _near)
            {
                if (rider.IsMachine) continue;
                foreach (var machine in _near)
                {
                    if (!machine.IsMachine || rider.Order != machine.Order + SortingBands.HullYieldRungs) continue;
                    Vector2 d = (Vector2)rider.transform.position - machine.Body.Foot;
                    if (d.sqrMagnitude > 1.7f * 1.7f) continue;
                    rider.Riding = true;
                    if (rider.IsPlayer) machine.Rank = -1f;
                    break;
                }
            }
            for (int i = _near.Count - 1; i >= 0; i--)
                if (_near[i].Riding || OccupantSorting.TryOrderFor(_near[i].transform, out _)) _near.RemoveAt(i);
            _near.Sort(ByRank);
            if (_near.Count > PlantGiveMath.MaxMovers) _near.RemoveRange(PlantGiveMath.MaxMovers, _near.Count - PlantGiveMath.MaxMovers);
        }

        void Publish(PlantGiveDef give)
        {
            Shader.SetGlobalVectorArray(MoverId, _mover);
            Shader.SetGlobalVector(LookId, new Vector4(give == null ? 0f : give.RaggedEdge * PlantGiveMath.HeightUp, _near.Count, 0f, 0f));
            if (give == null) return;
            Shader.SetGlobalVectorArray(BodyId, _body);
            Shader.SetGlobalVectorArray(SplitId, _split);
            Shader.SetGlobalVectorArray(WayId, _way);
            Shader.SetGlobalVectorArray(TrodId, _trod);
            Shader.SetGlobalVector(ClockId, new Vector4(_now, give.Reach, give.ReachAtSpeed, give.Parting));
        }
    }
}
