using Digitia.Lab.Core;
using Digitia.Lab.Interaction;
using NUnit.Framework;
using UnityEngine;

namespace Digitia.Lab.Tests
{
    public class LabObjectFactoryTests
    {
        GameObject created;

        [TearDown]
        public void TearDown()
        {
            if (created != null)
            {
                var r = created.GetComponent<Renderer>();
                if (r != null && r.sharedMaterial != null) Object.DestroyImmediate(r.sharedMaterial);
                Object.DestroyImmediate(created);
            }
        }

        [Test]
        public void UnitVolumes_MatchPrimitiveGeometry()
        {
            Assert.AreEqual(1f, LabShapeUtility.UnitVolume(LabShape.Cube), 1e-5f);
            Assert.AreEqual(Mathf.PI / 6f, LabShapeUtility.UnitVolume(LabShape.Sphere), 1e-5f);
            Assert.AreEqual(Mathf.PI * 0.5f, LabShapeUtility.UnitVolume(LabShape.Cylinder), 1e-5f);
            Assert.AreEqual(Mathf.PI * (0.25f + 1f / 6f), LabShapeUtility.UnitVolume(LabShape.Capsule), 1e-5f);
            Assert.AreEqual(8f * 0.5f * 0.25f, LabShapeUtility.Volume(LabShape.Cube, new Vector3(8f, 0.5f, 0.25f)), 1e-5f);
        }

        [Test]
        public void PresetMass_IsDensityTimesVolume()
        {
            var p = PhysicalProperties.FromPreset(MaterialPreset.Steel, 0.001f);
            Assert.AreEqual(7.85f, p.mass, 1e-4f);
            Assert.AreEqual(MaterialPreset.Steel.Bounciness, p.bounciness);
        }

        [Test]
        public void Sanitized_ClampsInvalidValues()
        {
            var p = PhysicalProperties.Default;
            p.mass = -5f;
            p.bounciness = 3f;
            p.dynamicFriction = -1f;
            p.linearDamping = -2f;
            var s = p.Sanitized();
            Assert.Greater(s.mass, 0f);
            Assert.AreEqual(1f, s.bounciness);
            Assert.AreEqual(0f, s.dynamicFriction);
            Assert.AreEqual(0f, s.linearDamping);
        }

        [Test]
        public void Create_BuildsConfiguredRigidBody()
        {
            var o = LabObjectFactory.Create(LabShape.Cube, MaterialPreset.Wood, Vector3.one * 0.5f, new Vector3(1f, 2f, 3f), Quaternion.identity);
            created = o.gameObject;

            var rb = o.GetComponent<Rigidbody>();
            Assert.IsNotNull(rb);
            Assert.AreEqual(700f * 0.125f, rb.mass, 1e-3f);
            Assert.AreEqual(700f * 0.125f, o.Mass, 1e-3f);
            Assert.AreEqual(700f, o.Density, 0.5f);
            Assert.IsTrue(rb.useGravity);
            Assert.IsFalse(rb.isKinematic);
            Assert.AreEqual(RigidbodyInterpolation.Interpolate, rb.interpolation);
            Assert.AreEqual(new Vector3(1f, 2f, 3f), o.transform.position);
            Assert.AreEqual("Wood", o.MaterialName);
            Assert.IsFalse(o.IsSpawned);
        }

        [Test]
        public void Create_CylinderUsesConvexMeshCollider()
        {
            var o = LabObjectFactory.Create(LabShape.Cylinder, MaterialPreset.Steel, Vector3.one * 0.4f, Vector3.zero, Quaternion.identity);
            created = o.gameObject;
            Assert.IsNull(o.GetComponent<CapsuleCollider>());
            var mc = o.GetComponent<MeshCollider>();
            Assert.IsNotNull(mc);
            Assert.IsTrue(mc.convex);
        }

        [Test]
        public void ChangingProperties_UpdatesRigidBody()
        {
            var o = LabObjectFactory.Create(LabShape.Sphere, MaterialPreset.Rubber, Vector3.one * 0.3f, Vector3.zero, Quaternion.identity);
            created = o.gameObject;
            o.Mass = 3f;
            o.LinearDamping = 0.5f;
            o.AngularDamping = 0.7f;
            o.UseGravity = false;
            var rb = o.Body;
            Assert.AreEqual(3f, rb.mass, 1e-5f);
            Assert.AreEqual(0.5f, rb.linearDamping, 1e-5f);
            Assert.AreEqual(0.7f, rb.angularDamping, 1e-5f);
            Assert.IsFalse(rb.useGravity);

            o.IsKinematic = true;
            Assert.IsTrue(rb.isKinematic);
            Assert.AreEqual(CollisionDetectionMode.ContinuousSpeculative, rb.collisionDetectionMode);
        }

        [Test]
        public void ScaleFactor_KeepsDensityWhenRequested()
        {
            var o = LabObjectFactory.Create(LabShape.Cube, MaterialPreset.Wood, Vector3.one, Vector3.zero, Quaternion.identity);
            created = o.gameObject;
            o.SetScaleFactor(2f, keepDensity: true);
            Assert.AreEqual(Vector3.one * 2f, o.transform.localScale);
            Assert.AreEqual(700f * 8f, o.Mass, 0.1f);
            o.SetScaleFactor(1f, keepDensity: false);
            Assert.AreEqual(700f * 8f, o.Mass, 0.1f);
        }

        [Test]
        public void SpeedPresets_StepUpAndDown()
        {
            Assert.AreEqual(2f, LabShortcuts.NextSpeed(1f, +1));
            Assert.AreEqual(0.5f, LabShortcuts.NextSpeed(1f, -1));
            Assert.AreEqual(4f, LabShortcuts.NextSpeed(4f, +1));
            Assert.AreEqual(0.05f, LabShortcuts.NextSpeed(0.05f, -1));
            Assert.AreEqual(1f, LabShortcuts.NextSpeed(0.7f, +1));
        }
    }
}
