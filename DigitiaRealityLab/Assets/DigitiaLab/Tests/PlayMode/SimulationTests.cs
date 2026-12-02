using System.Collections;
using Digitia.Lab.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Digitia.Lab.Tests
{
    public class SimulationTests
    {
        LabTestWorld world;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            world = LabTestWorld.Create();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            world.Destroy();
            yield return null;
            Assert.AreEqual(1f, Time.timeScale, "SimulationController must restore the time scale.");
        }

        [Test]
        public void Step_AdvancesExactNumberOfStepsAndTime()
        {
            var sim = world.Sim;
            sim.SetPaused(true);
            long steps = sim.StepCount;
            double t = sim.SimulationTime;
            sim.Step(10);
            Assert.AreEqual(steps + 10, sim.StepCount);
            Assert.AreEqual(t + 10 * sim.FixedStep, sim.SimulationTime, 1e-5);
            Assert.IsTrue(sim.IsPaused);
        }

        [Test]
        public void ObjectFalls_AndComesToRestOnTheFloor()
        {
            var ball = world.Authored(LabShape.Sphere, MaterialPreset.Steel, 0.4f, new Vector3(0f, 3f, 0f));
            world.Sim.Step(300); // 3 s
            Assert.AreEqual(0.2f, ball.Body.position.y, 0.03f, "Ball should rest on the floor (radius 0.2 m).");
            Assert.Less(ball.Body.linearVelocity.magnitude, 0.05f);
        }

        [UnityTest]
        public IEnumerator Pause_FreezesTheWorld()
        {
            var box = world.Authored(LabShape.Cube, MaterialPreset.Wood, 0.3f, new Vector3(0f, 8f, 0f));
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            world.Sim.SetPaused(true);
            Assert.AreEqual(0f, Time.timeScale);
            var p = box.Body.position;
            long steps = world.Sim.StepCount;
            yield return new WaitForSecondsRealtime(0.25f);
            Assert.AreEqual(steps, world.Sim.StepCount);
            Assert.AreEqual(p, box.Body.position);

            world.Sim.SetPaused(false);
            yield return new WaitForSeconds(0.2f);
            Assert.Less(box.Body.position.y, p.y, "Resuming continues the fall.");
        }

        [UnityTest]
        public IEnumerator Speed_ScalesSimulatedTimeRelativeToRealTime()
        {
            var sim = world.Sim;
            sim.Speed = 2f;
            Assert.AreEqual(2f, Time.timeScale);
            yield return null;
            double t0 = sim.SimulationTime;
            float r0 = Time.realtimeSinceStartup;
            yield return new WaitForSecondsRealtime(0.6f);
            double ratio = (sim.SimulationTime - t0) / (Time.realtimeSinceStartup - r0);
            Assert.That(ratio, Is.InRange(1.4, 2.6), $"Simulated/real time ratio was {ratio:0.00}");
        }

        [UnityTest]
        public IEnumerator Reset_RestoresAuthoredAndRemovesSpawned()
        {
            var authored = world.Authored(LabShape.Cube, MaterialPreset.Wood, 0.4f, new Vector3(1f, 3f, 1f));
            var spawned = world.Handles.spawner.Spawn(LabShape.Sphere, MaterialPreset.Rubber, 0.3f, new Vector3(-1f, 3f, 0f), Quaternion.identity);
            Assert.IsTrue(spawned.IsSpawned);
            world.Sim.Step(100);
            Assert.Less(authored.Body.position.y, 2.5f);

            world.Sim.ResetSimulation();
            Assert.IsFalse(spawned.isActiveAndEnabled, "Spawned objects leave the simulation immediately.");
            Assert.AreEqual(0, world.Sim.StepCount);
            Assert.AreEqual(0d, world.Sim.SimulationTime);
            yield return null;

            Assert.IsTrue(spawned == null, "Spawned object destroyed.");
            Assert.Less(Vector3.Distance(new Vector3(1f, 3f, 1f), authored.transform.position), 1e-4f);
            Assert.AreEqual(Vector3.zero, authored.Body.linearVelocity);
            CollectionAssert.Contains(LabObject.All, authored);
        }

        [Test]
        public void Gravity_IsConfigurable()
        {
            world.Sim.Gravity = new Vector3(0f, -1.62f, 0f);
            Assert.AreEqual(-1.62f, Physics.gravity.y, 1e-5f);
            var box = world.Authored(LabShape.Cube, MaterialPreset.Wood, 0.3f, new Vector3(0f, 10f, 0f));
            box.LinearDamping = 0f;
            world.Sim.Step(100); // 1 s
            Assert.AreEqual(-1.62f, box.Body.linearVelocity.y, 0.05f);
        }

        [Test]
        public void PhysicsRunsWithoutAnyCameraLookingOrEnabled()
        {
            // Look away from the object, then disable the camera entirely.
            var cam = world.Handles.viewCamera;
            cam.transform.rotation = Quaternion.LookRotation(Vector3.back);
            var hidden = world.Authored(LabShape.Cube, MaterialPreset.Wood, 0.3f, new Vector3(6f, 5f, 15f));
            world.Sim.Step(20);
            float y1 = hidden.Body.position.y;
            Assert.Less(y1, 5f);
            cam.enabled = false;
            world.Sim.Step(300);
            Assert.AreEqual(0.15f, hidden.Body.position.y, 0.03f);
            Assert.Greater(hidden.Telemetry.SampleCount, 300, "Telemetry samples objects no camera sees.");
        }

        [Test]
        public void WorldBounds_RemovesSpawnedAndRestoresAuthored()
        {
            var authored = world.Authored(LabShape.Cube, MaterialPreset.Wood, 0.3f, new Vector3(0f, 2f, 0f));
            var spawned = world.Handles.spawner.Spawn(LabShape.Cube, MaterialPreset.Wood, 0.3f, new Vector3(3f, 2f, 0f), Quaternion.identity);
            authored.transform.position = new Vector3(0f, -40f, 0f);
            spawned.transform.position = new Vector3(3f, -40f, 0f);
            Physics.SyncTransforms();
            world.Sim.Step(1);
            Assert.IsFalse(spawned.isActiveAndEnabled);
            Assert.AreEqual(2f, authored.transform.position.y, 1e-4f);
        }
    }
}
