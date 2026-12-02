using UnityEngine;

namespace Digitia.Lab.Core
{
    public enum LabShape { Cube, Sphere, Capsule, Cylinder }

    public static class LabShapeUtility
    {
        /// <summary>Volume (m³) of the Unity primitive for this shape at scale (1,1,1).</summary>
        public static float UnitVolume(LabShape shape)
        {
            switch (shape)
            {
                case LabShape.Sphere: return Mathf.PI / 6f;                                   // d = 1
                case LabShape.Capsule: return Mathf.PI * 0.25f * 1f + (4f / 3f) * Mathf.PI * 0.125f; // r = 0.5, h = 2
                case LabShape.Cylinder: return Mathf.PI * 0.25f * 2f;                          // r = 0.5, h = 2
                default: return 1f;
            }
        }

        /// <summary>Volume for a given local scale (exact for uniform scale and for boxes).</summary>
        public static float Volume(LabShape shape, Vector3 scale) => UnitVolume(shape) * Mathf.Abs(scale.x * scale.y * scale.z);

        public static PrimitiveType ToPrimitive(LabShape shape)
        {
            switch (shape)
            {
                case LabShape.Sphere: return PrimitiveType.Sphere;
                case LabShape.Capsule: return PrimitiveType.Capsule;
                case LabShape.Cylinder: return PrimitiveType.Cylinder;
                default: return PrimitiveType.Cube;
            }
        }

        /// <summary>Scale giving a shape whose largest dimension is roughly <paramref name="size"/> metres.</summary>
        public static Vector3 ScaleForSize(LabShape shape, float size)
        {
            switch (shape)
            {
                case LabShape.Capsule:
                case LabShape.Cylinder:
                    return new Vector3(size * 0.5f, size * 0.5f, size * 0.5f); // height = size, diameter = size / 2
                default:
                    return Vector3.one * size;
            }
        }
    }
}
