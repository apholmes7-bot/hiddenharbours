using System;
using UnityEngine;
using UnityEngine.InputSystem;
using HiddenHarbours.Core;

namespace HiddenHarbours.Player
{
    /// <summary>
    /// What the driver holds, on either device: the keys exactly as <see cref="KeyboardDriveInputSource"/>
    /// reads them, and the pad's Drive actions. The right trigger goes and the left one stops her, then backs
    /// her up; both are read by how far they are pulled. A key held wins over a pad at rest and the reverse.
    /// </summary>
    public sealed class DeviceDriveInputSource : IDriveInputSource
    {
        public const string GoAction = "PadGo";
        public const string StopAction = "PadBrakeAndReverse";
        public const string SteerAction = "PadSteer";
        public const string ForksUpAction = "PadForksUp";
        public const string ForksDownAction = "PadForksDown";

        private readonly KeyboardDriveInputSource _keys = new KeyboardDriveInputSource();
        private readonly Func<float> _speed;
        private readonly InputAction _go, _stop, _steer, _up, _down;

        /// <param name="speed">Her speed now, metres per second, ahead positive.</param>
        public DeviceDriveInputSource(Func<float> speed)
        {
            _speed = speed;
            InputActionMap map = InputBindings.Map(InputBindings.DriveMap);
            _go = InputBindings.Action(map, GoAction);
            _stop = InputBindings.Action(map, StopAction);
            _steer = InputBindings.Action(map, SteerAction);
            _up = InputBindings.Action(map, ForksUpAction);
            _down = InputBindings.Action(map, ForksDownAction);
        }

        public DriveDemand Read()
        {
            DriveDemand keys = _keys.Read();
            if (_go == null || _stop == null || _steer == null) return keys;

            GameConfig config = GameServices.Config;
            float lift = (_up != null && _up.IsPressed() ? 1f : 0f) - (_down != null && _down.IsPressed() ? 1f : 0f);
            DriveDemand pad = MapPad(_go.ReadValue<float>(), _stop.ReadValue<float>(), _steer.ReadValue<Vector2>().x,
                                     lift, _speed != null ? _speed() : 0f,
                                     config != null ? config.PadFirmBrakePull : GameConfig.DefaultPadFirmBrakePull,
                                     config != null ? config.PadReverseBelowSpeed : GameConfig.DefaultPadReverseBelowSpeed);
            return Together(keys, pad);
        }

        /// <summary>The pad's demand. Rolling ahead, a light pull on the left trigger eases her against the
        /// engine and a firm one is the brake; once she is all but stopped the same trigger backs her up. Left
        /// is +1, the machine's own sense.</summary>
        public static DriveDemand MapPad(float go, float stop, float steerRight, float lift, float speed,
                                         float firmPull, float reverseBelowSpeed)
        {
            bool brake = stop >= firmPull && speed > reverseBelowSpeed;
            float throttle = brake ? 0f : Mathf.Clamp(go - stop, -1f, 1f);
            return new DriveDemand(throttle, -steerRight, brake, lift);
        }

        /// <summary>Each control from whichever hand is on it: the harder push, and either brake.</summary>
        public static DriveDemand Together(in DriveDemand keys, in DriveDemand pad)
            => new DriveDemand(Harder(keys.Throttle, pad.Throttle), Harder(keys.Steer, pad.Steer),
                               keys.Brake || pad.Brake, Harder(keys.Lift, pad.Lift));

        private static float Harder(float a, float b) => Mathf.Abs(b) > Mathf.Abs(a) ? b : a;
    }
}
