using UnityEngine;

namespace Digitia.Lab.Telemetry
{
    /// <summary>Live physical measurements for one rigid body, updated once per physics step.</summary>
    public sealed class ObjectTelemetry
    {
        public const int HistoryLength = 300;

        public Vector3 Position { get; private set; }
        public Vector3 Velocity { get; private set; }
        public Vector3 Acceleration { get; private set; }
        public Vector3 AngularVelocity { get; private set; }
        public Vector3 Momentum { get; private set; }
        public float Speed { get; private set; }
        public float KineticEnergy { get; private set; }
        public float RotationalEnergy { get; private set; }
        public float PotentialEnergy { get; private set; }
        public float TotalEnergy => KineticEnergy + RotationalEnergy + PotentialEnergy;
        public float Height { get; private set; }
        public float DistanceTravelled { get; private set; }
        public float MaxSpeed { get; private set; }
        public float MaxHeight { get; private set; }
        public bool IsSleeping { get; private set; }

        /// <summary>Number of contacts reported in the last step.</summary>
        public int ContactCount { get; private set; }
        public float LastImpactImpulse { get; private set; }
        public float PeakImpactImpulse { get; private set; }
        public int ImpactCount { get; private set; }
        public int SampleCount { get; private set; }

        public readonly TelemetrySeries<float> SpeedHistory = new TelemetrySeries<float>(HistoryLength);
        public readonly TelemetrySeries<float> HeightHistory = new TelemetrySeries<float>(HistoryLength);
        public readonly TelemetrySeries<float> EnergyHistory = new TelemetrySeries<float>(HistoryLength);
        public readonly TelemetrySeries<Vector3> PositionHistory = new TelemetrySeries<Vector3>(HistoryLength);

        int pendingContacts;
        bool hasPrevious;
        Vector3 previousVelocity;

        public void Sample(Rigidbody rb, float dt, Vector3 gravity, Vector3 referencePoint)
        {
            var pos = rb.worldCenterOfMass;
            var vel = rb.isKinematic ? Vector3.zero : rb.linearVelocity;
            var ang = rb.isKinematic ? Vector3.zero : rb.angularVelocity;

            Acceleration = hasPrevious ? PhysicsMath.Acceleration(previousVelocity, vel, dt) : Vector3.zero;
            if (hasPrevious) DistanceTravelled += Vector3.Distance(Position, pos);
            previousVelocity = vel;
            hasPrevious = true;

            Position = pos;
            Velocity = vel;
            AngularVelocity = ang;
            Speed = vel.magnitude;
            Momentum = PhysicsMath.Momentum(rb.mass, vel);
            KineticEnergy = PhysicsMath.TranslationalKineticEnergy(rb.mass, vel);
            RotationalEnergy = PhysicsMath.RotationalKineticEnergy(rb.inertiaTensor, rb.rotation * rb.inertiaTensorRotation, ang);
            PotentialEnergy = rb.useGravity ? PhysicsMath.PotentialEnergy(rb.mass, gravity, pos, referencePoint) : 0f;
            Height = pos.y - referencePoint.y;
            MaxSpeed = Mathf.Max(MaxSpeed, Speed);
            MaxHeight = SampleCount == 0 ? Height : Mathf.Max(MaxHeight, Height);
            IsSleeping = rb.IsSleeping();

            ContactCount = pendingContacts;
            pendingContacts = 0;
            SampleCount++;

            SpeedHistory.Add(Speed);
            HeightHistory.Add(Height);
            EnergyHistory.Add(TotalEnergy);
            PositionHistory.Add(pos);
        }

        public void RegisterContact(float impulse, bool isNewContact)
        {
            pendingContacts++;
            if (!isNewContact) return;
            ImpactCount++;
            LastImpactImpulse = impulse;
            if (impulse > PeakImpactImpulse) PeakImpactImpulse = impulse;
        }

        public void Clear()
        {
            hasPrevious = false;
            Acceleration = Vector3.zero;
            DistanceTravelled = 0f;
            MaxSpeed = 0f;
            MaxHeight = 0f;
            ContactCount = 0;
            pendingContacts = 0;
            LastImpactImpulse = 0f;
            PeakImpactImpulse = 0f;
            ImpactCount = 0;
            SampleCount = 0;
            SpeedHistory.Clear();
            HeightHistory.Clear();
            EnergyHistory.Clear();
            PositionHistory.Clear();
        }
    }
}
