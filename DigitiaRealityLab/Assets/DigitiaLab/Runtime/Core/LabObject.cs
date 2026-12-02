using System;
using System.Collections.Generic;
using Digitia.Lab.Telemetry;
using UnityEngine;

namespace Digitia.Lab.Core
{
    /// <summary>
    /// A rigid body taking part in an experiment. Holds its configurable physical properties,
    /// its initial state (for reset) and its live telemetry. Every LabObject is registered in
    /// <see cref="All"/> while enabled, independent of whether any camera can see it.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    public sealed class LabObject : MonoBehaviour
    {
        static readonly List<LabObject> s_All = new List<LabObject>();
        static int s_NextId = 1;

        public static IReadOnlyList<LabObject> All => s_All;
        public static event Action<LabObject> Registered;
        public static event Action<LabObject> Unregistered;

        [SerializeField] LabShape shape = LabShape.Cube;
        [SerializeField] string materialName = "Wood";
        [SerializeField] Color color = Color.white;
        [SerializeField] bool isSpawned;
        [SerializeField] PhysicalProperties properties = PhysicalProperties.Default;
        [SerializeField, Tooltip("Scale at factor 1.")] Vector3 baseScale = Vector3.one;
        [SerializeField] float scaleFactor = 1f;

        Rigidbody body;
        Collider[] colliders;
        Renderer cachedRenderer;
        PhysicsMaterial surface;
        Vector3 initialPosition, initialScale;
        Quaternion initialRotation;
        bool hasInitialState;
        RigidbodyInterpolation runningInterpolation = RigidbodyInterpolation.Interpolate;

        public int Id { get; private set; }
        public Rigidbody Body => body != null ? body : (body = GetComponent<Rigidbody>());
        public ObjectTelemetry Telemetry { get; } = new ObjectTelemetry();
        public LabShape Shape => shape;
        public string MaterialName => materialName;
        public bool IsSpawned => isSpawned;
        public bool IsHeld { get; internal set; }
        public string DisplayName => name;
        public PhysicalProperties Properties => properties;
        public Renderer MainRenderer => cachedRenderer != null ? cachedRenderer : (cachedRenderer = GetComponentInChildren<Renderer>());

        public float Volume => LabShapeUtility.Volume(shape, transform.localScale);
        public float Density => Mass / Mathf.Max(1e-6f, Volume);

        #region Registry

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_All.Clear();
            s_NextId = 1;
        }

        void Awake()
        {
            Id = s_NextId++;
            body = GetComponent<Rigidbody>();
            colliders = GetComponentsInChildren<Collider>();
            ApplyProperties(properties);
            if (!hasInitialState) CaptureInitialState();
        }

        void OnEnable()
        {
            if (!s_All.Contains(this)) s_All.Add(this);
            var sim = SimulationController.Active;
            OnSimulationPaused(sim != null && sim.IsPaused);
            Registered?.Invoke(this);
        }

        void OnDisable()
        {
            s_All.Remove(this);
            Unregistered?.Invoke(this);
        }

        void OnDestroy()
        {
            if (surface != null) Destroy(surface);
            // Spawned objects own a runtime-created material instance; authored ones reference assets.
            if (isSpawned && Application.isPlaying && MainRenderer != null && MainRenderer.sharedMaterial != null)
                Destroy(MainRenderer.sharedMaterial);
        }

        #endregion

        /// <summary>Configure a freshly created object. Called by <see cref="LabObjectFactory"/>.</summary>
        public void Initialize(LabShape shape, string materialName, Color color, PhysicalProperties props, bool spawned)
        {
            this.shape = shape;
            this.materialName = materialName;
            this.color = color;
            isSpawned = spawned;
            baseScale = transform.localScale;
            scaleFactor = 1f;
            colliders = GetComponentsInChildren<Collider>();
            ApplyProperties(props);
            CaptureInitialState();
        }

        #region Properties

        public void ApplyProperties(PhysicalProperties props)
        {
            properties = props.Sanitized();
            var rb = Body;
            if (rb == null) return;

            rb.mass = properties.mass;
            rb.linearDamping = properties.linearDamping;
            rb.angularDamping = properties.angularDamping;
            rb.useGravity = properties.useGravity;
            if (properties.isKinematic != rb.isKinematic)
            {
                if (properties.isKinematic)
                {
                    // Kinematic bodies only support speculative CCD.
                    rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                    rb.isKinematic = true;
                }
                else
                {
                    rb.isKinematic = false;
                    rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                }
            }

            // Physics materials are runtime-only objects, so scenes never need material assets.
            if (!Application.isPlaying) return;
            if (surface == null)
            {
                surface = new PhysicsMaterial(name + " Surface");
                if (colliders == null || colliders.Length == 0) colliders = GetComponentsInChildren<Collider>();
                foreach (var c in colliders) c.sharedMaterial = surface;
            }
            surface.dynamicFriction = properties.dynamicFriction;
            surface.staticFriction = properties.staticFriction;
            surface.bounciness = properties.bounciness;
            surface.frictionCombine = properties.frictionCombine;
            surface.bounceCombine = properties.bounceCombine;
            if (!rb.isKinematic) rb.WakeUp();
        }

        public float Mass
        {
            get => properties.mass;
            set { var p = properties; p.mass = value; ApplyProperties(p); }
        }

        public float LinearDamping
        {
            get => properties.linearDamping;
            set { var p = properties; p.linearDamping = value; ApplyProperties(p); }
        }

        public float AngularDamping
        {
            get => properties.angularDamping;
            set { var p = properties; p.angularDamping = value; ApplyProperties(p); }
        }

        public float DynamicFriction
        {
            get => properties.dynamicFriction;
            set { var p = properties; p.dynamicFriction = value; ApplyProperties(p); }
        }

        public float StaticFriction
        {
            get => properties.staticFriction;
            set { var p = properties; p.staticFriction = value; ApplyProperties(p); }
        }

        public float Bounciness
        {
            get => properties.bounciness;
            set { var p = properties; p.bounciness = value; ApplyProperties(p); }
        }

        public PhysicsMaterialCombine FrictionCombine
        {
            get => properties.frictionCombine;
            set { var p = properties; p.frictionCombine = value; ApplyProperties(p); }
        }

        public PhysicsMaterialCombine BounceCombine
        {
            get => properties.bounceCombine;
            set { var p = properties; p.bounceCombine = value; ApplyProperties(p); }
        }

        public bool UseGravity
        {
            get => properties.useGravity;
            set { var p = properties; p.useGravity = value; ApplyProperties(p); }
        }

        public bool IsKinematic
        {
            get => properties.isKinematic;
            set { var p = properties; p.isKinematic = value; ApplyProperties(p); }
        }

        /// <summary>Uniform size multiplier relative to the authored scale. Optionally keeps density constant.</summary>
        public float ScaleFactor => scaleFactor;

        public void SetScaleFactor(float factor, bool keepDensity = true)
        {
            factor = Mathf.Clamp(factor, 0.1f, 10f);
            float ratio = factor / Mathf.Max(1e-4f, scaleFactor);
            scaleFactor = factor;
            transform.localScale = baseScale * factor;
            if (keepDensity) Mass = properties.mass * ratio * ratio * ratio;
            Physics.SyncTransforms();
            WakeUp();
        }

        public Color DisplayColor
        {
            get => color;
            set
            {
                color = value;
                LabMaterials.SetColor(MainRenderer, value);
            }
        }

        #endregion

        #region State

        public void CaptureInitialState()
        {
            initialPosition = transform.position;
            initialRotation = transform.rotation;
            initialScale = transform.localScale;
            hasInitialState = true;
        }

        /// <summary>Put the object back where it started, at rest. Edited parameters are kept.</summary>
        public void RestoreInitialState()
        {
            var rb = Body;
            transform.SetPositionAndRotation(initialPosition, initialRotation);
            if (rb != null)
            {
                rb.position = initialPosition;
                rb.rotation = initialRotation;
                if (!rb.isKinematic)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }
            }
            Telemetry.Clear();
            WakeUp();
        }

        public void StopMotion()
        {
            var rb = Body;
            if (rb == null || rb.isKinematic) return;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        public void WakeUp()
        {
            var rb = Body;
            if (rb != null && !rb.isKinematic) rb.WakeUp();
        }

        /// <summary>Remove from the simulation immediately (unregisters this frame) and destroy.</summary>
        public void Despawn()
        {
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        internal void OnSimulationPaused(bool paused)
        {
            // Interpolation only makes sense while the physics clock is running; while paused we
            // move bodies directly (grab, single-step) and want the transform to follow exactly.
            var rb = Body;
            if (rb == null) return;
            if (paused)
            {
                if (rb.interpolation != RigidbodyInterpolation.None) runningInterpolation = rb.interpolation;
                rb.interpolation = RigidbodyInterpolation.None;
            }
            else
            {
                rb.interpolation = runningInterpolation;
            }
        }

        #endregion

        #region Collisions

        void OnCollisionEnter(Collision collision)
        {
            Telemetry.RegisterContact(collision.impulse.magnitude, true);
        }

        void OnCollisionStay(Collision collision)
        {
            Telemetry.RegisterContact(collision.impulse.magnitude, false);
        }

        #endregion
    }
}
