using Digitia.Lab.Telemetry;
using NUnit.Framework;
using UnityEngine;

namespace Digitia.Lab.Tests
{
    public class PhysicsMathTests
    {
        [Test]
        public void TranslationalKineticEnergy_IsHalfMvSquared()
        {
            Assert.AreEqual(0.5f * 2f * 9f, PhysicsMath.TranslationalKineticEnergy(2f, new Vector3(3f, 0f, 0f)), 1e-4f);
            Assert.AreEqual(0.5f * 4f * 25f, PhysicsMath.TranslationalKineticEnergy(4f, new Vector3(0f, 3f, 4f)), 1e-4f);
        }

        [Test]
        public void PotentialEnergy_UsesGravityDirectionAndReference()
        {
            var g = new Vector3(0f, -9.81f, 0f);
            Assert.AreEqual(2f * 9.81f * 3f, PhysicsMath.PotentialEnergy(2f, g, new Vector3(5f, 3f, -1f), Vector3.zero), 1e-3f);
            Assert.AreEqual(0f, PhysicsMath.PotentialEnergy(2f, g, new Vector3(0f, 1f, 0f), new Vector3(0f, 1f, 0f)), 1e-5f);
            Assert.AreEqual(0f, PhysicsMath.PotentialEnergy(2f, Vector3.zero, new Vector3(0f, 10f, 0f), Vector3.zero), 1e-5f);
            // Sideways gravity: moving "up-gravity" along +x stores energy.
            Assert.AreEqual(1f * 5f * 2f, PhysicsMath.PotentialEnergy(1f, new Vector3(-5f, 0f, 0f), new Vector3(2f, 0f, 0f), Vector3.zero), 1e-4f);
        }

        [Test]
        public void RotationalKineticEnergy_SolidSphere()
        {
            // Solid sphere, m = 2 kg, r = 0.5 m: I = 2/5 m r² = 0.2
            float i = 0.4f * 2f * 0.25f;
            var inertia = new Vector3(i, i, i);
            var w = new Vector3(0f, 10f, 0f);
            Assert.AreEqual(0.5f * i * 100f, PhysicsMath.RotationalKineticEnergy(inertia, Quaternion.Euler(30f, 40f, 50f), w), 1e-3f);
        }

        [Test]
        public void RotationalKineticEnergy_RespectsPrincipalAxes()
        {
            var inertia = new Vector3(1f, 2f, 3f);
            // Rotation that maps local X onto world Y: spinning about world Y uses Ixx.
            var rot = Quaternion.FromToRotation(Vector3.right, Vector3.up);
            Assert.AreEqual(0.5f * 1f * 4f, PhysicsMath.RotationalKineticEnergy(inertia, rot, new Vector3(0f, 2f, 0f)), 1e-4f);
        }

        [Test]
        public void Acceleration_IsFiniteDifference()
        {
            var a = PhysicsMath.Acceleration(new Vector3(0f, 0f, 0f), new Vector3(0f, -0.0981f, 0f), 0.01f);
            Assert.AreEqual(-9.81f, a.y, 1e-3f);
            Assert.AreEqual(Vector3.zero, PhysicsMath.Acceleration(Vector3.one, Vector3.zero, 0f));
        }

        [Test]
        public void Momentum_IsMassTimesVelocity()
        {
            Assert.AreEqual(new Vector3(6f, 0f, -3f), PhysicsMath.Momentum(3f, new Vector3(2f, 0f, -1f)));
        }
    }
}
