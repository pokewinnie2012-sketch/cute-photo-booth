using System;
using System.Collections;
using UnityEngine;

namespace Digitia.Lab.Core
{
    /// <summary>
    /// Owns the simulation clock: pause, single-step, speed (time scale), physics rate,
    /// gravity and reset. Physics is Unity's built-in PhysX, stepped in world space every
    /// fixed update regardless of what any camera can see.
    ///
    /// Other systems hook into <see cref="BeforeStep"/> (apply forces) and
    /// <see cref="AfterStep"/> (read results) so they behave identically for automatic
    /// stepping and for manual single steps while paused.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    [DisallowMultipleComponent]
    public sealed class SimulationController : MonoBehaviour
    {
        public const float MinSpeed = 0.05f;
        public const float MaxSpeed = 4f;

        public static SimulationController Active { get; private set; }

        [SerializeField, Range(MinSpeed, MaxSpeed)] float speed = 1f;
        [SerializeField, Tooltip("Physics steps per simulated second.")] int physicsRate = 100;
        [SerializeField] bool startPaused;
        [SerializeField] Vector3 gravity = new Vector3(0f, -9.81f, 0f);

        public event Action<float> BeforeStep;
        public event Action<float> AfterStep;
        public event Action<bool> PausedChanged;
        public event Action SimulationReset;

        public bool IsPaused { get; private set; }
        /// <summary>Simulated seconds since start or last reset.</summary>
        public double SimulationTime { get; private set; }
        public long StepCount { get; private set; }

        public float Speed
        {
            get => speed;
            set
            {
                speed = Mathf.Clamp(value, MinSpeed, MaxSpeed);
                ApplyTimeScale();
            }
        }

        public int PhysicsRate
        {
            get => physicsRate;
            set
            {
                physicsRate = Mathf.Clamp(value, 20, 500);
                Time.fixedDeltaTime = 1f / physicsRate;
            }
        }

        public float FixedStep => 1f / physicsRate;

        public Vector3 Gravity
        {
            get => gravity;
            set
            {
                gravity = value;
                Physics.gravity = value;
                foreach (var o in LabObject.All) o.WakeUp();
            }
        }

        float originalTimeScale, originalFixedDeltaTime, originalMaxDeltaTime;
        Vector3 originalGravity;
        SimulationMode originalMode;
        bool captured;

        void Awake()
        {
            if (Active != null && Active != this)
                Debug.LogWarning("[DigitiaLab] More than one SimulationController in the scene; the newest one is active.", this);
            Active = this;

            originalTimeScale = Time.timeScale;
            originalFixedDeltaTime = Time.fixedDeltaTime;
            originalMaxDeltaTime = Time.maximumDeltaTime;
            originalGravity = Physics.gravity;
            originalMode = Physics.simulationMode;
            captured = true;

            // Physics runs in the normal fixed-update loop; we only switch to script mode for single steps.
            Physics.simulationMode = SimulationMode.FixedUpdate;
            Time.maximumDeltaTime = 0.1f;
            PhysicsRate = physicsRate;
            Physics.gravity = gravity;
            IsPaused = startPaused;
            ApplyTimeScale();
        }

        void OnEnable() => StartCoroutine(AfterFixedUpdateLoop());

        void OnDestroy()
        {
            if (Active == this) Active = null;
            if (!captured) return;
            Time.timeScale = originalTimeScale;
            Time.fixedDeltaTime = originalFixedDeltaTime;
            Time.maximumDeltaTime = originalMaxDeltaTime;
            Physics.gravity = originalGravity;
            Physics.simulationMode = originalMode;
        }

        void FixedUpdate()
        {
            if (!IsPaused) BeforeStep?.Invoke(Time.fixedDeltaTime);
        }

        IEnumerator AfterFixedUpdateLoop()
        {
            var wait = new WaitForFixedUpdate();
            while (true)
            {
                yield return wait; // resumes after the internal physics step of this fixed update
                if (!IsPaused) CompleteStep(Time.fixedDeltaTime);
            }
        }

        public void SetPaused(bool paused)
        {
            if (IsPaused == paused) return;
            IsPaused = paused;
            ApplyTimeScale();
            foreach (var o in LabObject.All) o.OnSimulationPaused(paused);
            PausedChanged?.Invoke(paused);
        }

        public void TogglePause() => SetPaused(!IsPaused);

        /// <summary>Advance the world by exactly <paramref name="steps"/> physics steps. Pauses the simulation first.</summary>
        public void Step(int steps = 1)
        {
            SetPaused(true);
            float dt = FixedStep;
            for (int i = 0; i < steps; i++)
            {
                BeforeStep?.Invoke(dt);
                var mode = Physics.simulationMode;
                Physics.simulationMode = SimulationMode.Script;
                Physics.Simulate(dt);
                Physics.simulationMode = mode;
                CompleteStep(dt);
            }
        }

        /// <summary>Restore authored objects to their initial state and remove spawned ones.</summary>
        public void ResetSimulation()
        {
            SimulationReset?.Invoke();
            var objects = new System.Collections.Generic.List<LabObject>(LabObject.All);
            foreach (var o in objects)
            {
                if (o.IsSpawned) o.Despawn();
                else o.RestoreInitialState();
            }
            SimulationTime = 0;
            StepCount = 0;
            Physics.SyncTransforms();
        }

        void CompleteStep(float dt)
        {
            SimulationTime += dt;
            StepCount++;
            AfterStep?.Invoke(dt);
        }

        void ApplyTimeScale() => Time.timeScale = IsPaused ? 0f : speed;

        void OnValidate()
        {
            speed = Mathf.Clamp(speed, MinSpeed, MaxSpeed);
            physicsRate = Mathf.Clamp(physicsRate, 20, 500);
        }
    }
}
