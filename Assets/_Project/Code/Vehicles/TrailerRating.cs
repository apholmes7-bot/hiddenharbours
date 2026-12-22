using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    // One signed-off ball, body and fixed load per asset. No default rating for other rigs.
    public sealed class TrailerRating : ScriptableObject
    {
        public string BodyId, LoadId;
        public int Units;
        public float BallY, SocketY, AxleY, TareKg;
        public float TowKg, TongueKg, TrailerAxleKg, CargoKg;
        public float FrontKg, RearKg, TruckKg, DriverKg, FrontFraction;
        public float CaptureMeters, CaptureDegrees, MaxFoldDegrees, ReachMeters;

        public bool Accepts(VehicleDef truck, string body, string load, int units) =>
            truck != null && truck.BallTrailers != null && System.Array.IndexOf(truck.BallTrailers, this) >= 0 &&
            BodyId == body && LoadId == load && Units == units && Units > 0 &&
            TowKg > 0 && TongueKg > 0 && TrailerAxleKg > 0 && CargoKg > 0 &&
            FrontKg > 0 && RearKg > 0 && TruckKg > 0 && SocketY > 0 && AxleY < 0 && TareKg > 0;

        public readonly struct Weights
        {
            public readonly float Cargo, Gross, Tongue, Axle, Front, Rear;
            public Weights(TrailerRating r, VehicleDef truck, float unitKg)
            {
                Cargo = r.Units * unitKg;
                Gross = r.TareKg + Cargo;
                // The dory and both identical pallet slots together are centred at y = 0.
                Tongue = Gross * -r.AxleY / (r.SocketY - r.AxleY);
                Axle = Gross - Tongue;
                var m = truck.Mesh;
                Front = truck.MassKg * r.FrontFraction +
                    (r.DriverKg * (m.DriverSeatLocal.y - m.RearAxleY) +
                     Tongue * (r.BallY - m.RearAxleY)) / m.WheelbaseMeters;
                Rear = truck.MassKg + r.DriverKg + Tongue - Front;
            }
        }

        public string Refusal(VehicleDef truck, string body, string load, int units, float unitKg,
                              bool secured, bool emptyBed)
        {
            if (!Accepts(truck, body, load, units) || truck.Mesh == null || !(truck.Mesh.WheelbaseMeters > 0))
                return "This pickup, trailer and load aren't rated together.";
            if (!emptyBed) return "Empty the pickup bed before towing.";
            if (!secured) return "Secure the load before towing.";
            if (!(unitKg > 0)) return "Check the weight of the load.";
            var w = new Weights(this, truck, unitKg);
            if (w.Gross > TowKg) return "Too heavy for the hitch.";
            if (w.Cargo > CargoKg) return "Too much cargo on the trailer.";
            if (!(w.Tongue > 0 && w.Tongue <= TongueKg)) return "Check the weight on the ball.";
            if (w.Axle > TrailerAxleKg) return "Too much weight on the trailer axle.";
            if (!(w.Front > 0 && w.Front <= FrontKg)) return "Check the weight on the pickup's front axle.";
            if (!(w.Rear > 0 && w.Rear <= RearKg)) return "Check the weight on the pickup's rear axle.";
            if (w.Front + w.Rear > TruckKg) return "The pickup is overloaded.";
            return null;
        }
    }
}