using UnityEngine;

namespace Digitia.Lab.Telemetry
{
    /// <summary>Pure physics quantities used by telemetry (SI units).</summary>
    public static class PhysicsMath
    {
        /// <summary>½ m v²  (J)</summary>
        public static float TranslationalKineticEnergy(float mass, Vector3 velocity) => 0.5f * mass * velocity.sqrMagnitude;

        /// <summary>
        /// ½ ωᵀ I ω (J). <paramref name="principalInertia"/> is the diagonal inertia tensor in the
        /// frame given by <paramref name="worldInertiaRotation"/> (body rotation × inertiaTensorRotation).
        /// </summary>
        public static float RotationalKineticEnergy(Vector3 principalInertia, Quaternion worldInertiaRotation, Vector3 angularVelocity)
        {
            Vector3 w = Quaternion.Inverse(worldInertiaRotation) * angularVelocity;
            return 0.5f * (principalInertia.x * w.x * w.x + principalInertia.y * w.y * w.y + principalInertia.z * w.z * w.z);
        }

        /// <summary>Gravitational potential energy relative to a reference point, for an arbitrary gravity vector (J).</summary>
        public static float PotentialEnergy(float mass, Vector3 gravity, Vector3 position, Vector3 referencePoint)
            => -mass * Vector3.Dot(gravity, position - referencePoint);

        /// <summary>p = m v  (kg·m/s)</summary>
        public static Vector3 Momentum(float mass, Vector3 velocity) => mass * velocity;

        /// <summary>Finite-difference acceleration (m/s²).</summary>
        public static Vector3 Acceleration(Vector3 previousVelocity, Vector3 velocity, float dt)
            => dt > 0f ? (velocity - previousVelocity) / dt : Vector3.zero;
    }
}
