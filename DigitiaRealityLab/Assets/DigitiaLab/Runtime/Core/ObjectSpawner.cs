using System.Collections.Generic;
using UnityEngine;

namespace Digitia.Lab.Core
{
    /// <summary>Spawns rigid bodies into the world on request (UI, shortcuts, scripts, future sensors).</summary>
    [DisallowMultipleComponent]
    public sealed class ObjectSpawner : MonoBehaviour
    {
        public const int MaxSpawned = 400;

        [Tooltip("URP Lit material used as the template for spawned objects (keeps the shader in builds).")]
        public Material objectMaterialTemplate;
        [Tooltip("Parent for spawned objects. Created automatically when empty.")]
        public Transform spawnRoot;

        public LabShape shape = LabShape.Cube;
        public int presetIndex;
        [Range(0.1f, 2f)] public float size = 0.3f;
        public float spawnDistance = 3f;

        int counter;

        public MaterialPreset Preset => MaterialPreset.All[Mathf.Clamp(presetIndex, 0, MaterialPreset.All.Count - 1)];

        public int SpawnedCount
        {
            get
            {
                int n = 0;
                foreach (var o in LabObject.All) if (o.IsSpawned) n++;
                return n;
            }
        }

        /// <summary>Mass of the currently configured spawn.</summary>
        public float PreviewMass => Preset.Density * LabShapeUtility.Volume(shape, LabShapeUtility.ScaleForSize(shape, size));

        public LabObject Spawn(LabShape shape, MaterialPreset preset, float size, Vector3 position, Quaternion rotation)
        {
            if (SpawnedCount >= MaxSpawned)
            {
                Debug.LogWarning($"[DigitiaLab] Spawn limit of {MaxSpawned} reached; reset or clear first.");
                return null;
            }
            if (spawnRoot == null) spawnRoot = new GameObject("Spawned Objects").transform;
            counter++;
            var scale = LabShapeUtility.ScaleForSize(shape, size);
            return LabObjectFactory.Create(shape, preset, scale, position, rotation, spawnRoot, objectMaterialTemplate,
                spawned: true, name: $"{preset.Name} {shape} {counter:00}");
        }

        /// <summary>Spawn using the current settings in front of a viewpoint, without intersecting walls.</summary>
        public LabObject SpawnInFrontOf(Transform view) => Spawn(shape, Preset, size, SpawnPoint(view, size), Quaternion.Euler(0f, view.eulerAngles.y, 0f));

        /// <summary>Spawn a vertical column of <paramref name="count"/> objects in front of the view.</summary>
        public List<LabObject> SpawnColumn(Transform view, int count)
        {
            var list = new List<LabObject>();
            var p = SpawnPoint(view, size);
            float h = LabShapeUtility.ScaleForSize(shape, size).y * (shape == LabShape.Cube || shape == LabShape.Sphere ? 1f : 2f);
            for (int i = 0; i < count; i++)
            {
                var o = Spawn(shape, Preset, size, p + Vector3.up * (h + 0.02f) * i, Quaternion.Euler(0f, view.eulerAngles.y, 0f));
                if (o != null) list.Add(o);
            }
            return list;
        }

        public Vector3 SpawnPoint(Transform view, float objectSize)
        {
            var origin = view.position;
            var dir = view.forward;
            float distance = spawnDistance;
            if (Physics.SphereCast(origin, objectSize * 0.5f, dir, out var hit, spawnDistance, ~0, QueryTriggerInteraction.Ignore))
                distance = Mathf.Max(0.5f, hit.distance - objectSize * 0.5f);
            var p = origin + dir * distance;
            p.y = Mathf.Max(p.y, objectSize * 0.5f + 0.05f);
            return p;
        }

        public int ClearSpawned()
        {
            var toRemove = new List<LabObject>();
            foreach (var o in LabObject.All) if (o.IsSpawned) toRemove.Add(o);
            foreach (var o in toRemove) o.Despawn();
            return toRemove.Count;
        }
    }
}
