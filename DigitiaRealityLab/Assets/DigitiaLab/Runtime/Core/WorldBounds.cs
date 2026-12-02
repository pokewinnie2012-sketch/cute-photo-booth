using UnityEngine;

namespace Digitia.Lab.Core
{
    /// <summary>
    /// Keeps the world tidy: anything that leaves the laboratory volume (falls through the
    /// floor, is thrown over a wall at high speed) is removed if spawned or restored if authored.
    /// Checked per physics step, so it works for objects no camera is looking at.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WorldBounds : MonoBehaviour
    {
        public SimulationController simulation;
        public Bounds bounds = new Bounds(new Vector3(0f, 20f, 0f), new Vector3(120f, 90f, 120f));

        void OnEnable()
        {
            if (simulation == null) simulation = GetComponent<SimulationController>();
            if (simulation != null) simulation.AfterStep += Check;
        }

        void OnDisable()
        {
            if (simulation != null) simulation.AfterStep -= Check;
        }

        void Check(float dt)
        {
            var all = LabObject.All;
            for (int i = all.Count - 1; i >= 0; i--)
            {
                var o = all[i];
                if (bounds.Contains(o.Body.position)) continue;
                if (o.IsSpawned) o.Despawn();
                else o.RestoreInitialState();
            }
        }
    }
}
