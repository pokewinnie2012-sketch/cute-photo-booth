using UnityEngine;

namespace Digitia.Lab.Core
{
    /// <summary>Creates fully configured lab objects (mesh, collider, rigid body, material, properties).</summary>
    public static class LabObjectFactory
    {
        public static LabObject Create(LabShape shape, MaterialPreset preset, Vector3 scale, Vector3 position, Quaternion rotation,
            Transform parent = null, Material litTemplate = null, bool spawned = false, string name = null)
        {
            var go = GameObject.CreatePrimitive(LabShapeUtility.ToPrimitive(shape));
            go.name = string.IsNullOrEmpty(name) ? preset.Name + " " + shape : name;
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, rotation);
            go.transform.localScale = scale;

            if (shape == LabShape.Cylinder)
            {
                // Unity's cylinder primitive ships with a capsule collider; use the real shape instead.
                Object.DestroyImmediate(go.GetComponent<Collider>());
                var mc = go.AddComponent<MeshCollider>();
                mc.sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
                mc.convex = true;
            }

            var renderer = go.GetComponent<Renderer>();
            var template = litTemplate != null ? litTemplate : renderer.sharedMaterial;
            renderer.sharedMaterial = LabMaterials.CreateLit(template, go.name, preset.Color, preset.Smoothness, preset.Metallic);

            var rb = go.AddComponent<Rigidbody>();
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.maxAngularVelocity = 50f;
            rb.solverIterations = 12;
            rb.solverVelocityIterations = 4;

            var props = PhysicalProperties.FromPreset(preset, LabShapeUtility.Volume(shape, scale));
            var labObject = go.AddComponent<LabObject>();
            labObject.Initialize(shape, preset.Name, preset.Color, props, spawned);
            return labObject;
        }
    }
}
