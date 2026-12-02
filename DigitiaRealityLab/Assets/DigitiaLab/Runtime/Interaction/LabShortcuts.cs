using Digitia.Lab.Core;
using UnityEngine;

namespace Digitia.Lab.Interaction
{
    /// <summary>Keyboard shortcuts for the laboratory.</summary>
    public sealed class LabShortcuts : MonoBehaviour
    {
        public static readonly float[] SpeedPresets = { 0.05f, 0.1f, 0.25f, 0.5f, 1f, 2f, 4f };

        public SimulationController simulation;
        public ObjectSpawner spawner;
        public SelectionManager selection;
        [Tooltip("Viewpoint used to place spawned objects.")]
        public Transform view;

        void Awake()
        {
            if (simulation == null) simulation = GetComponent<SimulationController>();
            if (spawner == null) spawner = GetComponent<ObjectSpawner>();
            if (selection == null) selection = GetComponent<SelectionManager>();
        }

        void Update()
        {
            if (simulation != null)
            {
                if (LabInput.GetKeyDown(LabKey.P)) simulation.TogglePause();
                if (LabInput.GetKeyDown(LabKey.Period)) simulation.Step();
                if (LabInput.GetKeyDown(LabKey.R)) simulation.ResetSimulation();
                if (LabInput.GetKeyDown(LabKey.LeftBracket)) simulation.Speed = NextSpeed(simulation.Speed, -1);
                if (LabInput.GetKeyDown(LabKey.RightBracket)) simulation.Speed = NextSpeed(simulation.Speed, +1);
            }

            var v = view != null ? view : (Camera.main != null ? Camera.main.transform : null);
            if (spawner != null && v != null)
            {
                if (LabInput.GetKeyDown(LabKey.Alpha1)) SpawnShape(LabShape.Cube, v);
                if (LabInput.GetKeyDown(LabKey.Alpha2)) SpawnShape(LabShape.Sphere, v);
                if (LabInput.GetKeyDown(LabKey.Alpha3)) SpawnShape(LabShape.Capsule, v);
                if (LabInput.GetKeyDown(LabKey.Alpha4)) SpawnShape(LabShape.Cylinder, v);
                if (LabInput.GetKeyDown(LabKey.G)) Select(spawner.SpawnInFrontOf(v));
            }

            if (selection != null && LabInput.GetKeyDown(LabKey.Delete))
            {
                var s = selection.Selected;
                if (s != null && s.IsSpawned) s.Despawn();
            }
        }

        void SpawnShape(LabShape shape, Transform v)
        {
            spawner.shape = shape;
            Select(spawner.SpawnInFrontOf(v));
        }

        void Select(LabObject o)
        {
            if (o != null && selection != null) selection.Select(o);
        }

        public static float NextSpeed(float current, int direction)
        {
            if (direction > 0)
            {
                foreach (var s in SpeedPresets) if (s > current + 1e-4f) return s;
                return SpeedPresets[SpeedPresets.Length - 1];
            }
            for (int i = SpeedPresets.Length - 1; i >= 0; i--) if (SpeedPresets[i] < current - 1e-4f) return SpeedPresets[i];
            return SpeedPresets[0];
        }
    }
}
