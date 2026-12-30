using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// One ashore figure's boot contacts in ground metres (x across, y north, z up).
    /// Travel uses the continuous root. The inverse transform uses the root the camera
    /// actually draws, so rounding a pixel cannot drag a planted boot with it.
    /// </summary>
    public sealed class WalkCycle
    {
        readonly CharacterSkinDef _skin;
        readonly bool _roll;
        bool _clipFeet;
        readonly Pose _restLeft, _restRight;
        readonly float _lift, _settleRate;
        public float StepMetres { get; }
        public bool Settling => _settling;

        Vector3 _previous;
        Quaternion _yaw;
        Pose _left, _right, _takeoff, _supportAtStop;
        bool _ready, _walking, _leftDown, _starting, _settling;
        float _phase;
        double _stopTime;

        public WalkCycle(CharacterSkinDef skin, RowingPoseSolver solver, Matrix4x4[] scratch)
        {
            if (!solver.IsUsable || !skin.TryGetClip(CharacterSkinStateMap.Idle, out var idle) ||
                !skin.TryGetClip(CharacterSkinStateMap.Walk, out var walk) || walk.FrameCount < 4 ||
                !idle.KeysWellFormed(skin.BoneCount) || !walk.KeysWellFormed(skin.BoneCount)) return;

            // Flat soles from standing, fore-aft separation at double support and
            // clearance at mid-swing from this build's walk. No shared adult stride.
            _skin = skin;
            _roll = skin.SourceRigRevision == "13.0";
            int l = solver.FootLeft, r = solver.FootRight;
            CharacterSkinPose.ComposeWorld(idle, 0, skin.Bones, scratch);
            _restLeft = new Pose(scratch[l].GetColumn(3), scratch[l].rotation);
            _restRight = new Pose(scratch[r].GetColumn(3), scratch[r].rotation);
            CharacterSkinPose.ComposeWorld(walk, 0, skin.Bones, scratch);
            StepMetres = walk.StepMetres > 0f ? walk.StepMetres : Mathf.Abs(scratch[l].m13 - scratch[r].m13);
            CharacterSkinPose.ComposeWorld(walk, walk.FrameCount / 4, skin.Bones, scratch);
            _lift = Mathf.Max(0f, scratch[r].m23 - _restRight.position.z);
            // Give each boot one authored key interval to settle.
            _settleRate = walk.FramesPerSecond > 0f ? walk.FramesPerSecond : CharacterSkinPose.FallbackFramesPerSecond;
        }

        public void Reset() => _ready = _walking = _settling = false;

        // The presenters opt in only for ordinary locomotion. Driven clips,
        // work beats, dance and aboard poses retain their own frame authority.
        public bool Advance(string state, int frames, Vector2 ground, Quaternion yaw, double now, ref int frame)
        {
            if (string.IsNullOrEmpty(state)) { Reset(); return false; }
            bool walk = FootPlants.IsStepClip(state) && (!FootPlants.IsRun(state) ||
                        state is "chaseRun" or "chaseFlee") && state != "walk_helm" && state != "walk_oars";
            _clipFeet = _roll && walk;
            bool idle = state == "idle" || state == "twoHandIdle" || state == "carryCrateIdle" ||
                        state == "carryBucketIdle" || state == "carryParcelIdle" ||
                        (state.StartsWith("idle_", System.StringComparison.Ordinal)
                         && state != "idle_helm" && state != "idle_oars");
            if ((!walk && !idle) || StepMetres <= 0f || frames < 2)
            {
                Reset();
                return false;
            }

            float step = StepMetres;
            if (_clipFeet && _skin.TryGetClip(state, out var clip) && clip.StepMetres > 0f)
                step = clip.StepMetres;
            Vector3 root = ground;
            float distance = Vector3.Distance(root, _previous);
            if (!_ready || distance >= step)
            {
                // A spawn or discontinuity has no reachable old footprint.
                _left = At(root, yaw, _restLeft);
                _right = At(root, yaw, _restRight);
                _ready = true;
                _walking = _settling = false;
                _leftDown = true;
                _yaw = yaw;
                distance = 0f;
            }
            _previous = root;
            bool turned = _yaw != yaw;
            _yaw = yaw;

            // A slow start can precede the sprite's smoothed walk threshold.
            if (walk || distance > 0f)
            {
                if (!_walking)
                {
                    _walking = _starting = true;
                    _settling = false;
                    _takeoff = _leftDown ? _right : _left;
                    _phase = 0.5f; // first support starts under the hips
                }
                _phase += distance / step;
                Vector3 ahead = yaw * Vector3.up * (state == "crewCarryBack" ? -step : step);
                // On a hairpin the old footprint can end up a whole step
                // behind us. Hand off early rather than stretching the hip.
                Pose support = _leftDown ? _left : _right;
                if (_phase < 1f && Vector3.Dot(root - support.position, ahead) >
                    step * step * 0.5f)
                    _phase = 1f;
                if (_phase >= 1f)
                {
                    _phase -= 1f;
                    // Rewind the overshoot to the contact itself. The new support
                    // remains in this position and orientation through any turn.
                    _takeoff = _leftDown ? _left : _right;
                    SetSwing(Landing(root + ahead * (0.5f - _phase), yaw));
                    _leftDown = !_leftDown;
                    _starting = false;
                }
                float t = _starting ? 2f * _phase - 1f : _phase;
                SetSwing(Swing(_takeoff, Landing(root + ahead * (1.5f - _phase), yaw), t,
                               _starting ? _lift * 0.5f : _lift));
                if (walk)
                    frame = Mathf.Min(frames - 1, (int)(((_leftDown ? 0f : 1f) + _phase) * frames * 0.5f));
                return true;
            }

            if (_walking || (turned && !_settling))
            {
                _walking = false;
                _settling = true;
                _stopTime = now;
                _supportAtStop = _leftDown ? _left : _right;
                _takeoff = _leftDown ? _right : _left;
            }
            if (!_settling) return false;

            // Finish the airborne step first. Only then may the supporting
            // boot lift to close the stance. The same rule handles an idle pivot.
            float elapsed = Mathf.Max(0f, (float)(now - _stopTime) * _settleRate);
            Pose l = At(root, yaw, _restLeft), r = At(root, yaw, _restRight);
            if (elapsed < 1f)
                SetSwing(Swing(_takeoff, _leftDown ? r : l, elapsed, _lift * 0.5f));
            else
            {
                if (_leftDown) _right = r;
                else _left = l;
                if (elapsed < 2f)
                {
                    if (_leftDown) _left = Swing(_supportAtStop, l, elapsed - 1f, _lift * 0.5f);
                    else _right = Swing(_supportAtStop, r, elapsed - 1f, _lift * 0.5f);
                }
                else
                {
                    _left = l;
                    _right = r;
                    _settling = false;
                }
            }
            return _settling;
        }

        static Pose At(Vector3 root, Quaternion yaw, Pose local) =>
            new Pose(root + yaw * local.position, yaw * local.rotation);

        Pose Landing(Vector3 centre, Quaternion yaw)
        {
            Pose boot = _leftDown ? _restRight : _restLeft;
            boot.position.y = 0f;
            return At(centre, yaw, boot);
        }

        void SetSwing(Pose boot)
        {
            if (_leftDown) _right = boot;
            else _left = boot;
        }

        static Pose Swing(Pose from, Pose to, float t, float lift)
        {
            float u = Mathf.SmoothStep(0f, 1f, t);
            Vector3 p = Vector3.Lerp(from.position, to.position, u);
            p.z += 4f * t * (1f - t) * lift;
            return new Pose(p, Quaternion.Slerp(from.rotation, to.rotation, u));
        }

        public void Solve(RowingPoseSolver solver, Matrix4x4[] world, Vector2 drawn)
        {
            Quaternion inverse = Quaternion.Inverse(_yaw);
            Pose l = _left, r = _right;
            if (_clipFeet)
            {
                l = Roll(l, _restLeft, world[solver.FootLeft], _leftDown);
                r = Roll(r, _restRight, world[solver.FootRight], !_leftDown);
            }
            solver.PlaceBoot(world, true, inverse * (l.position - (Vector3)drawn), inverse * l.rotation);
            solver.PlaceBoot(world, false, inverse * (r.position - (Vector3)drawn), inverse * r.rotation);
        }

        // Keep the footprint in world space, even while turning over the planted leg.
        // The ankle rolls about the heel or toe. Eliminating the pivot length from
        // the rotated ankle gives travel = (old height + new height) * tan(pitch/2).
        static Pose Roll(Pose print, Pose rest, Matrix4x4 clip, bool support)
        {
            print.rotation = print.rotation * Quaternion.Inverse(rest.rotation) * clip.rotation;
            print.position.z = clip.m23;
            if (support)
            {
                Vector3 sole = print.rotation * Vector3.up;
                float travel = -(rest.position.z + clip.m23) * sole.z / (1f + clip.m22);
                sole.z = 0f;
                print.position += sole.normalized * travel;
            }
            return print;
        }
    }
}
