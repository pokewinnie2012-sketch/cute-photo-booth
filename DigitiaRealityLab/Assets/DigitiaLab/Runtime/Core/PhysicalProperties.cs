using System;
using UnityEngine;

namespace Digitia.Lab.Core
{
    /// <summary>The configurable physical parameters of a lab object.</summary>
    [Serializable]
    public struct PhysicalProperties
    {
        [Min(0.0001f)] public float mass;
        [Min(0f)] public float linearDamping;
        [Min(0f)] public float angularDamping;
        [Range(0f, 2f)] public float dynamicFriction;
        [Range(0f, 2f)] public float staticFriction;
        [Range(0f, 1f)] public float bounciness;
        public PhysicsMaterialCombine frictionCombine;
        public PhysicsMaterialCombine bounceCombine;
        public bool useGravity;
        public bool isKinematic;

        public static PhysicalProperties Default => new PhysicalProperties
        {
            mass = 1f,
            linearDamping = 0.01f,
            angularDamping = 0.05f,
            dynamicFriction = 0.6f,
            staticFriction = 0.6f,
            bounciness = 0f,
            frictionCombine = PhysicsMaterialCombine.Average,
            bounceCombine = PhysicsMaterialCombine.Average,
            useGravity = true,
            isKinematic = false,
        };

        /// <summary>Properties for a body of the given preset and volume (mass = density × volume).</summary>
        public static PhysicalProperties FromPreset(MaterialPreset preset, float volume)
        {
            var p = Default;
            p.mass = Mathf.Max(0.001f, preset.Density * volume);
            p.dynamicFriction = preset.DynamicFriction;
            p.staticFriction = preset.StaticFriction;
            p.bounciness = preset.Bounciness;
            p.frictionCombine = preset.FrictionCombine;
            p.bounceCombine = preset.BounceCombine;
            return p;
        }

        public PhysicalProperties Sanitized()
        {
            var p = this;
            p.mass = Mathf.Max(0.0001f, p.mass);
            p.linearDamping = Mathf.Max(0f, p.linearDamping);
            p.angularDamping = Mathf.Max(0f, p.angularDamping);
            p.dynamicFriction = Mathf.Clamp(p.dynamicFriction, 0f, 2f);
            p.staticFriction = Mathf.Clamp(p.staticFriction, 0f, 2f);
            p.bounciness = Mathf.Clamp01(p.bounciness);
            return p;
        }
    }
}
