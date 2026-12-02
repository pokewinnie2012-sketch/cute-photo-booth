using System.Collections;
using Digitia.Lab.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Digitia.Lab.Tests
{
    public class InteractionTests
    {
        LabTestWorld world;
        FakePointer pointer;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            world = LabTestWorld.Create();
            pointer = world.Handles.systemsRoot.AddComponent<FakePointer>();
            world.Handles.grab.SetPointerSource(pointer);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            world.Destroy();
            yield return null;
        }

        IEnumerator Settle(LabObject o)
        {
            world.Sim.Step(60);
            world.Sim.SetPaused(false);
            yield return null;
        }

        IEnumerator GrabFromAbove(LabObject o)
        {
            pointer.ray = new Ray(o.Body.position + Vector3.up * 3f, Vector3.down);
            pointer.Press();
            yield return null; // GrabController.Update picks it up
        }

        [UnityTest]
        public IEnumerator Click_SelectsAndGrabsDynamicObject()
        {
            var box = world.Authored(LabShape.Cube, MaterialPreset.Foam, 0.4f, new Vector3(0f, 0.2f, 0f));
            yield return Settle(box);
            yield return GrabFromAbove(box);
            Assert.AreEqual(box, world.Handles.selection.Selected);
            Assert.AreEqual(box, world.Handles.grab.Held);
            Assert.IsTrue(box.IsHeld);

            pointer.Release();
            yield return null;
            Assert.IsNull(world.Handles.grab.Held);
            Assert.IsFalse(box.IsHeld);
            Assert.AreEqual(box, world.Handles.selection.Selected, "Selection persists after release.");
        }

        [UnityTest]
        public IEnumerator Grab_LiftsLightObjectTowardPointer()
        {
            var box = world.Authored(LabShape.Cube, MaterialPreset.Wood, 0.3f, new Vector3(0f, 0.15f, 0f));
            yield return Settle(box);
            yield return GrabFromAbove(box);
            pointer.ChangeDistance(-1.5f); // pull 1.5 m closer to the pointer origin => lift
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual(box, world.Handles.grab.Held);
            Assert.Greater(box.Body.position.y, 1.2f, "A 19 kg block is easily lifted.");
        }

        [UnityTest]
        public IEnumerator Grab_CannotLiftObjectHeavierThanForceLimit()
        {
            var block = world.Authored(LabShape.Cube, MaterialPreset.Steel, 1f, new Vector3(0f, 0.5f, 0f)); // 7850 kg
            world.Handles.grab.maxForce = 2500f;
            yield return Settle(block);
            yield return GrabFromAbove(block);
            pointer.ChangeDistance(-1.5f);
            yield return new WaitForSeconds(1f);
            Assert.Less(block.Body.position.y, 0.6f, "77 kN of weight vs 2.5 kN of grab force: it stays down.");
        }

        [UnityTest]
        public IEnumerator Throw_LaunchesAlongPointerDirection()
        {
            var ball = world.Authored(LabShape.Sphere, MaterialPreset.Rubber, 0.2f, new Vector3(0f, 0.1f, 0f)); // ~4.6 kg
            yield return Settle(ball);
            yield return GrabFromAbove(ball);
            pointer.ray = new Ray(ball.Body.position + new Vector3(0f, 1f, -2f), new Vector3(0f, 0.2f, 1f).normalized);
            pointer.Throw();
            yield return null;
            Assert.IsNull(world.Handles.grab.Held);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            float expected = Mathf.Min(world.Handles.grab.throwSpeed, world.Handles.grab.maxThrowImpulse / ball.Mass);
            Assert.Greater(ball.Body.linearVelocity.z, expected * 0.6f);
        }

        [UnityTest]
        public IEnumerator PausedGrab_PositionsObjectDirectly()
        {
            var box = world.Authored(LabShape.Cube, MaterialPreset.Wood, 0.3f, new Vector3(0f, 0.15f, 0f));
            yield return Settle(box);
            world.Sim.SetPaused(true);
            yield return GrabFromAbove(box);
            pointer.ChangeDistance(-1f);
            yield return null;
            yield return null;
            Assert.AreEqual(1.15f, box.transform.position.y, 0.05f);
            Assert.AreEqual(Vector3.zero, box.Body.linearVelocity);
        }

        [UnityTest]
        public IEnumerator ClickingEmptySpace_ClearsSelection()
        {
            var box = world.Authored(LabShape.Cube, MaterialPreset.Wood, 0.3f, new Vector3(0f, 0.15f, 0f));
            yield return Settle(box);
            world.Handles.selection.Select(box);
            pointer.ray = new Ray(new Vector3(0f, 10f, 0f), Vector3.up); // sky
            pointer.Press();
            yield return null;
            Assert.IsNull(world.Handles.selection.Selected);
        }

        [Test]
        public void Spawner_PlacesObjectsInFrontOfView()
        {
            var view = world.Handles.viewCamera.transform;
            var spawner = world.Handles.spawner;
            spawner.shape = LabShape.Sphere;
            spawner.presetIndex = 2;
            var o = spawner.SpawnInFrontOf(view);
            Assert.IsNotNull(o);
            Assert.IsTrue(o.IsSpawned);
            Assert.AreEqual(LabShape.Sphere, o.Shape);
            Assert.AreEqual("Rubber", o.MaterialName);
            Assert.Greater(Vector3.Dot(o.transform.position - view.position, view.forward), 0.4f);
            Assert.AreEqual(1, spawner.SpawnedCount);
            Assert.AreEqual(5, spawner.SpawnColumn(view, 5).Count);
            Assert.AreEqual(6, spawner.ClearSpawned());
        }
    }
}
