namespace HiddenHarbours.Core
{
    /// <summary>Optional live instruments on a drive seat. No input or control authority.</summary>
    public interface IDriveReadout
    {
        DriveReading Reading { get; }
    }

    /// <summary>Reported by the fitted lens, including its darkness gate.</summary>
    public interface IHeadlampStatus
    {
        bool HeadlampsLit { get; }
    }

    public readonly struct DriveReading
    {
        public readonly float SpeedMetersPerSecond, Throttle, Steer;
        public readonly bool Brake, HeadlampsLit, Towing;
        public readonly string PaintId;
        public readonly VehicleDashDef Dash;

        public DriveReading(float speed, float throttle, float steer, bool brake,
                            bool headlampsLit, bool towing, string paintId, VehicleDashDef dash = null)
        {
            SpeedMetersPerSecond = speed;
            Throttle = throttle;
            Steer = steer;
            Brake = brake;
            HeadlampsLit = headlampsLit;
            Towing = towing;
            PaintId = paintId;
            Dash = dash;
        }
    }
}
