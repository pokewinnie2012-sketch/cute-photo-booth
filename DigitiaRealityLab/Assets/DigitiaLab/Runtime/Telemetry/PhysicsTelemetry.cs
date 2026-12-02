using Digitia.Lab.Core;
using UnityEngine;

namespace Digitia.Lab.Telemetry
{
    /// <summary>
    /// Samples every registered <see cref="LabObject"/> after each physics step and keeps
    /// world-level totals. Sampling is driven by the simulation clock, not by rendering.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PhysicsTelemetry : MonoBehaviour
    {
        public SimulationController simulation;
        [Tooltip("Zero height / potential energy reference (floor surface).")]
        public Vector3 referencePoint = Vector3.zero;

        public float TotalKineticEnergy { get; private set; }
        public float TotalRotationalEnergy { get; private set; }
        public float TotalPotentialEnergy { get; private set; }
        public float TotalEnergy => TotalKineticEnergy + TotalRotationalEnergy + TotalPotentialEnergy;
        public Vector3 TotalMomentum { get; private set; }
        public int ObjectCount { get; private set; }
        public int AwakeCount { get; private set; }
        public float FramesPerSecond { get; private set; }

        /// <summary>Raised after all objects have been sampled for a step.</summary>
        public event System.Action<float> Sampled;

        void OnEnable()
        {
            if (simulation == null) simulation = GetComponent<SimulationController>();
            if (simulation != null)
            {
                simulation.AfterStep += SampleAll;
                simulation.SimulationReset += ClearAll;
            }
        }

        void OnDisable()
        {
            if (simulation == null) return;
            simulation.AfterStep -= SampleAll;
            simulation.SimulationReset -= ClearAll;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt > 0f) FramesPerSecond = Mathf.Lerp(FramesPerSecond, 1f / dt, FramesPerSecond <= 0f ? 1f : 0.05f);
        }

        public void SampleAll(float dt)
        {
            var gravity = Physics.gravity;
            float ke = 0f, rke = 0f, pe = 0f;
            Vector3 p = Vector3.zero;
            int awake = 0;
            var all = LabObject.All;
            for (int i = 0; i < all.Count; i++)
            {
                var o = all[i];
                var t = o.Telemetry;
                t.Sample(o.Body, dt, gravity, referencePoint);
                ke += t.KineticEnergy;
                rke += t.RotationalEnergy;
                pe += t.PotentialEnergy;
                p += t.Momentum;
                if (!t.IsSleeping && !o.Body.isKinematic) awake++;
            }
            TotalKineticEnergy = ke;
            TotalRotationalEnergy = rke;
            TotalPotentialEnergy = pe;
            TotalMomentum = p;
            ObjectCount = all.Count;
            AwakeCount = awake;
            Sampled?.Invoke(dt);
        }

        void ClearAll()
        {
            foreach (var o in LabObject.All) o.Telemetry.Clear();
        }
    }
}
