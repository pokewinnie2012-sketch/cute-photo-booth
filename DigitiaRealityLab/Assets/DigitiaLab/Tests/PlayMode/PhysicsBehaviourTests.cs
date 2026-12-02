using System.Collections;
using Digitia.Lab.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Digitia.Lab.Tests
{
    /// <summary>Checks that configured properties produce the expected physical behaviour.</summary>
    public class PhysicsBehaviourTests
    {
        LabTestWorld world;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            world = LabTestWorld.Create();
            world.Sim.SetPaused(true);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            world.Destroy();
            yield return null;
        }

        /// <summary>Highest point reached while rising after the first impact.</summary>
        static float ReboundHeight(LabTestWorld w, LabObject o, int steps)
        {
            bool hit = false, rising = false;
            float best = 0f;
            for (int i = 0; i < steps; i++)
            {
                w.Sim.Step();
                if (!hit && o.Telemetry.ImpactCount > 0) hit = true;
                if (!hit) continue;
                if (o.Body.linearVelocity.y > 0.05f)
                {
                    rising = true;
                    best = Mathf.Max(best, o.Body.position.y);
                }
                else if (rising) break;
            }
            return best;
        }

        [Test]
        public void Bounciness_ControlsRebound()
        {
            var rubber = world.Authored(LabShape.Sphere, MaterialPreset.Rubber, 0.4f, new Vector3(-2f, 3f, 0f));
            var steel = world.Authored(LabShape.Sphere, MaterialPreset.Steel, 0.4f, new Vector3(2f, 3f, 0f));
            float rubberUp = ReboundHeight(world, rubber, 400);
            float steelUp = ReboundHeight(world, steel, 400);
            Assert.Greater(rubberUp, 1.2f, "Rubber (bounciness 0.85) should rebound high.");
            Assert.Less(steelUp, 0.5f, "Steel should barely rebound.");
        }

        [Test]
        public void Friction_ControlsSlidingDistance()
        {
            var ice = world.Authored(LabShape.Cube, MaterialPreset.Ice, 0.4f, new Vector3(-10f, 0.2f, -5f));
            var rubber = world.Authored(LabShape.Cube, MaterialPreset.Rubber, 0.4f, new Vector3(-10f, 0.2f, 5f));
            world.Sim.Step(5); // settle
            ice.Body.linearVelocity = new Vector3(5f, 0f, 0f);
            rubber.Body.linearVelocity = new Vector3(5f, 0f, 0f);
            world.Sim.Step(150);
            float iceDistance = ice.Body.position.x + 10f;
            float rubberDistance = rubber.Body.position.x + 10f;
            Assert.Greater(iceDistance, 5f);
            Assert.Less(rubberDistance, 2.5f);
        }

        [Test]
        public void Telemetry_MeasuresFreeFall()
        {
            var o = world.Authored(LabShape.Sphere, MaterialPreset.Steel, 0.3f, new Vector3(0f, 20f, 0f));
            o.LinearDamping = 0f;
            world.Sim.Step(2);
            float e0 = o.Telemetry.TotalEnergy;
            world.Sim.Step(50); // 0.5 s, still airborne
            var t = o.Telemetry;
            Assert.AreEqual(-9.81f, t.Acceleration.y, 0.2f);
            Assert.AreEqual(0.5f * o.Mass * t.Speed * t.Speed, t.KineticEnergy, t.KineticEnergy * 0.001f + 1e-3f);
            Assert.AreEqual(e0, t.TotalEnergy, Mathf.Abs(e0) * 0.02f, "Mechanical energy is conserved in free fall.");
            Assert.AreEqual(o.Mass * t.Speed, t.Momentum.magnitude, 0.01f * t.Momentum.magnitude + 1e-3f);
            Assert.Greater(t.SpeedHistory.Count, 40);
        }

        [Test]
        public void Telemetry_RecordsImpacts()
        {
            var o = world.Authored(LabShape.Cube, MaterialPreset.Wood, 0.3f, new Vector3(0f, 2f, 0f));
            int maxContacts = 0;
            for (int i = 0; i < 100; i++)
            {
                world.Sim.Step();
                maxContacts = Mathf.Max(maxContacts, o.Telemetry.ContactCount);
            }
            Assert.GreaterOrEqual(o.Telemetry.ImpactCount, 1);
            Assert.Greater(o.Telemetry.PeakImpactImpulse, 0f);
            Assert.Greater(maxContacts, 0, "Floor contact is reported.");
        }

        [Test]
        public void Obstacles_BlockMovingObjects()
        {
            // Slide a ball into the north wall at 15 m/s; it must stay inside the lab.
            var ball = world.Authored(LabShape.Sphere, MaterialPreset.Steel, 0.3f, new Vector3(10f, 0.15f, 15f));
            ball.Body.linearVelocity = new Vector3(0f, 0f, 15f);
            world.Sim.Step(100);
            Assert.Less(ball.Body.position.z, LabTestConstants.WallInnerZ);
        }
    }

    static class LabTestConstants
    {
        public const float WallInnerZ = Digitia.Lab.Scene.LabSceneFactory.FloorSize * 0.5f;
    }
}
