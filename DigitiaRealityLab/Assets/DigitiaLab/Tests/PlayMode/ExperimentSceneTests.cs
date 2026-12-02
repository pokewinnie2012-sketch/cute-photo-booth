using System.Collections;
using System.Collections.Generic;
using Digitia.Lab.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Digitia.Lab.Tests
{
    /// <summary>Builds the full Experiment 001 laboratory and checks it behaves sensibly.</summary>
    public class ExperimentSceneTests
    {
        LabTestWorld world;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            world = LabTestWorld.Create(environment: true, experiment: true, observer: true);
            world.Sim.SetPaused(true);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            world.Destroy();
            yield return null;
        }

        static LabObject Find(string name)
        {
            foreach (var o in LabObject.All) if (o.name == name) return o;
            Assert.Fail("Missing lab object " + name);
            return null;
        }

        [Test]
        public void SceneContainsAllSystemsAndExperimentObjects()
        {
            var h = world.Handles;
            Assert.IsNotNull(h.simulation);
            Assert.IsNotNull(h.spawner);
            Assert.IsNotNull(h.selection);
            Assert.IsNotNull(h.grab);
            Assert.IsNotNull(h.telemetry);
            Assert.IsNotNull(h.recorder);
            Assert.IsNotNull(h.navigation);
            Assert.AreEqual(h.viewCamera, Camera.main);
            // 10 pyramid blocks + 14 dominoes + 4 ramp objects + seesaw + pendulum
            Assert.AreEqual(30, LabObject.All.Count);
        }

        [Test]
        public void AuthoredSetupIsStableAtRest()
        {
            var start = new Dictionary<LabObject, Vector3>();
            foreach (var o in LabObject.All)
                if (o.name.StartsWith("Block") || o.name.StartsWith("Domino")) start[o] = o.Body.position;
            world.Sim.Step(200); // 2 s
            foreach (var kv in start)
                Assert.Less(Vector3.Distance(kv.Key.Body.position, kv.Value), 0.05f, kv.Key.name + " should stay put");
        }

        [Test]
        public void PendulumSwingsAboutItsPivot()
        {
            var bob = Find("Pendulum Bob");
            var pivot = new Vector3(12f, 3.45f, -12f);
            float length = Vector3.Distance(bob.Body.position, pivot);
            float startZ = bob.Body.position.z;
            world.Sim.Step(60);
            Assert.Less(bob.Body.position.z, startZ - 0.5f, "Bob swings toward the bottom.");
            Assert.AreEqual(length, Vector3.Distance(bob.Body.position, pivot), 0.05f, "Hinge keeps the rod length.");
        }

        [Test]
        public void PushingFirstDominoTopplesTheLine()
        {
            var first = Find("Domino 01");
            var last = Find("Domino 14");
            first.Body.AddForceAtPosition(Vector3.right * 2f, first.Body.position + Vector3.up * 0.35f, ForceMode.VelocityChange);
            world.Sim.Step(1000); // 10 s
            Assert.Less(last.transform.up.y, 0.9f, "Last domino has toppled.");
        }

        [Test]
        public void ResetRebuildsThePyramid()
        {
            var block = Find("Block 3-0"); // top of pyramid
            var start = block.Body.position;
            block.Body.linearVelocity = new Vector3(3f, 0f, 0f);
            world.Sim.Step(100);
            Assert.Greater(Vector3.Distance(block.Body.position, start), 0.3f);
            world.Sim.ResetSimulation();
            Assert.Less(Vector3.Distance(start, block.Body.position), 1e-4f);
            Assert.AreEqual(30, LabObject.All.Count);
        }
    }
}
