using System.Collections.Generic;
using UnityEngine;

namespace Digitia.Lab.Core
{
    /// <summary>A named physical material: density plus surface response and a display colour.</summary>
    public sealed class MaterialPreset
    {
        public readonly string Name;
        /// <summary>kg/m³</summary>
        public readonly float Density;
        public readonly float DynamicFriction;
        public readonly float StaticFriction;
        public readonly float Bounciness;
        public readonly PhysicsMaterialCombine FrictionCombine;
        public readonly PhysicsMaterialCombine BounceCombine;
        public readonly Color Color;
        public readonly float Smoothness;
        public readonly float Metallic;

        public MaterialPreset(string name, float density, float dynamicFriction, float staticFriction, float bounciness,
            Color color, float smoothness = 0.3f, float metallic = 0f,
            PhysicsMaterialCombine frictionCombine = PhysicsMaterialCombine.Average,
            PhysicsMaterialCombine bounceCombine = PhysicsMaterialCombine.Average)
        {
            Name = name;
            Density = density;
            DynamicFriction = dynamicFriction;
            StaticFriction = staticFriction;
            Bounciness = bounciness;
            Color = color;
            Smoothness = smoothness;
            Metallic = metallic;
            FrictionCombine = frictionCombine;
            BounceCombine = bounceCombine;
        }

        public static readonly MaterialPreset Wood = new MaterialPreset("Wood", 700f, 0.45f, 0.55f, 0.25f, new Color(0.76f, 0.56f, 0.36f), 0.25f);
        public static readonly MaterialPreset Steel = new MaterialPreset("Steel", 7850f, 0.40f, 0.60f, 0.15f, new Color(0.66f, 0.69f, 0.74f), 0.8f, 1f);
        public static readonly MaterialPreset Rubber = new MaterialPreset("Rubber", 1100f, 0.90f, 1.00f, 0.85f, new Color(0.86f, 0.26f, 0.24f), 0.15f, 0f,
            PhysicsMaterialCombine.Average, PhysicsMaterialCombine.Maximum);
        public static readonly MaterialPreset Ice = new MaterialPreset("Ice", 917f, 0.02f, 0.05f, 0.05f, new Color(0.70f, 0.90f, 1.00f), 0.95f, 0f,
            PhysicsMaterialCombine.Minimum, PhysicsMaterialCombine.Average);
        public static readonly MaterialPreset Foam = new MaterialPreset("Foam", 40f, 0.70f, 0.80f, 0.30f, new Color(0.97f, 0.84f, 0.32f), 0.05f);
        public static readonly MaterialPreset Concrete = new MaterialPreset("Concrete", 2400f, 0.60f, 0.80f, 0.10f, new Color(0.55f, 0.56f, 0.58f), 0.1f);

        public static readonly IReadOnlyList<MaterialPreset> All = new[] { Wood, Steel, Rubber, Ice, Foam, Concrete };

        public static MaterialPreset Find(string name)
        {
            foreach (var p in All)
                if (p.Name == name) return p;
            return null;
        }
    }
}
